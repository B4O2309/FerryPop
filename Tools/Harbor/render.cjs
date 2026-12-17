// Ferry Pop — Riviera. Rebuild the native UI art with Node.js and sharp.
// The background, ferry, dock and cargo crate are authored separately.
const sharp=require('sharp');
const path=require('node:path');
const out=path.resolve(__dirname,'../../Assets/Resources/Art/Harbor');
const many=(n,fn)=>Array.from({length:n},(_,i)=>fn(i)).join("");
const r=(x,y,w,h,b,c,e="none",t=0)=>`<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${b}" fill="${c}" stroke="${e}" stroke-width="${t}"/>`;
const p=(d,c,e="none",t=0)=>`<path d="${d}" fill="${c}" stroke="${e}" stroke-width="${t}"/>`;
const l=(d,c,w)=>p(d,"none",c,w);
const o=(x,y,a,b,c,e="none",t=0)=>`<ellipse cx="${x}" cy="${y}" rx="${a}" ry="${b}" fill="${c}" stroke="${e}" stroke-width="${t}"/>`;
const g=(x,y,obj,a=0,s=1)=>`<g transform="translate(${x} ${y}) rotate(${a}) scale(${s})">${obj}</g>`;
const fade=(a,obj)=>`<g opacity="${a}">${obj}</g>`;
let defs="",ix=0;
function grad(...colors){
 const name="g"+ix++;
 defs+=`<linearGradient id="${name}" x2="0" y2="1">`+colors.map((s,i)=>`<stop offset="${i/(colors.length-1)}" stop-color="#${s.slice(0,6)}" stop-opacity="${s.length==8?parseInt(s.slice(6),16)/255:1}"/>`).join("")+"</linearGradient>";
 return "url(#"+name+")";
}
function radial(...colors){
 const name="s"+ix++;
 defs+=`<radialGradient id="${name}">`+colors.map((s,i)=>`<stop offset="${i/(colors.length-1)}" stop-color="#${s.slice(0,6)}" stop-opacity="${s.length==8?parseInt(s.slice(6),16)/255:1}"/>`).join("")+"</radialGradient>";
 return "url(#"+name+")";
}
const jobs=[];
function save(name,w,h,content,scale=1){
 const svg=`<svg xmlns="http://www.w3.org/2000/svg" width="${w*scale}" height="${h*scale}" viewBox="0 0 ${w} ${h}" stroke-linejoin="round" stroke-linecap="round"><defs>${defs}</defs>${content}</svg>`;
 jobs.push(sharp(Buffer.from(svg)).png().toFile(path.join(out,name+".png")));
}
const pearl=grad('ffffff','fff9df','fff3cf','f8cb88'),ivory=grad('ffffff','fffef5','ffe8be'),silver=grad('ffffff','ffffff','cbe4ff','7bb5ec');
const edge=grad("fff3c4","ffa72a","b35a18","ffe476","c87a26"),gold=grad('ffffaf','ffe948','ffae0d','f78108');
const teal=grad('57ffda','16e7b6','00bf9d','008a88'),ocean=grad("6cfcff","26baf5","1686eb","1763cc");
const ink='#143b63', white='#ffffff',dark=grad("14365a","0d4972","14729a");
const sparkle=p("M0 -29 Q2 -3 23 0 Q2 3 0 29 Q-2 3 -23 0 Q-2 -3 0 -29",white);
const icons={
 Levels:(c)=>many(4,i=>r(-26+29*(i%2),-26+29*(i>>1),23,23,7,c)),
 Sound:c=>p("M-24 -10 H-16 L-6 -20 Q1 -25 1 -15 V15 Q1 25 -6 20 L-16 10 H-24 Q-28 10 -28 4 V-4 Q-28 -10 -24 -10Z",c)+l("M10 -10 Q19 0 10 10 M19 -19 Q37 0 19 19",c,6),
 Mute:c=>p("M-26 -10 H-16 L-6 -20 Q1 -25 1 -15 V15 Q1 25 -6 20 L-16 10 H-26Z",c)+l("M12 -8 L28 8 M12 8 L28 -8",c,7),
 Undo:c=>p("M-31 -14 L-7 -34 Q1 -39 1 -30 V-21 C32 -21 45 3 30 30 Q26 35 23 28 C22 12 16 4 1 4 V13 Q0 21 -7 16 L-31 -5 Q-36 -10 -31 -14Z",c),
 Restart:c=>l("M-25 -12A29 29 0 1 1 -24 17",c,14)+p("M-38 -30Q-38 -35 -33 -32L-6 -8 Q0 -2 -8 -1 L-35 2Q-40 3 -40 -4Z",c),
 Close:c=>l("M-18 -18L18 18M18 -18L-18 18",c,13)
};
const palette={
 Blue:[ocean,"#124ca1","#144b9e","#8cfdff"],
 Amber:[gold,"#c05410","#993b12","#fffcb3"],
 Red:[grad("ffaf6c","ff7559","fb4140","df3039"),"#af2533","#ad272c","#ffe9a8"],
 Green:[teal,"#046770","#006b71","#b5fff2"]
};
function jewel(color,icon){
 const [top,base,low,gloss]=palette[color];
 const rim=fade(.22,r(7,16,130,126,43,'#052844'))+r(8,9,128,128,41,"#764426",ink,3)+r(7,5,130,126,42,edge)+
 r(10,5,124,120,40,pearl,"#fffde3",2)+r(15,10,114,111,35,base,edge,2)+r(17,12,110,104,34,top,base,2)+
 fade(.2,p("M19 58V47Q20 14 52 14H92Q125 15 125 47V49Q95 34 19 58",white))+
 l("M24 46Q25 19 54 18 H89Q110 18 118 34",gloss,5)+fade(.53,l("M37 103Q42 109 62 109H84Q104 109 110 102",gloss,3))+
 g(38,25,o(0,0,9,4,white),-24)+o(26,38,2.8,3.6,white);
 if(icon==="Hint"){
 const bulb="M-15 11C-15 -2 -28 -1 -28 -18A28 27 0 0 1 28 -18 C28 -1 15 -2 15 11Z";
 return rim+g(72,69,p(bulb,grad("fffef0","fff7a0","ffa600"),"#c5650f",4)+l("M-18 -17 Q-17 -33 0 -34",white,7)+
 l("M-5 11L-9 -7Q0 0 9 -7L5 11","#ff8e1d",4)+r(-15,9,30,21,6,ink)+r(-7,26,14,9,4,ink)+r(-15,9,30,8,3,silver)+r(-13,18,26,7,3,silver)+
 l("M-37 -6l-7 3 M37 -6l7 3 M-36 -27l-6 -3 M36 -27l6 -3",white,5),12)+g(104,27,sparkle,10,.49);
 }
 let shapes='';
 for(const [y,c] of [[5,low],[3,low],[0,ivory]])shapes+=g(72,63+y,icons[icon](c),0,icon==="Levels"?.96:1);
 return rim+shapes;
}
for(const key of [...Object.keys(icons),"Hint"])save(key,144,144,jewel(({Hint:"Amber",Restart:"Green",Close:"Red"})[key]||"Blue",key),2);

