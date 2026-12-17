// Ferry Pop • Bến Hội An. Run node Tools/Harbor/render.cjs from the project.
// The river, boat, dock and freight are independent illustrations. This script
// builds the tactile painted controls, brass inlays and effect masks from paths.
const sharp = require("sharp");
const path = require("node:path");
const out = path.resolve(__dirname, "../../Assets/Resources/Art/Harbor");
const repeat = (n,fn) => Array.from({length:n}, (_,i)=>fn(i)).join("");
const rect = (x,y,w,h,b,c,e="none",t=0) =>
    `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${b}" fill="${c}" stroke="${e}" stroke-width="${t}"/>`;
const pathD = (d,c,e="none",t=0) => `<path d="${d}" fill="${c}" stroke="${e}" stroke-width="${t}"/>`;
const line = (d,c,w) => pathD(d,"none",c,w);
const oval = (x,y,a,b,c,e="none",t=0) =>
    `<ellipse cx="${x}" cy="${y}" rx="${a}" ry="${b}" fill="${c}" stroke="${e}" stroke-width="${t}"/>`;
const group = (x,y,obj,a=0,s=1) =>
    `<g transform="translate(${x} ${y}) rotate(${a}) scale(${s})">${obj}</g>`;
const fade = (a,obj) => `<g opacity="${a}">${obj}</g>`;
const mirror = obj => obj + group(0,0,obj,0,"-1 1");

const defs = [];
function wash(type,colors) {
    const id = "g" + defs.length;
    const xy = type==="linear" ? 'x2="0" y2="1"' : '';
    const stops = colors.map((c,i) =>
        `<stop offset="${i/(colors.length-1)}" stop-color="#${c.slice(0,6)}" stop-opacity="${c.length===8?parseInt(c.slice(6),16)/255:1}"/>`
    ).join("");
    defs.push(`<${type}Gradient id="${id}" ${xy}>${stops}</${type}Gradient>`);
    return `url(#${id})`;
}
const paint = (...colors) => wash("linear",colors);
const glow = (...colors) => wash("radial",colors);

// Pigment pools in the tooth of the paper. Seeded layers under a fine grain
// keep the same drawing on every build. HUD backgrounds may be scaled by Unity.
function pigment(bytes,width,height,scale,strength) {
    let seed = 8821;
    const noise = () => ((seed=Math.imul(seed,1664525)+1013904223>>>0) / 4294967296 - .5);
    const clamp = v => Math.max(0,Math.min(255,Math.round(v)));
    const layers = [[2,25],[5,17],[15,15],[46,14]].map(([size,contrast])=>{
        size *= scale;
        const cols = Math.ceil(width/size)+2;
        const pool = Float32Array.from({length:cols*(2+Math.ceil(height/size))},()=>noise()*contrast);
        return (x,y)=>{
            const u = x/size, v = y/size;
            const offset = Math.floor(u)+Math.floor(v)*cols;
            const a = u%1, b = v%1;
            return (pool[offset]*(1-a)+pool[offset+1]*a)*(1-b)+
                (pool[offset+cols]*(1-a)+pool[offset+cols+1]*a)*b;
        };
    });
    for(let y=0,i=0;y<height;y++) for(let x=0;x<width;x++,i+=4) {
        if(!bytes[i+3]) continue;
        let tone = noise()*28;
        for(const layer of layers) tone += layer(x,y);
        tone *= strength;
        bytes[i]   = clamp(bytes[i]+tone*1.09);
        bytes[i+1] = clamp(bytes[i+1]+tone);
        bytes[i+2] = clamp(bytes[i+2]+tone*.87);
    }
}
const jobs = [];
function save(name,w,h,content,scale=2,strength=1) {
    // Snapshot defs here so later drawings do not affect this sprite.
    const width=w*scale, height=h*scale;
    const svg=`<svg xmlns="http://www.w3.org/2000/svg" width="${width}" height="${height}" viewBox="0 0 ${w} ${h}" stroke-linejoin="round" stroke-linecap="round"><defs>${defs.join("")}</defs>${content}</svg>`;
    jobs.push(async()=>{
        const pixels=await sharp(Buffer.from(svg)).ensureAlpha().raw().toBuffer();
        if(strength) pigment(pixels,width,height,scale,strength);
        await sharp(pixels,{raw:{width,height,channels:4}}).png().toFile(path.join(out,name+".png"));
    });
}

