// node Tools/Sound/web-audio.cjs [path/to/FerryPop.html] [--pause]
// Test the packed Unity player in a temporary Chrome profile. No autoplay overrides.
"use strict";
const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const {pathToFileURL} = require("node:url");
const {chromium} = require("playwright");
const root = path.resolve(__dirname, "../..");
const pause = process.argv.includes("--pause");
const arg = process.argv.slice(2).find(v=>!v.startsWith("--"));
const html = path.resolve(arg || path.join(root,"Build/FerryPop.html"));
// Solver paths for Bến Nắng and Cầu Gió. Update these if the test boards change.
const paths = [[6,8,12,11,10,16,13,14,18], [5,7,13,9,18,19,10,15,11,17,22,21,14,16,23]];
const wait = ms => new Promise(resolve => setTimeout(resolve,ms));

function level(id) {
    const file = path.join(root,"Assets/Resources/Levels/0"+id+".json");
    const {rows,border} = JSON.parse(fs.readFileSync(file,"utf8").replace(/^\uFEFF/,""));
    const {left,right,top,bottom,thickness:t} = border;
    const w = rows[0].length, h = rows.length;
    const dx = 746/(w+(left+right+2*t)*.01), dy = 746/(h+(top+bottom+2*t)*.01);
    const point = i => [
        450 + dx*((left-right)*.005 + i%w - (w-1)*.5),
        898 + dy*((top-bottom)*.005 + Math.floor(i/w) - (h-1)*.5)
    ];
    return paths[id-1].map(point);
}

// Capture readouts from the real playback nodes and sample the speaker mix.
// The observer does not alter playback rates, gains, routing or unlock policy.
function monitor() {
    const state = window.__ferryAudioQA = {events:[],music:[],meter:null};
    const observed = new WeakMap();
    const connect = AudioNode.prototype.connect;
    AudioNode.prototype.connect = function(to,...args) {
        const result = connect.call(this,to,...args);
        if (to instanceof AudioDestinationNode) {
            if (state.meter?.context !== this.context) {
                state.meter = this.context.createAnalyser();
                state.meter.fftSize = 4096;
            }
            connect.call(this,state.meter);
        }
        return result;
    };
    const start = AudioBufferSourceNode.prototype.start;
    const stop = AudioBufferSourceNode.prototype.stop;
    const disconnect = AudioNode.prototype.disconnect;
    AudioBufferSourceNode.prototype.stop = function(...args) {
        const event = observed.get(this);
        if (event) event.stopped = Math.max(this.context.currentTime,args[0]||0)-event.time;
        return stop.apply(this,args);
    };
    AudioNode.prototype.disconnect = function(...args) {
        const event = observed.get(this);
        if (event) event.disconnected = this.context.currentTime-event.time;
        return disconnect.apply(this,args);
    };
    AudioBufferSourceNode.prototype.start = function(...args) {
        const result = start.apply(this,args);
        const duration = this.buffer?.duration;
        if (duration > .01) {
            const event = {time:this.context.currentTime, duration, loop:this.loop};
            state.events.push(event);
            observed.set(this,event);
            if (this.loop && duration > 30) state.music.push(this);
            // The Unity WebGL loader assigns playbackRate after source.start().
            // Sample after that task and again after several audio quanta.
            queueMicrotask(()=>{event.immediate=this.playbackRate.value;});
            setTimeout(()=>{event.rate=this.playbackRate.value;},55);
        }
        return result;
    };
}

async function sample(page) {
    return page.evaluate(async()=>{
        const {meter,music,events} = window.__ferryAudioQA;
        if (!meter) throw Error("No WebAudio connection to output");
        const data = new Float32Array(meter.fftSize);
        let peak=0;
        for(let n=0;n<7;n++){
            meter.getFloatTimeDomainData(data);
            for (const x of data) peak=Math.max(peak,Math.abs(x));
            await new Promise(done=>setTimeout(done,40));
        }
        return {peak, state:meter.context.state, musicRates:music.map(src=>src.playbackRate.value), events};
    });
}

function played(events) {
    // Unity can immediately stop provisional sources while assigning the clip.
    return events.filter(e=>!e.loop && Math.min(e.stopped??Infinity,e.disconnected??Infinity)>.08);
}

function triples(events) {
    return played(events).filter(e=>Math.abs(e.duration-.92)<.085);
}