function plaque(w,h,k,face){
 return fade(.32,r(4,8,w-8,h-9,k,ink))+r(4,4,w-8,h-9,k,edge,"#8d4725",2)+
 r(6,4,w-12,h-13,k-2,pearl,"#fff8c1",2)+r(11,9,w-22,h-22,k-6,face,edge,3)+
 fade(.14,r(17,12,w-34,h*.28,k-8,grad("ffffff","ffffff00")));
}
save("Crest",456,146,plaque(456,146,52,dark)+many(2,i=>g(36+384*i,48,p("M0 -10 L6 0 0 10 -6 0Z",gold),0,.95)),2);
save("Progress",360,38,r(1,1,358,36,18,"#092545","#428eae",2)+r(7,6,346,26,14,"#143f66"),2);
save("Fill",344,26,r(0,0,344,26,13,teal)+r(7,3,330,6,3,'#7dffe0'),2);
save("Note",716,76,r(3,4,710,70,35,grad("0029398f","032448c0"),"#ffffff",1.6),1);
save("Bay",100,100,fade(.94,r(2,4,96,94,18,grad("162136","26334d","283d57"),"#738492",2)+
 r(6,8,88,84,15,grad("293955","364768")))+fade(.72,l("M16 29 L16 23Q16 16 23 16H30 M70 16H77Q84 16 84 23V29 M84 71V77Q84 84 77 84H70M30 84H23Q16 84 16 77V71","#bac7dc",3)),2);