const ink="#281822", white="#fff", honey="#ffb845";
const brass=paint("ffda6a","ffbc49","ec8c23","f9aa38");
const cream=paint("fff8d0","ffe4a2");
const lake=paint("155c58","005059","003e44");
const cinnabar=paint("bb361c","971718","861017");
const night=paint("086265","004754","00373f");
const flame=glow("fff9a8ff","fdb826da","f96010ae","e42f0300");
const glitter=pathD("M0 -29 Q3 -5 23 0 Q4 4 0 29 Q-2 4 -23 0 Q-3 -5 0 -29",white);
const lotus = c => mirror(
    pathD("M5 4 Q12 1 11 -9 L19 -14 Q20 4 5 4Z",c)+
    pathD("M6 7 Q18 4 20 -3 L31 -4 Q25 7 6 7Z",c)+
    pathD("M0 9Q8 6 15 9L23 12Q7 14 0 9",c))+
    pathD("M0 -19 Q13 -5 0 6 Q-13 -5 0 -19",c);

// Routed wooden plaques. The base, ochre edge, inky hairline, and lacquer
// share the same unique silhouette so the carved rim remains continuous.
function plaque(d,face,y=7,hint=false) {
    const edge=hint?"#ffce5e":brass;
    return group(0,y,pathD(d,"#70230e",ink,16))+
        group(0,y-1,pathD(d,"#903514","#491e18",12))+
        pathD(d,"#f49a28",ink,16)+
        pathD(d,face,edge,9)+
        pathD(d,"none",hint?"#9f260b":"#78351a",2.2);
}
function cord(length){
    const cordBody=rect(-6,2,12,length,6,paint("f9ce66","c17526"),ink,3);
    const twists=repeat(Math.floor((length-2)/9),i=>group(0,9*i+3,
        line("M-5 10Q-4 3 5 1","#663216",2.5)+line("M-3 12 Q-3 7 4 4","#ffe699",2.8)));
    return oval(0,length,10,11,ink,"#883e14",2)+cordBody+twists;
}
function bevel(icon) {
    return group(.6,2.6,icon(ink,ink,4.7))+icon(cream,ink,2.9);
}
const speaker = (c,e,t)=>pathD("M-29 -11 H-17 L-3 -24 Q3 -30 4 -21 V20 Q3 29 -3 24 L-17 12 H-29 Q-35 12 -35 6 V-5 Q-35 -11 -29 -11Z",c,e,t);
const stroke = (d,col,edge,t,size) => line(d,edge,size+t)+line(d,col,size);
const icon={
    Levels:(c,e,t)=>repeat(6,i=>rect(-31+(i%3)*22,-21+Math.floor(i/3)*24,19,20,5,c,e,t)),
    Sound:(c,e,t)=>speaker(c,e,t)+stroke("M12 -12Q24 0 12 12 M23 -21 Q42 0 23 21",c,e,t,6),
    Mute:(c,e,t)=>speaker(c,e,t)+stroke("M14 -9L32 9 M14 9L32 -9",c,e,t,6.5),
    Close:(c,e,t)=>stroke("M-18 -18L18 18M18 -18L-18 18",c,e,t,12),
    Undo:(c,e,t)=>pathD("M-48 -11 L-14 -40 Q-7 -45 -7 -37 V-27 C25 -28 49 -13 48 9 C47 32 19 40 4 38 Q-4 37 0 31 C24 28 34 6 4 4 L-7 4 V13 Q-8 21 -15 16 L-48 -6 Q-51 -9 -48 -11 Z",c,e,t),
    Restart:(c,e,t)=>pathD("M-42 -25 Q-41 -34 -34 -29 L-28 -25 C-9 -50 32 -43 41 -10 C52 28 3 61 -29 28 L-37 17 Q-39 13 -33 10 L-24 6 Q-20 4 -17 9 C-3 32 33 14 23 -7 C17 -21 -3 -25 -15 -13 L-8 -7 Q-4 -2 -12 0 L-36 5 Q-43 6 -43 -1 Z",c,e,t)
};
const cornerD="M-57 1V-16Q-56 -35 -41 -39Q-38 -45 -28 -45H28Q38 -45 41 -39Q56 -35 57 -16V16Q56 36 40 39Q37 45 27 45H-27Q-37 45 -40 39Q-56 36 -57 16Z";
for(const name of ["Sound","Mute","Levels"]){
    const item=group(68,83,plaque(cornerD,lake,6)+
        line("M-60 -12 Q-60 -38 -41 -41 L-35 -47 H-16","#fff399",2.5)+
        line("M-51 -20 Q-51 -34 -35 -34","#338076",2.6)+bevel(icon[name]));
    const knot=group(68,0,line("M-16 33L-2 19L16 33",ink,8)+line("M-16 33L-2 19L16 33",honey,4)+cord(23));
    save(name,136,148,item+knot);
}
save("Close",110,110,group(55,52,plaque(cornerD,cinnabar,6)+bevel(icon.Close),0,.81));