async function run() {
    assert(fs.existsSync(html),"Missing offline build "+html);
    const [one,two] = [level(1),level(2)];
    const browser=await chromium.launch({
        ...(process.env.CHROME_PATH ? {executablePath:process.env.CHROME_PATH} : {channel:"chrome"}),
        headless:true,args:["--enable-unsafe-swiftshader"]
    });
    let page;
    const errors=[], logs=[];
    let warnings=0;
    try {
        page=await browser.newPage({viewport:{width:405,height:720}});
        page.on("pageerror",err=>errors.push(err.message));
        page.on("dialog",async d=>{errors.push(d.message());await d.dismiss();});
        page.on("console",entry=>{
            const s=entry.text().trim();
            if (s.includes("[Ferry Pop]")){logs.push(s);console.log(s);}
            if (s.includes("length of sound which is not loaded yet")) warnings++;
            if (/Exception:|RuntimeError:|abort\(|Channel\.playSoundClip error|Trying to play sound which is not loaded|\[Ferry Pop\] Lost/.test(s)) errors.push(s);
        });
        const until = async needle=>{
            const end=Date.now()+30000;
            while (!logs.some(s=>s.includes(needle)) && !errors.length && Date.now()<end) await wait(75);
            assert.deepEqual(errors,[]);
            assert(logs.some(s=>s.includes(needle)),"Missing game status "+needle);
        };
        await page.addInitScript(monitor);
        await page.goto(pathToFileURL(html).href);
        await page.waitForSelector("section",{state:"detached",timeout:60000});
        await until("[Ferry Pop] Home"); await wait(750);
        const box=await page.locator("canvas").boundingBox();
        const tap = ([x,y])=>page.mouse.click(box.x+x*box.width/900,box.y+y*box.height/1600,{delay:90});
        const speaker = [818,79];
        await tap([450,1180]); await until("Tutorial 1");
        await tap([790,1425]); await until("Lesson 1 skipped"); await wait(500);
        await tap(one[0]); await wait(1150);
        const on = await sample(page);
        await tap(speaker); await wait(420);
        const silent = await sample(page);
        await tap(one[1]); await wait(75);
        const silentMove = await sample(page);
        await wait(700); await tap(speaker); await wait(640);
        const back = await sample(page);
        console.log("Speaker peaks first/muted/muted tap/resumed",on.peak,silent.peak,silentMove.peak,back.peak);
        assert(on.state==="running" && on.peak>1e-4 && back.peak>1e-4,"Gesture start or unmute failed");
        assert(silent.peak<1e-5 && silentMove.peak<1e-5,"Mute did not silence music and movement");
        assert.equal(silentMove.events.length,silent.events.length,"Muted move triggered new sources");
        assert(on.musicRates.length>0 && back.musicRates.length>0,"Missing initial or resumed music");
        await tap([87,81]); await wait(480); await tap([450,690]); await until("Ready 2"); await wait(500);
        await tap([790,1425]); await until("Lesson 2 skipped"); await wait(400);
        const marker=await page.evaluate(()=>window.__ferryAudioQA.events.length);
        for(const [index,pos] of two.entries()){
            if (pause && index===6) {
                // Wait for the first two triples to finish, then leave a gap.
                const stopAt=Date.now()+15000;
                while(Date.now()<stopAt) {
                    const {events}=await sample(page);
                    if(triples(events.slice(marker)).length>=2) break;
                }
                await wait(3900);
            }
            await tap(pos);
            await wait(110);
        }
        await until("Won 2 in 15 taps"); await wait(850);
        const end=await sample(page);
        assert.deepEqual(errors,[]);
        const loops=end.events.filter(e=>e.loop && e.duration>30);
        const moves=end.events.slice(marker);
        const engines=played(moves).filter(e=>Math.abs(e.duration-.37)<.033).map(e=>e.rate);
        console.log("Drive rates",engines);
        assert.equal(engines.length,15,"One engine per moving car");
        assert(engines.every(v=>v>=.75 && v<=1.851) && Math.max(...engines)-Math.min(...engines)>.05,
            "Drive rate should follow motion duration and stay in range");
        const matches=triples(moves);
        console.log("Background duration/rate",loops.map(e=>[e.duration,e.rate]));
        console.log("Match times, lengths and actual playback rates",matches.map(e=>[+e.time.toFixed(3),+e.duration.toFixed(4),e.rate]));
        assert(loops.length>=1 && loops.every(e=>Math.abs(e.duration-38.4)<.10 && e.rate===1),"Music duration or pitch changed");
        assert([...on.musicRates,...back.musicRates,...end.musicRates].every(v=>v===1),"Background playbackRate changed during a combo");
        assert.equal(matches.length,5,"Expected one match cue per triple in level 2");
        const offsets=pause ? [0,2,0,2,4] : [0,2,4,7,7];
        for (const [i,e] of matches.entries())
            assert(Math.abs(e.rate-2**(offsets[i]/12))<1e-4,"Unexpected combo pitch at match "+(i+1));
        console.log("PASS "+offsets.join("/")+" semitones, music 1x, first tap and mute/unmute. Preload length warnings:",warnings);
    } catch(err) {
        if (page) console.error(await page.evaluate(()=>window.__ferryAudioQA?.events.filter(e=>e.duration>.8)).catch(()=>null));
        throw err;
    } finally { await browser.close(); }
}
run().catch(err=>{console.error(err);process.exitCode=1;});
