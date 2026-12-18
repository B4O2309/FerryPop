// node Tools/Check/web-home.cjs [--mobile] [--html path/to/FerryPop.html]
// This test checks the first three shipping boards in a fresh Chrome profile.
"use strict";
const assert=require("node:assert/strict");
const path=require("node:path"),fs=require("node:fs"),{pathToFileURL}=require("node:url");
const {chromium}=require("playwright");
const sharp=require("sharp");
const root=path.resolve(__dirname,"../..");
const args=process.argv.slice(2),mobile=args.includes('--mobile');
const html=args.includes('--html')?path.resolve(args[args.indexOf('--html')+1]):path.join(root,'Build/FerryPop.html');
const out=path.join(root,'Build/Tests/Home',mobile?'mobile':'desktop');
const wait=ms=>new Promise(resolve=>setTimeout(resolve,ms));
function level(id){
  const file=path.resolve(root,'Assets/Resources/Levels/0'+id+'.json');
  const {rows,border,trayCapacity:n}=JSON.parse(fs.readFileSync(file,'utf8').replace(/^\uFEFF/,''));
  const {thickness:t,left=0,right=0,top=0,bottom=0}=border;
  const cols=rows[0].length,h=rows.length,dx=746/(cols+(2*t+left+right)/100),dy=746/(h+(2*t+top+bottom)/100);
  const cell=i=>[450+dx*((left-right)*.005+i%cols-(cols-1)*.5),898+dy*((top-bottom)*.005+Math.floor(i/cols)-(h-1)*.5)];
  const s=Math.max(1,Math.min(1.3,7/Math.max(n,cols,h+1)));
  const bay=i=>[450+(i-(n-1)/2)*98*s,380+52*(s-1)];
  return {cell,s,bay,n};
}
const log=[],errors=[],report={html,mobile,log,errors};
const count=key=>log.filter(s=>s.includes('[Ferry Pop] '+key)).length;
const checkErrors=()=>assert.deepEqual(errors,[],'Runtime errors: '+errors.join('\n'));
async function until(key,previous=0,timeout=30000){
  const end=Date.now()+timeout;
  while(count(key)<=previous&&Date.now()<end&&!errors.length)await wait(60);
  checkErrors();
  assert(count(key)>previous,'Timed out waiting for '+key+' #'+(previous+1));
}
let browser,page;
async function run(){
  fs.mkdirSync(out,{recursive:true});
  assert(fs.existsSync(html),'Missing player '+html);
  browser=await chromium.launch({headless:true,channel:'chrome',
    args:['--mute-audio','--enable-unsafe-swiftshader','--autoplay-policy=no-user-gesture-required']});
  page=await browser.newPage({viewport:mobile?{width:390,height:844}:{width:720,height:1280},isMobile:mobile,hasTouch:mobile,deviceScaleFactor:1});
  page.on('console',m=>{
    const s=m.text().trim();
    if(s.includes('[Ferry Pop]')){log.push(s);console.log(s)}
    if(/Exception:|RuntimeError:|abort\(/.test(s))errors.push(s);
  });
  page.on('pageerror',e=>errors.push(e.message));
  page.on('dialog',async d=>{errors.push(d.message());await d.dismiss()});
  await page.addInitScript(()=>{
    const orig=AudioNode.prototype.connect;
    AudioNode.prototype.connect=function(dest,...rest){
      if(dest instanceof AudioDestinationNode){
        if(window.meter?.context!==this.context)window.meter=this.context.createAnalyser();
        orig.call(this,window.meter);
      }
      return orig.call(this,dest,...rest);
    };
  });
  const peak=()=>page.evaluate(async()=>{
    let peak=0;
    for(let i=0;i<8;i++){
      const a=window.meter;
      if(a){
        const data=new Float32Array(a.fftSize);
        a.getFloatTimeDomainData(data);
        for(const v of data)peak=Math.max(peak,Math.abs(v));
      }
      await new Promise(r=>setTimeout(r,45));
    }
    return peak;
  });
  await page.goto(pathToFileURL(html).href,{timeout:95000});
  await page.waitForSelector('section',{state:'detached',timeout:95000});
  await until('Splash');
  await until('Home');
  assert(log.findIndex(s=>s.includes('] Splash'))<log.findIndex(s=>s.includes('] Home')),'Splash must precede Home');
  await wait(850);
  const box=await page.locator('canvas').boundingBox();
  const xy=(x,y)=>[box.x+box.width*x/900,box.y+box.height*y/1600];
  const tap=async(x,y,ms=550)=>{
    if(mobile)await page.touchscreen.tap(...xy(x,y));
    else await page.mouse.click(...xy(x,y),{delay:80});
    await wait(ms);
    checkErrors();
  };
  async function shot(name){
    const bytes=await page.screenshot({path:path.join(out,name+'.png')});
    const {data,info}=await sharp(bytes).removeAlpha().raw().toBuffer({resolveWithObject:true});
    return function patch([x,y],w,h,fn){
      const [l,t]=xy(x-w/2,y-h/2).map(Math.round),[r,b]=xy(x+w/2,y+h/2).map(Math.round);
      const result=[];
      for(let j=t;j<b;j++)for(let i=l;i<r;i++){
        const k=(j*info.width+i)*info.channels;
        if(fn)result.push(+fn(data[k],data[k+1],data[k+2]));
        else result.push(data[k],data[k+1],data[k+2]);
      }
      return fn?result.reduce((sum,v)=>sum+v,0)/result.length:result;
    };
  }
  function diff(a,b,...region){
    const one=a(...region),two=b(...region);
    return one.reduce((sum,v,i)=>sum+Math.abs(v-two[i]),0)/one.length;
  }
  const first=await shot('01-home');
  await tap(824,78);
  const muted=await shot('02-muted'),silent=await peak();
  await tap(824,78);
  const playing=await shot('03-unmuted'),loud=await peak();
  const icon=[[824,78],76,76];
  report.audio={silent,loud,iconMuted:diff(first,muted,...icon),iconRestored:diff(first,playing,...icon)};
  console.log('Home speaker',report.audio);
  assert(loud>.0001&&silent<.00001,'Home WebAudio mute/unmute failed');
  assert(report.audio.iconMuted>2&&report.audio.iconRestored<report.audio.iconMuted*.6,'Sound icon did not toggle back');
  await tap(611,1374);
  const help=await shot('04-help');
  await tap(759,344);
  const closed=await shot('05-closed');
  const center=[[450,800],420,460];
  assert(diff(help,playing,...center)>12&&diff(help,closed,...center)>12,'Help did not open and close');
  await tap(300,1385);
  await shot('06-pick');
  await tap(450,816);
  await until('Ready 3');
  await wait(400);
  const l3=level(3),l1=level(1);
  const yellow=(r,g,b)=>r>165&&g>98&&r-b>100&&g-b>60;
  const chroma=(r,g,b)=>Math.max(r,g,b)-Math.min(r,g,b)>110&&Math.max(r,g,b)>125;
  function dock(frame,expected,key){
    const at=p=>frame(p,73*l3.s,82*l3.s,yellow);
    const tile=at(l3.cell(7)),bay=at(l3.bay(0));
    const berths=Array.from({length:l3.n},(_,i)=>frame(l3.bay(i),79*l3.s,88*l3.s,chroma));
    console.log(key,report[key]={tile,bay,berths});
    assert(expected?tile<.08&&bay>.15:tile>.15&&bay<.08,key+' yellow car position');
    assert(berths.every((v,i)=>i<expected?v>.17:v<.09),key+' unexpected dock occupancy');
  }
  dock(await shot('07-level3'),0,'initial');
  await tap(...l3.cell(7),1550);
  dock(await shot('08-docked'),1,'docked');
  async function home(id){
    const prev=count('Home');
    await tap(87,81);
    await shot(id+'-game-menu');
    await tap(607,1180);
    await until('Home',prev);
    await shot(id+'-home');
  }
  await home('09');
  const loads=count('Ready 3');
  await tap(450,1180,850);
  dock(await shot('10-resumed'),1,'resumed');
  assert.equal(count('Ready 3'),loads,'Resume reloaded L3');
  async function practice(id){
    await home(id);
    await tap(611,1374);
    await shot(id+'-help');
    const previous=count('Tutorial 1'),loads=count('Ready 1');
    await tap(450,1201);
    await until('Ready 1',loads);
    await until('Tutorial 1',previous,3000);
    await shot(id+'-lesson');
  }
  await practice('11');
  await tap(790,1425);
  await until('Lesson 1 skipped',0,3000);
  const idle=await shot('12-skipped');
  // The old lightbulb and H key must not start a solver route.
  // Ignore the spinning propellers and sky by sampling the central deck.
  const aisle=[[450,685],122,336];
  await tap(75,1326);
  const oldTap=await shot('12-old-tap');
  await page.keyboard.press('h',{delay:150});
  await wait(400);
  const oldKey=await shot('12-old-key');
  assert(diff(idle,oldTap,...aisle)<2,'Route appeared after tapping the former hint area');
  assert(diff(idle,oldKey,...aisle)<2,'Route appeared after pressing H');
  const tutorials=count('Tutorial 1'),starts=count('Ready 1');
  await page.keyboard.press('r',{delay:160});
  await until('Ready 1',starts,6000);
  await wait(650);
  await shot('13-restart');
  assert.equal(count('Tutorial 1'),tutorials,'R reopened skipped L1 lesson');
  await practice('14');
  for(const car of [6,8,12])await tap(...l1.cell(car),750);
  await until('Lesson 1 complete',0,6500);
  await wait(800);
  await shot('15-complete');
  // Keep playing after the example, then verify an interleaved triple in L2.
  for(const car of [11,10,16,13,14,18])await tap(...l1.cell(car),310);
  await until('Outcome 1 first=True');
  await wait(1900);
  await tap(450,937);
  await until('Tutorial 2');
  await wait(760);
  const l2=level(2);
  for(const [i,car] of [5,9,7,13].entries()){
    await tap(...l2.cell(car),i===3?1550:1020);
    const frame=await shot('16-order-'+(i+1));
    const occupied=[1,2,3,1][i];
    for(let j=0;j<l2.n;j++){
      const value=frame(l2.bay(j),72*l2.s,81*l2.s,chroma);
      assert(j<occupied?value>.15:value<.09,'Unexpected berth '+j+' after tap '+(i+1));
    }
    if(i===1||i===3)assert(frame(l2.bay(i===1?1:0),73*l2.s,82*l2.s,yellow)>.15,'Missing yellow car');
  }
  await until('Lesson 2 complete');
  const homes=count('Home'),ready=count('Ready 2');
  await page.reload({timeout:95000});
  await until('Home',homes,95000);
  await wait(850);
  await tap(450,1180,900);
  await until('Ready 2',ready);
  assert.equal(count('Tutorial 2'),1,'L2 tutorial repeated after reload');
  await shot('17-continue');
  checkErrors();
  report.pass=true;
  console.log('PASS Splash, Home speaker, help, picker, L3 dock+resume, L1 skip, practice replay, L2 mixed colors and reload');
}
run().catch(async err=>{
  console.error(err);
  report.pass=false;
  report.error=String(err.stack||err);
  process.exitCode=1;
  if(page)await page.screenshot({path:path.join(out,'failure.png'),timeout:3000}).catch(()=>{});
}).finally(async()=>{
  await browser?.close();
  fs.writeFileSync(path.join(out,'report.json'),JSON.stringify(report,null,2)+'\n');
});
