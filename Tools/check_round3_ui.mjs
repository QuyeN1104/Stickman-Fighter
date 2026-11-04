import fs from "node:fs";
import path from "node:path";
import { spawn } from "node:child_process";
import { pathToFileURL } from "node:url";

const root = process.cwd();
const out = path.join(root, "output", "round3-ui-review");
const browserPath = "C:/Program Files/Google/Chrome/Application/chrome.exe";
const profile = path.join(root, "Temp", "Round3ReviewBrowser-" + Date.now());
fs.mkdirSync(profile, { recursive: true });
const browser = spawn(browserPath, ["--headless=new", "--disable-gpu", "--no-first-run",
    "--no-default-browser-check", "--disable-background-networking", "--disable-component-update",
    "--disable-sync", "--disable-extensions", "--hide-scrollbars", "--remote-debugging-port=0",
    "--user-data-dir=" + profile, "about:blank"], { windowsHide: true, stdio: ["ignore", "ignore", "pipe"] });
let stderr = "";
browser.stderr.on("data", data => { stderr = (stderr + data).slice(-6000); });
const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));
let socket, nextId = 1;
const pending = new Map();
async function command(method, params = {}) {
    const id = nextId++;
    const result = new Promise((resolve, reject) => {
        const timeout = setTimeout(() => { pending.delete(id); reject(Error("CDP timeout: " + method)); }, 12000);
        pending.set(id, { resolve: value => { clearTimeout(timeout); resolve(value); }, reject });
    });
    socket.send(JSON.stringify({ id, method, params }));
    return result;
}
async function evaluate(expression) {
    const result = await command("Runtime.evaluate", { expression, returnByValue: true, awaitPromise: true });
    if (result.exceptionDetails) throw Error(JSON.stringify(result.exceptionDetails));
    return result.result.value;
}
let checks = 0;
function requireCheck(value, message) { checks++; if (!value) throw Error(message); }
async function center(selector) {
    return evaluate('(()=>{let r=document.querySelector(' + JSON.stringify(selector) + ').getBoundingClientRect();return{x:r.left+r.width/2,y:r.top+r.height/2};})()');
}
async function mouse(type, x, y) {
    await command("Input.dispatchMouseEvent", { type, x, y, button: type === "mouseMoved" ? "none" : "left",
        buttons: type === "mouseReleased" ? 0 : 1, clickCount: 1 });
}
async function gesture(slot, direction = "Tap", wait = 220) {
    const point = await center('[data-slot="' + slot + '"]');
    await mouse("mousePressed", point.x, point.y);
    if (direction !== "Tap") {
        await sleep(wait);
        const offsets = { Up: [0, -72], Right: [72, 0], Down: [0, 72], Left: [-72, 0] };
        const [dx, dy] = offsets[direction];
        await mouse("mouseMoved", point.x + dx, point.y + dy);
        await mouse("mouseReleased", point.x + dx, point.y + dy);
    } else await mouse("mouseReleased", point.x, point.y);
}
async function click(selector) {
    const point = await center(selector);
    await mouse("mousePressed", point.x, point.y);
    await mouse("mouseReleased", point.x, point.y);
}
async function capture(name) {
    const image = await command("Page.captureScreenshot", { format: "png", captureBeyondViewport: true });
    fs.writeFileSync(path.join(out, name + ".png"), Buffer.from(image.data, "base64"));
}
try {
    const portFile = path.join(profile, "DevToolsActivePort");
    const until = Date.now() + 20000;
    while (!fs.existsSync(portFile) && Date.now() < until) {
        if (browser.exitCode !== null) throw Error("Preview browser exited: " + stderr);
        await sleep(100);
    }
    if (!fs.existsSync(portFile)) throw Error("Preview browser was not ready: " + stderr);
    const port = fs.readFileSync(portFile, "utf8").split("\n")[0].trim();
    let targets = [];
    for (let i = 0; i < 30; i++) {
        targets = await fetch("http://127.0.0.1:" + port + "/json/list").then(r => r.json());
        if (targets.some(x => x.type === "page")) break;
        await sleep(100);
    }
    const target = targets.find(x => x.type === "page");
    socket = new WebSocket(target.webSocketDebuggerUrl);
    await new Promise((resolve, reject) => { socket.addEventListener("open", resolve, { once: true }); socket.addEventListener("error", reject, { once: true }); });
    socket.addEventListener("message", event => {
        const item = JSON.parse(event.data);
        if (!item.id || !pending.has(item.id)) return;
        const waiter = pending.get(item.id); pending.delete(item.id);
        if (item.error) waiter.reject(Error(JSON.stringify(item.error))); else waiter.resolve(item.result);
    });
    await command("Page.enable");
    await command("Runtime.enable");
    await command("Emulation.setDeviceMetricsOverride", { width: 1600, height: 1000, deviceScaleFactor: 1, mobile: false });
    await command("Page.navigate", { url: pathToFileURL(path.join(out, "index.html")).href });
    for (let i = 0; i < 100 && !await evaluate("window.__r3Ready===true"); i++) await sleep(30);
    requireCheck(await evaluate("window.__r3Ready===true"), "UI did not initialize");
    requireCheck(await evaluate("document.querySelectorAll('.slot').length===4"), "Expected four skill buttons");
    await capture("preview-combat");
    for (const slot of ["A", "B", "C", "D"]) {
        await gesture(slot);
        requireCheck(await evaluate("window.__review.lastAction.slot===" + JSON.stringify(slot) + "&&window.__review.lastAction.choice==='Tap'"), "Tap mapping failed: " + slot);
    }
    await evaluate("window.__pointerTrace=[];for(const name of [\"pointerdown\",\"pointermove\",\"pointerup\",\"pointercancel\"]){document.addEventListener(name,e=>window.__pointerTrace.push({type:e.type,x:e.clientX,y:e.clientY,time:performance.now(),id:e.pointerId,slot:e.target.closest?.(\"[data-slot]\")?.dataset.slot}),true)}");
    for (const choice of ["Up", "Right", "Down", "Left"]) {
        await gesture("A", choice);
        requireCheck(await evaluate("window.__review.lastAction.slot==='A'&&window.__review.lastAction.choice===" + JSON.stringify(choice)), "Directional gesture failed: " + choice + " " + JSON.stringify(await evaluate("({action:window.__review.lastAction,cancelled:window.__review.cancelled,trace:window.__pointerTrace,pointers:Array.from(activePointers.values()).map(p=>({choice:p.choice,distance:p.distance,at:p.at}))})")));
    }
    let point = await center('[data-slot="B"]');
    await mouse("mousePressed", point.x, point.y);
    await sleep(220);
    await mouse("mouseMoved", point.x, point.y - 72);
    await capture("preview-gesture");
    const previous = await evaluate("JSON.stringify(window.__review.lastAction)");
    await evaluate("document.querySelector('[data-slot=B]').dispatchEvent(new PointerEvent('pointercancel',{pointerId:1,bubbles:true}))");
    await mouse("mouseReleased", point.x, point.y - 72);
    requireCheck(await evaluate("JSON.stringify(window.__review.lastAction)") === previous, "Cancelled gesture executed a skill");
    point = await center("#guardButton");
    await mouse("mousePressed", point.x, point.y);
    requireCheck(await evaluate("window.__review.guard===true&&document.querySelector('#staminaText').textContent.includes('83')"), "Guard held state missing");
    await capture("preview-guard");
    await mouse("mouseMoved", point.x - 260, point.y - 120);
    await mouse("mouseReleased", point.x - 260, point.y - 120);
    requireCheck(await evaluate("window.__review.guard===false&&window.__review.stamina===83"), "Guard did not release outside button or stamina was refunded");

    await command("Emulation.setTouchEmulationEnabled", { enabled: true });
    const firstTouch = await center('[data-slot="A"]');
    const secondTouch = await center('[data-slot="C"]');
    const touch = (id, position) => ({ id, x: position.x, y: position.y, radiusX: 5, radiusY: 5 });
    await command("Input.dispatchTouchEvent", { type: "touchStart", touchPoints: [touch(11, firstTouch)] });
    await command("Input.dispatchTouchEvent", { type: "touchStart", touchPoints: [touch(11, firstTouch), touch(12, secondTouch)] });
    await sleep(220);
    const draggedTouch = { x: secondTouch.x, y: secondTouch.y - 72 };
    await command("Input.dispatchTouchEvent", { type: "touchMove", touchPoints: [touch(11, firstTouch), touch(12, draggedTouch)] });
    await command("Input.dispatchTouchEvent", { type: "touchEnd", touchPoints: [touch(12, draggedTouch)] });
    requireCheck(await evaluate("window.__review.lastAction.slot==='C'&&window.__review.lastAction.choice==='Up'"), "Second finger gesture was cancelled or mapped to another button " + JSON.stringify(await evaluate("({action:window.__review.lastAction,cancelled:window.__review.cancelled,trace:window.__pointerTrace.slice(-15),pointers:Array.from(activePointers.values()).map(p=>({slot:p.slot,choice:p.choice,distance:p.distance}))})")));
    await command("Input.dispatchTouchEvent", { type: "touchEnd", touchPoints: [] });
    requireCheck(await evaluate("window.__review.lastAction.slot==='A'&&window.__review.lastAction.choice==='Tap'"), "First finger lost its independent selection");
    await command("Emulation.setTouchEmulationEnabled", { enabled: false });

    await click("#openBindings");
    requireCheck(await evaluate("document.querySelectorAll('[data-binding]').length===20"), "Expected 20 gesture bindings");
    await evaluate("document.querySelector('[data-binding=\"0\"]').value='4';document.querySelector('[data-binding=\"0\"]').dispatchEvent(new Event('change'))");
    requireCheck(await evaluate("window.__review.bindings[0]===4"), "Binding change missing");
    await capture("preview-bindings");
    await click("#backBattle");
    await gesture("A");
    requireCheck(await evaluate("window.__review.lastAction.move==='Đá cao'"), "Assigned move was not selected");
    await click('[data-page="body"]');
    await evaluate("document.querySelector('#body0').value='0.85';document.querySelector('#body0').dispatchEvent(new Event('input'))");
    requireCheck(await evaluate("window.__review.body[0]===0.85"), "Thigh slider did not update preview");
    await click("#guideToggle");
    requireCheck(await evaluate("Array.from(document.querySelectorAll('#bodyFigure [data-support]')).length===2&&Array.from(document.querySelectorAll('#bodyFigure [data-support]')).every(x=>Number(x.getAttribute('cy'))===410)"), "Support points moved off the ground");
    await click("#resetBody");
    await capture("preview-body");
    await click('[data-page="editor"]');
    await click('[data-hit="Head"]');
    requireCheck(await evaluate("window.__review.lastHit.damage===20"), "Guard reduced head damage");
    await click('[data-hit="Body"]');
    requireCheck(await evaluate("window.__review.lastHit.damage===6"), "Guard body sample missing");
    for (let i = 0; i < 16; i++) await evaluate("document.querySelector('#addFrame').click()");
    requireCheck(await evaluate("window.__review.frames===20&&document.querySelector('#addFrame').disabled"), "Frame cap failed");
    await capture("preview-editor");
    await click('[data-page="library"]');
    await click("#fullLibrary");
    await evaluate("document.querySelector('#saveNew').click()");
    requireCheck(await evaluate("window.__review.libraryCount===50&&document.querySelector('#saveNew').disabled"), "Library cap failed");
    await capture("preview-library");
    await click('[data-page="battle"]');
    await command("Emulation.setDeviceMetricsOverride", { width: 1280, height: 720, deviceScaleFactor: 1, mobile: false });
    await sleep(60);
    requireCheck(await evaluate("Array.from(document.querySelectorAll('.slot,#guardButton')).every(x=>{let r=x.getBoundingClientRect();return r.width>=64&&r.height>=64&&r.left>=0&&r.right<=innerWidth&&r.top>=0&&r.bottom<=innerHeight})"), "Landscape controls clipped");
    await capture("preview-landscape");
    const report = { status: "passed", checks, platform: "Local HTML UI prototype; no Unity execution", screenshots:
        ["combat", "gesture", "guard", "bindings", "body", "editor", "library", "landscape"].map(x => "preview-" + x + ".png") };
    fs.writeFileSync(path.join(out, "verification.json"), JSON.stringify(report, null, 2));
    console.log(JSON.stringify(report));
} finally {
    if (socket?.readyState === WebSocket.OPEN) {
        try { await command("Browser.close"); } catch {}
        socket.close();
    }
    if (browser.exitCode === null) browser.kill();
}
