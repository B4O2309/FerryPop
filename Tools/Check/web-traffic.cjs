// node Tools/Check/web-traffic.cjs [path/to/FerryPop.html]
// Regression test for the shipping Bến Nắng board in a blank browser profile.
"use strict";
const assert=require("node:assert/strict");
const path=require("node:path");
const {pathToFileURL}=require("node:url");
const {chromium}=require("playwright");
const html=path.resolve(process.argv[2]||path.join(__dirname,"../../Build/FerryPop.html"));
const wait=ms=>new Promise(resolve=>setTimeout(resolve,ms));
const {rows,border}=require("../../Assets/Resources/Levels/01.json");
const {left,right,top,bottom,thickness:t}=border;
const cols=rows[0].length;
const dx=746/(cols+(left+right+2*t)*.01);
const dy=746/(rows.length+(top+bottom+2*t)*.01);

async function run() {
    const browser=await chromium.launch({channel:"chrome",headless:true,args:["--enable-unsafe-swiftshader"]});
    try {
        const page=await browser.newPage({viewport:{width:390,height:844},isMobile:true,hasTouch:true});
        const errors=[],log=[];
        page.on("pageerror",e=>errors.push(e.message));
        page.on("console",m=>{
            const text=m.text();
            if (/Exception:|RuntimeError:|abort\(/.test(text)) errors.push(text);
            if (text.includes("[Ferry Pop]")) log.push(text);
        });
        const until=async line=>{
            const end=Date.now()+25000;
            while (!errors.length && !log.some(s=>s.includes(line)) && Date.now()<end) await wait(75);
            assert.deepEqual(errors,[]);
            assert(log.some(s=>s.includes(line)),"Expected "+line+" in "+log.join(", "));
        };
        await page.goto(pathToFileURL(html).href);
        await page.waitForSelector("section",{state:"detached",timeout:60000});
        await until("[Ferry Pop] Splash");
        await until("[Ferry Pop] Home");
        await wait(400);
        const cdp=await page.context().newCDPSession(page);
        const box=await page.locator("canvas").boundingBox();
        const point=(id,x,y)=>({id,x:box.x+x*box.width/900,y:box.y+y*box.height/1600});
        const cell=(id,i,offset=0)=>point(id,
            450+dx*((left-right)*.005+i%cols-(cols-1)*.5)+offset,
            898+dy*((top-bottom)*.005+Math.floor(i/cols)-(rows.length-1)*.5));
        const send=(type,...touchPoints)=>cdp.send("Input.dispatchTouchEvent",{type,touchPoints});
        async function tap(...points) {
            await send("touchStart",...points);
            await wait(40);
            await send("touchEnd");
            await wait(40);
        }
        await tap(point(1,450,1180));
        await until("Tutorial 1");
        await tap(point(1,790,1425));
        await until("Lesson 1 skipped");
        // Two fingers select the same cell, the third is dragged outside.
        // The queued reserve must see just one car after the convoy drains.
        await send("touchStart",cell(1,6,-7),cell(2,6,7),cell(3,8));
        await wait(90);
        await send("touchMove",cell(1,6,-7),cell(2,6,7),cell(3,7));
        await wait(50);
        await send("touchEnd");
        await tap(point(4,450,1467));
        await until("Reserve • 1 • tray 0 • reserve 1");
        await wait(620);
        await tap(point(5,805,1467));
        await until("Ready 1 • stock 3/1/0/1");
        // End three contacts in one browser dispatch. Losing even one
        // prevents the nine-tap win. Subsequent releases overlap in time.
        await tap(cell(1,6),cell(2,8),cell(3,12));
        for (const i of [11,10,16,13,14,18]) await tap(cell(1,i));
        await until("Won 1 in 9 taps");
        await until("Outcome 1 first=True losses=0 • stock 4/1/0/1");
        console.log("PASS independent cancel, duplicate tap, queued reserve, three contacts, six fast taps");
    } finally {
        await browser.close();
    }
}
run().catch(e=>{console.error(e);process.exitCode=1;});