const road=r(3,3,114,134,19,grad("27334c","334760","456179"),"#8999a6",1.5)+r(6,9,108,125,16,grad("465c77","506984"));
save("Space",120,140,fade(.72,road)+fade(.7,l("M19 31V19H31 M89 19H101V31 M19 109V121H31 M89 121H101V109","#9daec0",2.6)),2);
save("Focus",120,140,r(2,2,116,136,18,grad("edfff9","4affda","19dec3"))+r(5,6,110,128,15,grad("419d9a","51a0a3","5ed6b8"))+
    fade(.4,r(8,9,104,122,14,'#27455f'))+r(35,129,50,4,2,"#b8fff0"),2);
save("Halo",120,140,r(5,5,110,130,17,"none","#ff970b",9)+r(5,5,110,130,17,"none","#fff843",6)+r(9,9,102,122,13,"none",white,2.5),2);
const starpath="M0 -46Q6 -46 10 -33L16 -19L36 -17Q52 -15 41 -3L25 11L30 32Q33 47 19 40L0 30L-19 40Q-33 47 -30 32L-25 11L-41 -3Q-52 -15 -36 -17L-16 -19L-10 -33Q-6 -46 0 -46Z";
save("Star",110,110,g(55,57,p(starpath,"#c65a12","#97401a",4))+g(55,52,p(starpath,gold,"#f48908",4)+l("M-35 -11L-11 -14 L-1 -36","#fff9c6",6)+p("M-4 -27 L9 -9 30 -8 0 1 -24 26 -18 7 -31 -7 -8 -9Z","#ffffa0")+g(-24,-10,sparkle,0,.54)),2);
save("Spark",64,64,g(32,32,sparkle),2);
save("Wave",96,96,o(48,48,43,43,'none',white,5),2);
save("Dot",48,48,o(24,24,23,23,white),2);
save("Flash",128,128,o(64,64,63,63,radial("ffffffff","ffffffb0","ffffff36","ffffff00")),2);
save("Ribbon",64,64,p("M25 1Q15 18 27 34T29 63H44Q54 47 42 31T41 1Z",grad("ffffff","afafaf","ffffff")),2);
save("Foot",180,48,o(90,24,89,23,radial("001831bb","00192f88","001f3900")),2);
for(const [k,[face,base,low,light]] of Object.entries(palette)){
 save("Button"+k,600,120,fade(.25,r(4,10,592,108,52,ink))+r(4,3,592,112,52,base,low,2)+r(5,2,590,103,52,face,base,2)+
    l("M24 32 Q36 10 64 10 H537 Q564 10 576 32",light,5)+fade(.22,l("M46 89Q60 96 77 96H525 Q547 96 557 89",white,4)),1);
}
for (const h of [700,950]){
 let outer=r(11,15,728,h-18,62,"#633e35","#113754",5)+r(9,5,732,h-24,62,edge,"#ffe18b",4)+r(19,10,712,h-44,55,ivory,"#a57549",3)+
    r(31,21,688,h-70,49,grad("fff9e7","fffcf4","fff5d6"),white,5);
 let screws=many(4,i=>g(i%2?681:69,i>>1?h-83:55,o(0,1,10,10,edge,"#b68959",2)+l("M-5 4L5 -3","#904f25",2)));
 save("Card"+h,750,h,outer+screws);
}
Promise.all(jobs).catch(error=>{console.error(error);process.exitCode=1});
