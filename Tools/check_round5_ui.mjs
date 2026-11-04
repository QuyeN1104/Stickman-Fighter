import fs from "node:fs";
import path from "node:path";
import { spawn } from "node:child_process";
import { pathToFileURL } from "node:url";

const root = process.cwd();
const out = path.join(root, "output", "round5-ui-review");
const browserPath = "C:/Program Files/Google/Chrome/Application/chrome.exe";
const profile = path.join(root, "Temp", "Round5ReviewBrowser-" + Date.now());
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
    await command("Input.dispatchMouseEvent", { type, x, y, button: "left",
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
    const portFile=path.join(profile,"DevToolsActivePort"),until=Date.now()+20000;
    while(!fs.existsSync(portFile)&&Date.now()<until){if(browser.exitCode!==null)throw Error("Browser exited: "+stderr);await sleep(100);}
    if(!fs.existsSync(portFile))throw Error("Preview browser unavailable: "+stderr);
    const port=fs.readFileSync(portFile,"utf8").split("\n")[0].trim();
    const targets=await fetch("http://127.0.0.1:"+port+"/json/list").then(r=>r.json());
    const target=targets.find(t=>t.type==="page");socket=new WebSocket(target.webSocketDebuggerUrl);
    await new Promise((resolve,reject)=>{socket.addEventListener("open",resolve,{once:true});socket.addEventListener("error",reject,{once:true});});
    const errors=[];
    socket.addEventListener("message",event=>{const item=JSON.parse(event.data);if(item.method==="Runtime.exceptionThrown")errors.push(item.params.exceptionDetails.text+" "+(item.params.exceptionDetails.exception?.description||""));if(!item.id||!pending.has(item.id))return;const waiter=pending.get(item.id);pending.delete(item.id);if(item.error)waiter.reject(Error(JSON.stringify(item.error)));else waiter.resolve(item.result);});
    await command("Page.enable");await command("Runtime.enable");
    await command("Emulation.setDeviceMetricsOverride",{width:1600,height:1000,deviceScaleFactor:1,mobile:false});
    await command("Page.navigate",{url:pathToFileURL(path.join(out,"index.html")).href});
    for(let i=0;i<100&&!await evaluate("window.__r5Ready===true");i++)await sleep(30);
    requireCheck(await evaluate("window.__r5Ready===true"),"Preview did not initialize");
    await sleep(100);await capture("draft-battle");
    requireCheck(await evaluate("document.querySelectorAll('.skill').length===4"),"Four skill buttons missing");
    requireCheck(await evaluate("Array.from(document.querySelectorAll('.health i')).every(x=>getComputedStyle(x).backgroundColor==='rgb(232, 60, 76)')"),"Both HP bars must be red");
    requireCheck(await evaluate("Array.from(document.querySelectorAll('.stamina i')).every(x=>getComputedStyle(x).backgroundColor==='rgb(255, 213, 49)')"),"Both stamina bars must be yellow");
    await evaluate("window.__pointerLog=[];for(const eventName of [\"pointerdown\",\"pointermove\",\"pointerup\",\"pointercancel\",\"gotpointercapture\",\"lostpointercapture\"]){document.addEventListener(eventName,e=>window.__pointerLog.push({event:e.type,id:e.pointerId,target:e.target.id,buttons:e.buttons}),true)}window.addEventListener(\"blur\",()=>window.__pointerLog.push({event:\"blur\"}))");
    let point=await center("#guardPad");const scale=await evaluate("window.__r5.scale");
    await evaluate("window.__r5.st[0]=80");
    await mouse("mousePressed",point.x,point.y);
    requireCheck(await evaluate("window.__r5.guard==='Center'"),"Center guard must activate while pressed");
    await sleep(160);
    await mouse("mouseMoved",point.x,point.y);
    requireCheck(await evaluate("window.__r5.guardCosts===18"),"Stationary hold charged twice");
    for(const dir of ["Up","Right","Down","Left","Center"]){
        const offsets={Up:[0,-82],Right:[82,0],Down:[0,82],Left:[-82,0],Center:[0,0]},[dx,dy]=offsets[dir];
        await mouse("mouseMoved",point.x+dx*scale,point.y+dy*scale);
        requireCheck(await evaluate("window.__r5.guard==="+JSON.stringify(dir)),"Guard did not switch while still held: "+dir+JSON.stringify(await evaluate("({guard:state.guard,history:state.guardHistory,activeGuard,st:state.st,scale:state.scale,trace:window.__pointerLog})")));
        if(dir==="Up")await capture("preview-guard-switch");
    }
    requireCheck(await evaluate("window.__r5.guardHistory.join(',')==='Center,Up,Right,Down,Left,Center'"),"Continuous guard sequence lost");
    await mouse("mouseReleased",point.x,point.y);
    requireCheck(await evaluate("window.__r5.guard===null"),"Guard release failed");
    await evaluate("window.__r5.st[0]=20");let at=await evaluate("performance.now()");await sleep(500);let delta=await evaluate("({time:performance.now(),st:window.__r5.st[0]})");const freeRate=(delta.st-20)/((delta.time-at)/1000);
    requireCheck(freeRate>10&&freeRate<14,"Released regeneration not fixed near 12/s: "+freeRate);
    await evaluate("window.__r5.st[0]=50");await mouse("mousePressed",point.x,point.y);let start=await evaluate("({time:performance.now(),st:window.__r5.st[0]})");await sleep(500);delta=await evaluate("({time:performance.now(),st:window.__r5.st[0]})");const heldRate=(delta.st-start.st)/((delta.time-start.time)/1000);
    requireCheck(heldRate>2.5&&heldRate<5.5&&heldRate<freeRate,"Held regeneration must be lower and near 4/s: "+heldRate);
    await evaluate("document.querySelector('#guardPad').dispatchEvent(new PointerEvent('pointercancel',{pointerId:1,bubbles:true}))");await mouse("mouseReleased",point.x,point.y);
    requireCheck(await evaluate("window.__r5.guard===null"),"Cancelled guard remained active");
    await evaluate("resetDemo()");
    for(const slot of ["A","B","C","D"]){await gesture(slot);requireCheck(await evaluate("window.__r5.lastSkill.button==="+JSON.stringify(slot)+"&&window.__r5.lastSkill.gesture==='Tap'"),"Tap lost for "+slot);}
    for(const dir of ["Up","Right","Down","Left"]){await gesture("C",dir);requireCheck(await evaluate("window.__r5.lastSkill.button==='C'&&window.__r5.lastSkill.gesture==="+JSON.stringify(dir)),"Directional skill lost: "+dir);}
    await click('[data-page="bindings"]');
    requireCheck(await evaluate("document.querySelectorAll('[data-binding]').length===20"),"20 A-D mapping fields missing");
    requireCheck(await evaluate("document.querySelectorAll('[data-guard-binding]').length===5"),"Five guard mapping fields missing");
    requireCheck(await evaluate("Array.from(document.querySelectorAll('[data-guard-binding] option')).every(x=>[5,6,7,8,9].includes(Number(x.value)))"),"Guard choices include attacks");
    await capture("preview-bindings");
    await click('[data-page="editor"]');await capture("preview-editor");await click("#openSave");
    requireCheck(await evaluate("document.querySelectorAll('#saveGrid .save-slot').length===20"),"Save UI still only offers A/B");
    requireCheck(await evaluate("document.querySelectorAll('#saveGuardGrid .save-slot:disabled').length===5"),"Attack could be assigned to dedicated Guard");
    await click('[data-save-slot="0:4"]');await click('[data-save-slot="2:1"]');await click('[data-save-slot="3:3"]');
    await capture("preview-save-attack");
    await click("#confirmSave");
    requireCheck(await evaluate("window.__r5.bindings[4]===99&&window.__r5.bindings[11]===99&&window.__r5.bindings[18]===99"),"Save did not retain all selected A/C/D combinations");
    requireCheck(await evaluate("window.__r5.bindings[5]===2"),"Unselected B mapping was changed");
    await click('[data-kind="Guard"]');await evaluate("document.querySelector('#moveName').value='Đỡ chuyển hướng'");await click("#openSave");
    requireCheck(await evaluate("document.querySelectorAll('#saveGuardGrid .save-slot:not(:disabled)').length===5"),"Guard save combinations missing");
    await click('[data-save-slot="G:0"]');await click('[data-save-slot="G:1"]');await click('[data-save-slot="G:3"]');await click('[data-save-slot="1:2"]');
    await capture("preview-save-guard");await click("#confirmSave");
    requireCheck(await evaluate("window.__r5.guardBindings[0]===99&&window.__r5.guardBindings[1]===99&&window.__r5.guardBindings[3]===99&&window.__r5.bindings[7]===99"),"Guard save selections lost");
    for(let i=0;i<15;i++)await evaluate("document.querySelector('#moreFrame').click()");
    requireCheck(await evaluate("window.__r5.frames===20&&document.querySelector('#moreFrame').disabled"),"20-frame UI cap changed");
    await click('[data-page="battle"]');await evaluate("resetDemo();triggerEffect('hit');window.__r5.effect.at=performance.now()-30");await sleep(20);
    requireCheck(await evaluate("document.querySelector('#speedTag').classList.contains('slow')"),"Impact slow moment missing");
    await capture("preview-impact");await sleep(350);
    requireCheck(await evaluate("!document.querySelector('#speedTag').classList.contains('slow')"),"Impact slow moment never restored");
    await click('[data-effect="ko"]');await sleep(200);
    requireCheck(await evaluate("window.__r5.hp[1]===0&&window.__r5.hp[0]===100&&!document.querySelector('#koCard').classList.contains('show')"),"KO appeared before knockback");
    await capture("preview-knockback");await sleep(850);
    requireCheck(await evaluate("document.querySelector('#koCard').classList.contains('show')&&document.querySelector('#koTitle').textContent==='KO'"),"Single KO missing");
    requireCheck(await evaluate("getComputedStyle(document.querySelector('.guard-status')).visibility==='hidden'"),"KO fighter is covered by readiness card");
    await capture("preview-ko");
    await click('[data-effect="double"]');await sleep(1050);
    requireCheck(await evaluate("window.__r5.hp.every(v=>v===0)&&document.querySelector('#koTitle').textContent==='DOUBLE KO'&&document.querySelector('#koCard').classList.contains('show')"),"Double KO sequence missing");
    await capture("preview-double-ko");
    await evaluate("resetDemo();window.__r5.reduced=true;document.querySelector('#reducedMotion').checked=true;document.body.classList.add('reduced');triggerEffect('hit')");await sleep(35);
    requireCheck(await evaluate("document.querySelector('#camera').style.transform==='none'"),"Reduced-motion preview still shakes");
    await sleep(250);await evaluate("resetDemo()");
    await capture("preview-combat");
    await command("Emulation.setDeviceMetricsOverride",{width:1280,height:720,deviceScaleFactor:1,mobile:false});await sleep(80);
    requireCheck(await evaluate("Array.from(document.querySelectorAll('.skill,#guardPad')).every(x=>{let r=x.getBoundingClientRect();return r.width>=64&&r.height>=56&&r.left>=0&&r.right<=innerWidth&&r.top>=0&&r.bottom<=innerHeight})"),"1280x720 controls clipped or too small");
    requireCheck(await evaluate("document.documentElement.scrollHeight<=innerHeight"),"Landscape review requires unnecessary vertical scrolling");
    await capture("preview-landscape");
    requireCheck(errors.length===0,"Browser errors: "+errors.join("; "));
    const report={status:"passed",checks,platform:"Standalone HTML presentation prototype only; no Unity, physics or save execution",regenMeasured:{released:freeRate,held:heldRate},screenshots:fs.readdirSync(out).filter(x=>/^preview-.*\.png$/.test(x))};
    fs.writeFileSync(path.join(out,"verification.json"),JSON.stringify(report,null,2));console.log(JSON.stringify(report));
} finally {
    if(socket?.readyState===WebSocket.OPEN){try{await command("Browser.close");}catch{}socket.close();}
    if(browser.exitCode===null)browser.kill();
}