const header="M210 11 Q225 25 265 22 C306 21 330 31 337 60 Q358 59 368 79 Q406 80 408 120 Q409 156 370 160 Q365 174 338 174 H82 Q55 174 50 160 Q11 156 12 120 Q14 81 52 79 Q62 59 83 60 C90 31 114 21 155 22 Q194 25 210 11 Z";
save("Crest",420,188,plaque(header,cinnabar,4)+
    line("M90 60 Q98 30 149 29 Q193 31 210 17 L223 24","#de561f",3)+
    line("M88 42 Q103 14 151 17 Q193 20 207 8","#ffe08e",2.1)+
    group(56,121,lotus(cream),0,.91)+group(364,121,lotus(cream),0,.91));
const progress="M8 14Q10 4 22 4H224Q237 4 238 14Q245 19 243 28Q245 37 238 42Q236 52 224 52H22Q10 52 8 42Q1 37 3 28Q1 18 8 14Z";
save("Progress",246,56,pathD(progress,paint("002e39","004651"),"#ffdd8a",4.8));
save("Fill",232,42,rect(0,0,232,42,19,paint("137864","0d8876","005f5e")),2,.65);
save("Note",716,76,fade(.96,rect(2,4,712,68,32,night,ink,3)+rect(6,8,704,60,29,"none","#f3c15c",3)),1,.58);

// One hand-turned brass lamp doubles as a lightbulb and a Hoi An lantern.
// The socket of the hint variant replaces a silk tassel.
function lantern(bulb){
    const body="M-10 -35 C-36 -29 -43 -2 -29 13 Q-11 28 -11 32 L11 32 Q11 28 29 13 C43 -2 36 -29 10 -35Z";
    const paper=paint("ff7a0b","ffb308","ffe660","fd8a0c");
    const inner=glow("fffddc","ffe955","ffae1200");
    const ribs=mirror(
        line("M7 -35 C26 -10 22 5 9 31","#ed6a00",3.3)+
        line("M13 -34 C37 -19 30 1 25 9","#c94b04",2.5)+
        line("M8 -31Q18 -19 18 -10","#ffe673",2)
    );
    const socket=rect(-15,29,30,11,4,paint("fff3ce","71889b","294453"),ink,3)+
        rect(-14,39,28,10,4,paint("faf4d5","516674","242d40"),ink,3)+
        rect(-9,48,18,6,3,ink)+line("M-9 32H1 M-8 42H-2","#ffefc9",3);
    const tassel=rect(-13,30,26,9,3,"#65221d",ink,3)+
        rect(-8,39,16,4,2,honey,ink,2)+
        pathD("M-3 43H3Q6 66 11 69Q0 73 -11 69Q-6 65 -3 43","#cf3112",ink,2)+
        line("M0 44V68M-3 47L-5 68","#ffad32",2);
    return oval(0,-3,86,80,flame)+
        rect(-13,-44,26,11,4,paint("a4542b","412334"),ink,3)+
        line("M-8 -42 H0","#ffac47",2.5)+
        pathD(body,paper,"#651815",4)+
        pathD(body,"none","#a32806",2)+ribs+
        oval(0,0,32,27,inner)+
        line("M-29 -11Q-27 -19 -21 -23","#fff891",3.5)+
        group(0,-6,glitter,0,.52)+
        (bulb?line("M-6 29Q-5 14 -15 -3Q1 14 14 -4Q5 15 6 29","#fffbe1",3.3)+socket:tassel);
}
const tallSign="M14 139V94 Q14 72 38 68 Q48 43 79 42 Q88 32 108 32 Q129 32 137 42 Q168 43 178 68 Q203 72 202 94 V171 Q202 188 182 190 Q176 205 156 205 H60 Q40 205 34 190 Q14 188 14 171Z";
function action(name){
    const special=name==="Hint";
    const color=special?paint("e73f11","c72a0a","931817","891013"):paint("246255","095a56","004244");
    const wear=fade(.46,line("M21 116V94Q23 76 43 76Q51 51 82 49Q94 39 106 39",special?"#f77e22":"#929149",3)+
        line("M26 130V114 M28 99V94Q29 81 45 81",special?"#ff773a":"#819d70",2)+
        line("M52 194H88 M97 194H118 M166 183Q181 183 182 161",special?"#d62612":"#136b64",3));
    const rim=plaque(tallSign,color,7,special)+wear+
        line("M9 95Q9 68 35 63Q45 39 77 37Q88 27 106 27",special?"#fff8d8":"#fff8a7",3.8)+
        line("M9 97V142 M129 35L137 37Q161 37 172 49","#ffda68",2.7);
    const bulb=group(108,91,lantern(true)+mirror(
        group(0,2,line("M44 -17L65 -23 M45 2L63 6 M39 19L51 33","#922110",7)+
            line("M44 -17L65 -23 M45 2L63 6 M39 19L51 33","#fff5a3",5))
    ));
    return rim+group(108,0,cord(38))+
        (special?bulb:group(108,101,bevel(icon[name]),0,.96));
}
for(const name of ["Undo","Restart","Hint"])save(name,216,224,action(name));

