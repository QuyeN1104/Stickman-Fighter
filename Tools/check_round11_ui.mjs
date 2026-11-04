import fs from "node:fs";
import path from "node:path";
import { spawn } from "node:child_process";
import { pathToFileURL } from "node:url";

// Presentation-only review. This tool never connects to Unity or reads saved player moves.
const root = process.cwd();
const output = path.join(root, "output", "round11-ui-review");
const fragment = fs.readFileSync("C:/Users/PC/.codex/visualizations/2026/11/03/01a19fab-323b-7682-923e-ae97ef8c7a62/move-library-review.html", "utf8");
fs.mkdirSync(output, { recursive: true });
// A local inspection fixture avoids browser process changes in the host's sandboxed iframe.
fs.writeFileSync(path.join(output, "review-direct.html"), '<!doctype html><html><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><style>html{color-scheme:light dark}body{margin:24px}</style></head><body>' + fragment + "</body></html>");
const profile = path.join(root, "Temp", "Round11ReviewBrowser-" + Date.now());
fs.mkdirSync(profile, { recursive: true });
const browser = spawn("C:/Program Files/Google/Chrome/Application/chrome.exe", [
    "--headless=new", "--disable-gpu", "--no-first-run", "--no-default-browser-check",
    "--disable-background-networking", "--disable-component-update", "--disable-sync",
    "--disable-extensions", "--hide-scrollbars", "--remote-debugging-port=0",
    "--user-data-dir=" + profile, "about:blank"
], { windowsHide: true, stdio: ["ignore", "ignore", "pipe"] });
let log = "", socket, contextId, sequence = 1, checks = 0;
browser.stderr.on("data", data => { log = (log + data).slice(-5000); });
const pending = new Map(), contexts = new Map(), errors = [];
const sleep = ms => new Promise(resolve => setTimeout(resolve, ms));
function requireCheck(value, message) { checks++; if (!value) throw Error(message); }
async function command(method, params = {}) {
    const id = sequence++;
    const response = new Promise((resolve, reject) => {
        const timer = setTimeout(() => { pending.delete(id); reject(Error(method + " timed out")); }, 12000);
        pending.set(id, { resolve: value => { clearTimeout(timer); resolve(value); }, reject });
    });
    socket.send(JSON.stringify({ id, method, params }));
    return response;
}
async function evaluate(expression) {
    for (let attempt = 0; attempt < 40; attempt++) {
        const tree = await command("Page.getFrameTree");
        const frame = tree.frameTree.frame.id;
        contextId = frame && contexts.get(frame);
        if (!contextId) { await sleep(50); continue; }
        try {
            const result = await command("Runtime.evaluate", { expression, contextId, returnByValue: true, awaitPromise: true });
            if (result.exceptionDetails) throw Error(JSON.stringify(result.exceptionDetails));
            return result.result.value;
        } catch (error) {
            if (!String(error).includes("Cannot find context")) throw error;
            await sleep(50);
        }
    }
    throw Error("Review context did not become ready.");
}
async function click(selector) {
    await evaluate("document.querySelector(" + JSON.stringify(selector) + ").click()");
}
async function capture(name) {
    const result = await command("Page.captureScreenshot", { format: "png", captureBeyondViewport: true });
    fs.writeFileSync(path.join(output, name + ".png"), Buffer.from(result.data, "base64"));
}
try {
    const portFile = path.join(profile, "DevToolsActivePort");
    for (let i = 0; i < 200 && !fs.existsSync(portFile); i++) {
        if (browser.exitCode !== null) throw Error("Preview browser exited: " + log);
        await sleep(100);
    }
    if (!fs.existsSync(portFile)) throw Error("Preview browser unavailable: " + log);
    const port = fs.readFileSync(portFile, "utf8").split("\n")[0].trim();
    const targets = await fetch("http://127.0.0.1:" + port + "/json/list").then(r => r.json());
    socket = new WebSocket(targets.find(t => t.type === "page").webSocketDebuggerUrl);
    await new Promise((resolve, reject) => {
        socket.addEventListener("open", resolve, { once: true });
        socket.addEventListener("error", reject, { once: true });
    });
    socket.addEventListener("message", event => {
        const item = JSON.parse(event.data);
        if (item.method === "Runtime.executionContextCreated" && item.params.context.auxData?.isDefault)
            contexts.set(item.params.context.auxData.frameId, item.params.context.id);
        if (item.method === "Runtime.executionContextDestroyed")
            for (const [frame, id] of contexts) if (id === item.params.executionContextId) contexts.delete(frame);
        if (item.method === "Runtime.executionContextsCleared") contexts.clear();
        if (item.method === "Runtime.exceptionThrown")
            errors.push(item.params.exceptionDetails.exception?.description || item.params.exceptionDetails.text);
        if (!item.id || !pending.has(item.id)) return;
        const waiter = pending.get(item.id); pending.delete(item.id);
        item.error ? waiter.reject(Error(JSON.stringify(item.error))) : waiter.resolve(item.result);
    });
    await command("Page.enable"); await command("Runtime.enable");
    await command("Emulation.setEmulatedMedia", { features: [{ name: "prefers-color-scheme", value: "light" }] });
    await command("Emulation.setDeviceMetricsOverride", { width: 1280, height: 1000, deviceScaleFactor: 1, mobile: false });
    await command("Page.navigate", { url: pathToFileURL(path.join(output, "review-direct.html")).href });
    for (let i = 0; i < 100; i++) {
        const tree = await command("Page.getFrameTree");
        const child = tree.frameTree.frame.id;
        if (child && contexts.has(child)) { contextId = contexts.get(child); break; }
        await sleep(50);
    }
    if (!contextId) throw Error("The review frame did not initialize.");
    for (let i = 0; i < 100 && !await evaluate("Boolean(document.querySelector('[data-count]')?.textContent)"); i++) await sleep(30);
    requireCheck(await evaluate("document.querySelector('[data-count]').textContent.startsWith('5/50')"), "Initial mock count wrong");
    requireCheck(await evaluate("!Array.from(document.querySelectorAll('[data-detail] button')).some(b=>/^[AB]$/.test(b.textContent))"), "Old A/B quick assign actions remain");
    await capture("library");
    await click('[data-action="assign"]');
    requireCheck(await evaluate("document.querySelectorAll('[data-slot]').length===20"), "Assignment must show fifteen attack slots plus five guards");
    requireCheck(await evaluate("document.querySelectorAll('[data-slot^=\"D:\"]:disabled').length===5"), "Attack must not be assignable to held guard");
    await capture("assign");
    await click('[data-action="cancel"]');
    await click('[data-action="copy"]');
    await capture("copy");
    await click('[data-action="confirm-copy"]');
    requireCheck(await evaluate("document.querySelector('[data-count]').textContent.startsWith('6/50')"), "Copy did not add exactly one move");
    requireCheck(await evaluate("document.querySelector('[data-detail]').textContent.includes('Chưa gán nút')"), "Copy silently inherited bindings");
    await click('[data-action="edit"]');
    await evaluate("document.querySelector('[data-name]').value='Renamed copy'");
    await click('[data-action="save"]');
    requireCheck(await evaluate("document.querySelector('[data-count]').textContent.startsWith('6/50')"), "Renaming an existing move accidentally copied it");
    await click('[data-action="delete"]');
    await click('[data-action="cancel"]');
    requireCheck(await evaluate("document.querySelector('[data-count]').textContent.startsWith('6/50')"), "Cancelling delete changed library");
    await click('[data-action="delete"]');
    await click('[data-action="confirm-delete"]');
    requireCheck(await evaluate("document.querySelector('[data-count]').textContent.startsWith('5/50')"), "Delete removed the wrong number of moves");
    if (!await evaluate("Boolean(document.querySelector('[data-move=\"p1\"]'))")) await click('[data-action="next"]');
    requireCheck(await evaluate("document.querySelector('[data-gallery]').textContent.includes('punch2')"), "Deleting copy removed original");
    await click('[data-move="p1"]');
    requireCheck(await evaluate("document.querySelector('[data-detail]').textContent.includes('A · Nhấn')"), "Copy/delete changed original bindings");
    await click('[data-move="g1"]');
    requireCheck(await evaluate("document.querySelector('[data-detail]').textContent.includes('ST/giây')"), "Guard recovery not visible");
    await capture("guard");
    await click('[data-action="delete"]');
    requireCheck(await evaluate("document.querySelector('[data-dialog]').textContent.includes('D · Giữ tâm')"), "Delete must list affected guard binding");
    await capture("delete");
    await click('[data-action="cancel"]');
    await click('[data-action="create"]');
    requireCheck(await evaluate("document.querySelectorAll('[data-type]').length===3"), "Creation must offer punch, kick and guard");
    await click('[data-type="Guard"]');
    await capture("create");
    await click('[data-action="start"]');
    requireCheck(await evaluate("document.querySelector('[data-dialog]').textContent.includes('GUARD')&&document.querySelectorAll('.sf-frame').length===5"), "New guard did not start from default move");
    await capture("editor");
    await click('[data-action="cancel"]');
    await command("Emulation.setDeviceMetricsOverride", { width: 360, height: 1000, deviceScaleFactor: 1, mobile: false });
    await sleep(100);
    requireCheck(await evaluate("document.documentElement.scrollWidth<=innerWidth+1"), "Review overflows at mobile width");
    await capture("library-mobile");
    requireCheck(errors.length === 0, "Preview JavaScript errors: " + errors.join("\n"));
    console.log(JSON.stringify({ checks, screenshots: output, unityExecuted: false }));
} finally {
    if (socket) socket.close();
    browser.kill();
}