// Make the recessed board quiet at rest. Optional translucent corner
// registration marks stay legible around the sole empty tile in level 3.
const corners="M15 32V24Q15 16 23 16H32 M88 16 H97Q105 16 105 24V32 M15 108V116Q15 124 23 124H32 M88 124H97Q105 124 105 116V108";
save("Space",120,140,fade(.063,rect(7,8,106,124,15,"#bddac4"))+
    fade(.33,line(corners,"#c6f4e5",2.9)),2,.18);
function halo(core){
    // Concentric strokes approximate light scattering, not a flat border.
    const light = core?"#ffba00":"#16ff5c";
    const bright= core?"#ffff16":"#74f567";
    const contour=(w,color,opacity)=>fade(opacity,rect(5,6,110,128,33,"none",color,w));
    return fade(.09,rect(4,5,112,130,33,light))+
        contour(28,light,.04)+contour(23,light,.07)+contour(18,light,.08)+
        contour(13,light,.12)+contour(9,light,.3)+contour(7,bright,.62)+
        contour(4.8,bright,1)+contour(3.6,core?"#fffddb":"#edffe7",1);
}
save("Focus",120,140,halo(false),2,.22);
save("Halo",120,140,halo(true),2,.21);
const bay="M16 3 L82 3Q94 3 94 16 L96 60Q96 73 83 73 L15 73Q2 73 3 60 L5 16Q5 3 16 3Z";
save("Bay",98,76,fade(.16,pathD(bay,"#003440",ink,5))+
    `<path d="${bay}" stroke-linecap="butt" stroke-dasharray="26 1 23 1 43 3 22 1 24 1 39 1 28 1.5 33 3 23 1" fill="none" stroke="#fff2bf" stroke-width="4.3"/>`,2,.56);

const starpath="M0 -46 Q6 -46 10 -33L16 -19L36 -17Q52 -15 41 -3L25 11L30 32Q33 47 19 40L0 30L-19 40Q-33 47 -30 32L-25 11L-41 -3Q-52 -15 -36 -17L-16 -19L-10 -33Q-6 -46 0 -46Z";
save("Star",110,110,group(55,58,pathD(starpath,"#d74819",ink,5))+
    group(55,52,pathD(starpath,paint("fff769","ffcf0c","fda112"),"#812211",3.5)+
        line("M-38 -10L-13 -12L-1 -36","#fff9c6",5)+
        pathD("M1 -30L11 -11 38 -10 16 9 20 30 1 20 -19 30 -14 10 -29 -4 -7 -5Z","#ffdc38")+
        group(0,1,lotus("#e9630e"),0,.53)+group(-23,-14,glitter,0,.5)),2,.56);

// White masks are multiplied by the gameplay palette at runtime.
save("Spark",64,64,group(32,32,glitter),2,0);
save("Wave",96,96,oval(48,48,43,43,"none",white,4.5)+
    fade(.64,line("M23 23Q36 10 49 13 M66 79Q77 74 81 62",white,2)),2,0);
save("Dot",48,48,pathD("M24 43Q-9 26 13 5Q23 17 27 6Q44 19 24 43Z",white)+
    fade(.5,pathD("M23 38Q17 26 18 16Q25 28 23 38","#d7d7d7")),2,0);
save("Flash",128,128,oval(64,64,63,63,glow("ffffffff","ffffffb0","ffffff36","ffffff00")),2,0);
save("Ribbon",64,64,pathD("M25 1Q15 18 27 34T29 63H44Q54 47 42 31T41 1Z",paint("ffffff","bfbfbf","ffffff")),2,0);
save("Foot",180,48,oval(90,24,89,23,glow("200e1fbc","00192a89","001f3100")),2,0);

// Menu and post-game panels. Keep a clear center column for live labels.
const palette = {
    Blue:night,
    Green:paint("389061","16805d","005445"),
    Red:cinnabar,
    Amber:paint("f79219","ea5309","bb3009")
};
const row="M12 57Q12 22 42 22Q45 10 65 10H535Q555 10 558 22Q588 22 588 57Q588 92 558 92Q555 104 535 104H65Q45 104 42 92Q12 92 12 57Z";
for(const [k,face] of Object.entries(palette)){
    const accent=k==="Blue"?"#24948a":k==="Green"?"#5aab7c":"#ffaa35";
    save("Button"+k,600,120,plaque(row,face,6)+
        line("M22 54Q22 29 47 29Q50 18 68 18H225 M256 18H335",accent,3)+
        line("M7 48Q12 18 39 17Q44 5 65 5H365","#ffdc79",2)+
        fade(.94,group(48,58,lotus("#ffc95d"),0,.64)+group(551,58,lotus("#ffc95d"),0,.64)),1,.79);
}
function card(h){
    const sign=`M14 94 Q14 54 52 52 Q54 15 94 15 H656 Q696 15 698 52 Q736 54 736 94
        V${h-104} Q736 ${h-64} 698 ${h-62} Q696 ${h-25} 656 ${h-25} H94
        Q54 ${h-25} 52 ${h-62} Q14 ${h-64} 14 ${h-104}Z`;
    const paper=paint("fff8df","fff5d9","ffe9b3");
    const inset=`M34 112 Q34 75 68 71 Q75 34 110 34 H640 Q674 34 682 71 Q716 75 716 112
        V${h-122} Q716 ${h-85} 682 ${h-81} Q675 ${h-44} 640 ${h-44} H110
        Q75 ${h-44} 68 ${h-81} Q34 ${h-85} 34 ${h-122}Z`;
    const fringes=mirror(line("M-205 1H-43 M-180 6H-60","#c2713b",2)+
        pathD("M-226 1L-217 -4L-208 1L-217 6Z","#c2713b"));
    const sep=group(375,157,fringes+lotus("#af4c25"));
    const lamps=group(375,0,mirror(
        line("M-262 34V103","#501f25",5)+line("M-262 34V103","#d19e35",2)+
        group(-262,132,lantern(false),0,1.17)));
    const tails=group(375,h-80,mirror(
        line("M-289 0Q-245 1 -240 -8Q-221 -25 -193 3Q-218 -12 -231 3Q-258 13 -289 0Z","#da8a3b",2)+
        group(-268,-1,lotus("#ae3b21"),0,1.19)));
    return plaque(sign,cinnabar,7)+pathD(inset,paper,"#f7b641",5)+
        pathD(inset,"none","#94491c",2)+tails+
        (h===950 ? sep : lamps+group(375,249,fringes+lotus("#b9451d"),0,.78));
}
for(const h of [700,950]) save("Card"+h,750,h,card(h),1,.54);

(async()=>{
    for (const job of jobs) await job();
    console.log(`Rendered ${jobs.length} Hoi An sprites in ${out}`);
})().catch(error=>{console.error(error);process.exitCode=1});
