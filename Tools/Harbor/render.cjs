// Ferry Pop • Cảng Mây. Run node Tools/Harbor/render.cjs with sharp installed.
// Pass sprite names to render only those assets, e.g. ReserveBay BoosterCount.
// SVG paths define silhouettes. Surface normals, vinyl highlights and occlusion
// are baked into transparent sprites here, not computed on the player's device.
const sharp = require("sharp");
const path = require("node:path");
const out = path.resolve(__dirname, "../../Assets/Resources/Art/Harbor");
const sat = x => Math.max(0, Math.min(1, x));
const rgb = hex => hex.match(/../g).map(s => parseInt(s,16));
const repeat = (n,fn) => Array.from({length:n}, (_,i)=>fn(i)).join("");
const shape = d => `<path d="${d}"/>`;
const line = (d,t) => `<path d="${d}" stroke="white" stroke-width="${t}" fill="none" stroke-linecap="round"/>`;
const oval = (x,y,a,b=a)=>`<ellipse cx="${x}" cy="${y}" rx="${a}" ry="${b}"/>`;
const group = (x,y,object,s=1,a=0)=>`<g transform="translate(${x} ${y}) rotate(${a}) scale(${s})">${object}</g>`;
const capsule = (x,y,w,h,r,k=.665)=>{
    const a=x-w/2,b=y-h/2,c=x+w/2,d=y+h/2,j=r*(1-k);
    return shape(`M${a+r} ${b} H${c-r} C${c-j} ${b} ${c} ${b+j} ${c} ${b+r}
        V${d-r} C${c} ${d-j} ${c-j} ${d} ${c-r} ${d}
        H${a+r} C${a+j} ${d} ${a} ${d-j} ${a} ${d-r}
        V${b+r} C${a} ${b+j} ${a+j} ${b} ${a+r} ${b}Z`);
};
const star = shape("M-9 -40Q0 -55 9 -40L18 -22 37 -19Q54 -17 43 -4L28 11 31 31Q34 48 18 41L0 32 -18 41Q-34 48 -31 31L-28 11 -43 -4Q-54 -17 -37 -19L-18 -22Z");
const glint = shape("M0 -29 Q4 -4 25 0 Q4 4 0 29 Q-4 4 -25 0 Q-4 -4 0 -29");
const palette = {
    Blue:["529cff","135edb"], Green:["50f6c1","0cb168"],
    Amber:["ffac3f","fa6f0d"], Red:["ff748b","ed334c"],
    Iris:["758bfc","3548ac"], Ivory:["fffdf8","eee2e1"],
    Pearl:["ffffff","f4effd"], Gold:["ffe337","ffb109"],
    Trim:["ffffff","ffe7cd"], Board:["ffffff","fff7f2"]
};

// Euclidean distance to the nearest mask edge. First seek the nearest
// outside pixel in each row, then the lower envelope of squared distances
// contributed by those rows to each column.
function distance(alpha,w,h) {
    const d=new Float32Array(w*h), v=new Int32Array(h), z=new Float32Array(h+1);
    for(let row=0;row<w*h;row+=w) {
        let near=-1;
        for(let x=0;x<w;x++) {
            if(alpha[row+x]<128) near=x;
            d[row+x]=x-near;
        }
        near=w;
        for(let x=w-1;x>=0;x--) {
            if(!d[row+x]) near=x;
            d[row+x]=Math.min(d[row+x],near-x)**2;
        }
    }
    const column=new Float32Array(h);
    for(let x=0;x<w;x++){
        for(let y=0;y<h;y++) column[y]=d[x+y*w];
        let k=0;
        v[0]=0;z[0]=-Infinity;z[1]=Infinity;
        for(let y=1;y<h;y++){
            let crossing;
            for(;;){
                const i=v[k];
                crossing=((column[y]-column[i])/(y-i)+y+i)/2;
                if(crossing>z[k]) break;
                --k;
            }
            v[++k]=y; z[k]=crossing; z[k+1]=Infinity;
        }
        k=0;
        for(let y=0;y<h;y++){
            while(z[k+1]<y) k++;
            d[x+y*w]=Math.sqrt((y-v[k])**2+column[v[k]]);
        }
    }
    return d;
}

const jobs=[];
const selected=new Set(process.argv.slice(2));
function tile(name,width,height,scale=2){
    const w=width*scale,h=height*scale,layers=[];
    const paint=(body,options)=>{layers.push({body,...options});};
    const flat=(body,color,opacity=1,blur=0,dx=0,dy=0)=>paint(body,{color,opacity,blur,dx,dy});
    const vinyl=(body,colors,radius,options={})=>{
        if(typeof colors==="string") colors=palette[colors];
        paint(body,{colors,radius,...options});
    };
    const cast=(body,depth=6,color="201951")=>{
        flat(body,color,.26,depth,depth*.24,depth*.85);
        flat(body,color,.31,depth*.36,0,depth*.45);
    };
    if(!selected.size || selected.has(name)) jobs.push(async()=>{
        const result=Buffer.alloc(w*h*4);
        function blend(i,a,r,g,b){
            if(a<=0)return;
            const old=result[i+3]/255*(1-a), sum=a+old;
            result[i]=Math.round((r*a+old*result[i])/sum);
            result[i+1]=Math.round((g*a+old*result[i+1])/sum);
            result[i+2]=Math.round((b*a+old*result[i+2])/sum);
            result[i+3]=Math.round(255*sum);
        }
        for(const {body,opacity=1,dx=0,dy=0,color,colors,blur=0,radius,gloss=.38,inset=false,top=0,bottom=height} of layers){
            const svg=`<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}" viewBox="0 0 ${width} ${height}" fill="white">${group(dx,dy,body)}</svg>`;
            const src=sharp(Buffer.from(svg)).extractChannel("alpha");
            if(blur) src.blur(blur*scale);
            const a=await src.raw().toBuffer();
            if(color){
                const [r,g,b]=rgb(color);
                for(let i=0;i<a.length;i++) if(a[i]) blend(4*i,a[i]*opacity/255,r,g,b);
                continue;
            }
            const d=distance(a,w,h),[start,end]=colors.map(rgb);
            const spread=Math.max(2,Math.round(scale*radius*.23));
            const shades=[];
            for(let y=0,i=0;y<h;y++)for(let x=0;x<w;x++,i++){
                if(!a[i])continue;
                const t=sat((y/scale-top)/(bottom-top));
                let shade=1,light=0;
                const rim=sat(1-Math.max(0,d[i]-.45)/(scale*radius));
                if(rim>0) {
                    const gx=d[i-Math.min(x,spread)]-d[i+Math.min(w-1-x,spread)];
                    const gy=d[i-w*Math.min(y,spread)]-d[i+w*Math.min(h-1-y,spread)];
                    const f=(inset?-1:1)*rim/Math.max(.01,Math.sqrt(gx*gx+gy*gy));
                    const nx=gx*f,ny=gy*f,nz=Math.sqrt(sat(1-nx*nx-ny*ny));
                    const diffuse=.53*(nz-1)-.46*nx-.71*ny;
                    shade+=Math.min(0,diffuse)*(inset?.32:.245);
                    const spec=sat(.84*nz-.31*nx-.445*ny);
                    light=sat(Math.max(0,diffuse)*.47+gloss*Math.pow(spec,42)+
                        sat(-ny-.15*nx)*Math.pow(rim,9)*.70);
                }
                for(let c=0;c<3;c++){
                    const base=start[c]*(1-t)+end[c]*t;
                    shades[c]=255*light+(1-light)*shade*base;
                }
                blend(4*i,a[i]*opacity/255,shades[0],shades[1],shades[2]);
            }
        }
        // Fine molded grain, seeded independently per sprite.
        let seed=313;
        const next=()=>((seed=Math.imul(seed,1664525)+1013904223>>>0)/4294967296);
        for(let i=0;i<result.length;i+=4){
            if(!result[i+3])continue;
            const dust=(next()+next()-1)*6.2;
            for(let c=i;c<i+3;c++)result[c]=Math.round(sat((result[c]+dust)/255)*255);
        }
        await sharp(result,{raw:{width:w,height:h,channels:4}}).png().toFile(path.join(out,name+".png"));
    });
    return {flat,cast,vinyl};
}

// A key is built from a colored cushion, a raised face and a separate icon.
function key(tile,body,color,r=24,depth=6){
    tile.cast(body,depth*.92);
    tile.vinyl(body,color,r,{dy:depth*.7,gloss:.14});
    tile.vinyl(body,color,r,{gloss:.49});
}
function relief(tile,body,size,material="Pearl"){
    tile.cast(body,Math.min(5,size*.8),"160e3a");
    tile.vinyl(body,material,size,{dy:size*.24,gloss:.15});
    tile.vinyl(body,material,size,{gloss:.35});
}

const speaker=shape("M-27 -11H-18L-3 -24Q3 -28 3 -20V19Q3 27 -3 23L-18 11H-27Q-32 11 -32 6V-6Q-32 -11 -27 -11Z");
const halfCycle=shape("M-44 -12C-34 -49 10 -49 29 -30L36 -37Q42 -43 43 -34L43 -11Q43 -5 36 -5H13Q6 -5 11 -11L17 -18C4 -29 -20 -27 -26 -8C-29 2 -47 0 -44 -12Z");
const bulb=shape("M-14 23C-14 10 -31 13 -31 -9C-31 -47 31 -47 31 -9C31 13 14 10 14 23Q14 25 11 25H-11Q-14 25 -14 23Z")+
    capsule(0,32,32,10,5)+capsule(0,43,22,9,5)+
    repeat(3,i=>group(0,-9,capsule(0,-46,11,20,5.5),1,(i-1)*41));
const icons={
    Levels:repeat(4,i=>capsule(-15+30*(i%2),-15+30*Math.floor(i/2),24,24,7)),
    Sound:speaker+line("M11 -10Q22 0 11 10M20 -18Q40 0 20 18",6),
    Mute:speaker+line("M12 -9L30 9M12 9L30 -9",6),
    Close:line("M-18 -18L18 18M18 -18L-18 18",13),
    Undo:shape("M-40 -20L-10 -44Q-3 -50 -3 -40V-28C46 -30 55 11 34 32C28 39 18 36 21 28C28 8 17 -1 -3 -1V10Q-3 18 -11 13L-40 -9Q-47 -15 -40 -20Z"),
    Restart:halfCycle+group(0,0,halfCycle,1,180), Hint:bulb
};
// Secondary actions share the small enamel frame used in the header.
for(const name of ["Levels","Sound","Mute","Close","Hint","Restart"]){
    const t=tile(name,122,122);
    const back=capsule(61,58,118,112,44);
    t.vinyl(back,"Trim",18,{dy:4});
    t.vinyl(back,"Ivory",16);
    key(t,capsule(61,56,95,88,34),name==="Close"?"Red":"Iris",15,4);
    const scale=name==="Hint"?.61:name==="Restart"?.70:1;
    relief(t,group(61,name==="Hint"?60:55,icons[name],scale),5.4,name==="Hint"?"Gold":"Pearl");
}

// The four boosters use large tactile keys. Draw overlapping parts separately
// to cast the top ribbon's shadow onto the bottom ribbon at the crossing.
const ribbon=line("M-40 26H-34C-5 26 -10 -26 23 -26H28",17)+
    shape("M21 -41Q21 -49 28 -45L48 -31Q55 -26 48 -21L28 -7Q21 -3 21 -11Z");
const dockArrow=shape("M-12 -37Q-12 -46 -3 -46H3Q12 -46 12 -37V-18H24Q34 -18 28 -10L6 13Q0 19 -6 13L-28 -10Q-34 -18 -24 -18H-12Z");
const dockTray=shape("M-48 5Q-48 -3 -40 -3H-37Q-30 -3 -30 5V14Q-30 24 -20 24H20Q30 24 30 14V5Q30 -3 37 -3H40Q48 -3 48 5V16Q48 41 23 41H-23Q-48 41 -48 16Z");
const horseshoe=shape("M-42 -17H-17V3C-17 26 17 26 17 3V-17H42V3C42 59 -42 59 -42 3Z");
const poles=capsule(-29.5,-29,26,20,5)+capsule(29.5,-29,26,20,5);
for(const [name,color] of [["Undo","Blue"],["Shuffle","Green"],["Reserve","Amber"],["Magnet","Red"]]){
    const t=tile(name,196,168);
    key(t,capsule(98,76,165,135,58),color,23,8);
    if(name==="Undo"){
        relief(t,group(98,78,icons.Undo,1.05),7,"Trim");
    }else if(name==="Shuffle"){
        relief(t,group(95,75,'<g transform="scale(1 -1)">'+ribbon+'</g>'),6,"Gold");
        relief(t,group(95,75,ribbon),6,"Trim");
    }else if(name==="Reserve"){
        relief(t,group(98,75,dockTray),6,"Trim");
        relief(t,group(98,75,dockArrow),7,"Pearl");
    }else{
        relief(t,group(96,76,horseshoe,1,32),8,"Trim");
        relief(t,group(96,76,poles,1,32),5,"Gold");
        t.flat(group(114,46,glint,.41),"fff9cb");
        t.flat(group(128,32,glint,.25),"fff9cb");
    }
}

// The counter is live text in Unity. Keep the center dark and free of details.
{
    const t=tile("BoosterCount",64,64),rim=oval(32,31,28);
    t.cast(rim,2.6,"0a164a");
    t.vinyl(rim,["fff8ec","d5c3b9"],3,{dy:1.6,gloss:.16});
    t.vinyl(rim,"Trim",3.3);
    t.vinyl(oval(32,31,24),["132c5b","23699e"],4,{inset:true,gloss:.08});
    t.flat(line("M17 19Q22 13 31 13",2.4),"a7ebff",.22,.6);
}

function cloud(t,x,y,w,h) {
    t.vinyl(oval(x,y,w,h),["fffbf9","e5d6d9"],h*.71,{top:y-h,bottom:y+h,gloss:.17});
}
{
    const t=tile("Crest",420,176);
    const body=shape("M2 101C2 64 38 37 86 47C112 -12 178 -3 210 19C249 -5 314 -6 335 47C379 35 418 63 418 103C418 140 388 158 352 150Q319 178 277 156Q214 180 146 156Q102 176 69 150C35 158 2 138 2 101Z");
    t.vinyl(body,["fffdf8","e6d1d1"],32,{dy:5,gloss:.06});
    t.vinyl(body,"Ivory",32,{gloss:.15});
    for(let i of [-1,1]) relief(t,group(210+165*i,98,star,.45,10*i),7,"Gold");
}
{
    const t=tile("CloudBar",900,290,1);
    cloud(t,450,177,308,169);
    for(const side of [-1,1]){
        cloud(t,450+side*209,155,132,124);
        cloud(t,450+side*337,185,112,122);
        cloud(t,450+side*393,267,126,108);
    }
    cloud(t,450,262,334,187);
    cloud(t,174,305,214,168);cloud(t,726,305,214,168);
}
{
    const t=tile("Propeller",128,128);
    const blade=shape("M6 -8C24 -20 26 -48 13 -55C-1 -64 -20 -54 -19 -38C-17 -26 -9 -17 -6 -8Z");
    t.vinyl(repeat(3,i=>group(64,64,blade,1,20+120*i)),"Gold",14);
    relief(t,oval(64,64,15),13,"Gold");
}
{
    const t=tile("Progress",264,52);
    t.flat(capsule(132,27,262,49,24,.55),"ffffff");
    t.vinyl(capsule(132,25,260,48,24,.55),["4553a5","384793"],7,{inset:true,gloss:.15});
    tile("Fill",252,42).vinyl(capsule(126,21,252,42,21,.55),["478aff","2768e4"],6);
    tile("Note",720,70,1).vinyl(capsule(360,34,714,64,32,.55),["4866cc","273c8e"],10,{opacity:.97});
}

// Separate socket and glow sprites keep hints independent of car motion.
function socket(active){
    const t=tile(active?"Focus":"Space",144,144);
    const body=capsule(72,72,134,134,31);
    t.flat(body,"ffffff",.72,2,0,2);
    t.vinyl(body,["8d98d3","a6b5ee"],15,{inset:true,gloss:.24});
    if(active)shine(t,false);
}
function shine(t,hint){
    const border=capsule(72,72,134,134,31);
    const rim=w=>`<g fill="none" stroke="white" stroke-width="${w}">${border}</g>`;
    const tint=hint?"ffae00":"00d9ff";
    t.flat(rim(17),tint,.42,5);
    t.flat(rim(10),hint?"ffea00":"54ffff",.93,4);
    t.flat(rim(5),hint?"fff639":"82ffff",1,1);
    t.flat(rim(3.2),hint?"fffde6":"f0ffff");
}
socket(false);socket(true);shine(tile("Halo",144,144),true);
{
    const t=tile("Bay",100,92),rim=capsule(50,45,94,85,22);
    t.flat(rim,"212544",.86,1.5,0,1);
    t.vinyl(rim,["8993c2","9fa9d7"],3.5);
    t.vinyl(capsule(50,45,85,76,18),["484f79","626987"],8,{inset:true,gloss:.04});
}
{
    // Match the berth footprint and distinguish reserve slots by their teal rim.
    const t=tile("ReserveBay",100,92),rim=capsule(50,45,94,85,22);
    t.flat(rim,"15254d",.86,1.5,0,1);
    t.vinyl(rim,["88fff2","18caba"],3.5);
    t.flat(capsule(50,45,87,78,19),"115971");
    t.vinyl(capsule(50,45,83,74,17),["5ef0dc","39d8cc"],2);
    t.vinyl(capsule(50,45,78,69,15),["205067","317b89"],8,{inset:true,gloss:.04});
}
relief(tile("Star",112,112),group(56,53,star,.93),15,"Gold");

// First-clear chest. The lid and box use the same 256-unit square. The
// interior is painted under the lid so it can lift off in any direction.
const goldFoil=["fff14e","ffa008"];
const coral=["ff6477","de1845"];
const enamel=["52caff","1450d0"];
const mirror=body=>body+'<g transform="translate(256 0) scale(-1 1)">'+body+'</g>';
{
    const t=tile("GiftBase",256,256);
    const box=capsule(128,167,184,126,31);
    t.cast(box,7);
    t.vinyl(box,["ba0a42","9c1533"],21,{dy:4});
    t.vinyl(box,coral,26,{top:122,bottom:221});
    const sash=capsule(128,175,44,113,10);
    t.cast(sash,4,"871b21");
    t.vinyl(sash,goldFoil,9,{top:136,bottom:232,gloss:.6});
    t.flat(line("M114 142V213",2),"fff7a4",.48,1);
    // Gold-lined open rim and warm interior.
    const rim=capsule(128,114,184,44,22);
    t.cast(rim,5,"8b1b35");
    t.vinyl(rim,["fff2a1","ffb426"],7,{top:96,bottom:135});
    t.vinyl(capsule(128,113,164,29,14),["982141","fc6139"],7,
        {top:100,bottom:126,inset:true,gloss:.15});
    t.flat(oval(128,117,50,5),"ffe18d",.88,5);
    // Winged seal, the same white and blue as the airship hardware.
    const wings=mirror(shape("M111 159Q72 159 61 153Q55 152 58 162Q60 170 72 173Q68 182 82 185Q84 195 109 194Z"));
    relief(t,wings,7,"Trim");
    const seal=oval(128,176,33);
    t.cast(seal,5);
    t.vinyl(seal,goldFoil,6,{top:143,bottom:209});
    t.vinyl(oval(128,176,27),enamel,7,{top:149,bottom:201,gloss:.6});
    relief(t,group(128,175,star,.42),4,"Pearl");
}
{
    const t=tile("GiftLid",256,256);
    const lid=capsule(128,105,208,62,21);
    t.cast(lid,7,"811530");
    t.vinyl(lid,["e3164e","a6103e"],17,{dy:4});
    t.vinyl(lid,["ff8285","f7224a"],18,{top:78,bottom:134});
    const strap=capsule(128,105,51,63,9);
    t.cast(strap,4,"b21e38");
    t.vinyl(strap,goldFoil,9,{top:79,bottom:136,gloss:.65});
    t.flat(line("M111 96V123",2.5),"fff9cb",.6,1);
    // Loops made of two folds. Inner pockets darken toward the knot.
    const loop=mirror(shape("M128 59C101 11 73 6 57 36C39 70 56 86 105 84L128 80Z"));
    t.cast(loop,5,"842215");
    t.vinyl(loop,goldFoil,13,{top:22,bottom:83,gloss:.6});
    const hollow=mirror(shape("M114 70C91 38 72 34 66 52C60 68 74 76 114 70Z"));
    t.vinyl(hollow,["f47e04","ffc02e"],7,{top:42,bottom:73,inset:true,gloss:.1});
    const knot=capsule(128,69,46,50,18);
    t.cast(knot,6,"af4812");
    t.vinyl(knot,goldFoil,14,{top:46,bottom:96,gloss:.7});
    t.flat(mirror(line("M65 37Q73 25 84 30",3)),"fffdd3",.65,1.4);
    t.flat(group(194,48,glint,.46),"fffdea");
}

// The trophy echoes the ferry's navy portholes and pearl stars.
{
    const t=tile("Trophy",256,256);
    const handles=mirror(line("M75 55H41C7 55 27 131 101 131",19));
    const cup=shape("M56 43H200L190 98Q183 141 149 154Q144 156 144 168Q144 181 165 189H91Q112 181 112 168Q112 156 107 154Q73 141 66 98Z");
    const foot=capsule(128,214,131,41,14);
    t.cast(handles+cup+foot,7);
    t.vinyl(handles,["ffd52d","ef7400"],10,{top:54,bottom:134,gloss:.64});
    t.flat(mirror(line("M57 54H41Q27 55 29 71",4)),"fff5a5",.56,1.6);
    t.vinyl(foot,["1b3f99","0b2464"],10,{dy:4});
    t.vinyl(foot,["548ef6","183491"],11,{top:195,bottom:233,gloss:.48});
    t.vinyl(capsule(128,214,74,20,6),goldFoil,5,{top:200,bottom:220});
    t.flat(oval(99,214,2)+oval(157,214,2),"c46906",.9);
    t.vinyl(cup,goldFoil,24,{top:55,bottom:143,gloss:.63});
    t.vinyl(capsule(128,163,44,15,7),goldFoil,7,{top:155,bottom:170});
    t.vinyl(capsule(128,189,98,21,10),goldFoil,8,{top:179,bottom:199});
    t.flat(mirror(line("M76 55Q79 114 96 126",8)),"fff2a6",.42,2);
    const lip=capsule(128,42,159,40,20);
    t.cast(lip,5,"b75100");
    t.vinyl(lip,goldFoil,10,{top:25,bottom:60,gloss:.65});
    t.vinyl(capsule(128,39,139,18,9),["d65f02","ffb808"],6,
        {top:29,bottom:47,inset:true,gloss:.3});
    t.flat(oval(128,44,46,3),"ffe053",.62,2.4);
    const medal=oval(128,102,35);
    t.cast(medal,3.8,"9d4900");
    t.vinyl(medal,["fff1a3","ffae06"],6,{top:68,bottom:137});
    t.vinyl(oval(128,102,29),enamel,7,{top:73,bottom:130,gloss:.7});
    relief(t,group(128,101,star,.46),5,"Pearl");
    t.flat(group(67,50,glint,.62)+group(183,104,glint,.44),"fffedf");
}

// Inset sky behind the prizes. The clouds leave the central column free
// for the chest, the live reward amounts and the trophy.
{
    const t=tile("PrizePanel",632,316,1);
    const outer=capsule(316,158,628,312,46);
    const piping=capsule(316,158,622,306,43);
    const sky=capsule(316,158,612,296,39);
    t.vinyl(outer,["8497df","ebf3ff"],4,{inset:true,gloss:.54});
    t.vinyl(piping,["cbdeff","9eccff"],3.5,{gloss:.46});
    t.vinyl(sky,["132772","4847b9"],15,{inset:true,gloss:.27});
    const pane=(layer,body)=>`<defs><clipPath id="panel">${sky}</clipPath></defs>`+
        `<g clip-path="url(#panel)">${layer?'<g transform="translate(632 0) scale(-1 1)">'+body+'</g>':body}</g>`;
    for(const right of [false,true]){
        const back=oval(15,304,59,57)+oval(85,312,44,38)+oval(136,327,44,37);
        const front=oval(25,316,58,36)+oval(87,322,32,27);
        t.flat(pane(right,back),"a6caff",.22);
        t.flat(pane(right,front),"e4eaff",.28);
    }
    for(const [x,y,s] of [[45,70,.39],[114,48,.23],[73,209,.21],
        [149,277,.24],[582,98,.26],[535,49,.38],[557,186,.24],[492,267,.25]]){
        t.flat(group(x,y,glint,s),"caf0ff",.72);
        t.flat(oval(x,y,4),"99e7ff",.4,5);
    }
    for(const [x,y] of [[68,48],[86,91],[46,173],[41,237],[113,258],[175,40],
        [501,68],[574,61],[600,148],[586,208],[524,254],[454,291]]){
        t.flat(oval(x,y,2.6),"bcdfff",.66);
    }
}

// Broad and narrow golden beams share a transparent radial fade. A single
// centered sprite can rotate while the gift and rewards remain upright.
{
    const t=tile("PrizeGlow",256,256);
    const fade='<defs><radialGradient id="fade" gradientUnits="userSpaceOnUse" cx="128" cy="128" r="126">'+
        '<stop offset="0" stop-color="white"/><stop offset=".36" stop-color="white"/>'+
        '<stop offset=".72" stop-color="white" stop-opacity=".54"/>'+
        '<stop offset="1" stop-color="white" stop-opacity="0"/></radialGradient></defs>';
    function rays(width,offset) {
        const fan=repeat(12,i=>{
            const angle=(i*30+offset)*Math.PI/180;
            const u=Math.sin(angle),v=Math.cos(angle);
            const tip=w=>`${128+130*u+w*v} ${128-130*v+w*u}`;
            return `M128 128L${tip(-width)}L${tip(width)}Z`;
        });
        return fade+'<g fill="url(#fade)">'+shape(fan)+'</g>';
    }
    t.flat(fade+'<g fill="url(#fade)">'+oval(128,128,126)+'</g>',"ffb72a",.48);
    t.flat(rays(15,0),"ffe574",.78,1.2);
    t.flat(rays(5,14),"ffefb0",.72,.75);
    t.flat(oval(128,128,45),"fffdce",.92,16);
}

require("./insignia.cjs")({tile,shape,line,oval,capsule,group,repeat,relief,key,star,glint});
require("./cabin.cjs")({tile,shape,line,oval,capsule,group,repeat,relief,key,star,glint});
for (const moduleName of ["wordmark","skyship"])
    require("./"+moduleName+".cjs")({tile,shape,line,oval,capsule,group,repeat,relief,key,star,glint});

// Small pointing glove, offset so the car's roof badge stays visible.
{
    const t=tile("GuideHand",116,124);
    const glove=shape("M45 78L9 36C-6 17 9 1 25 15L53 41Q62 28 75 39Q86 33 95 46Q114 50 109 72L103 91L72 110L51 106L23 98C7 89 15 72 29 75Z");
    t.cast(glove,4);
    t.flat('<g stroke="white" stroke-width="7" stroke-linejoin="round">'+glove+'</g>',"204779");
    t.vinyl(glove,["fffefa","d4e5ff"],11);
    t.flat(line("M53 41L64 53M75 39L83 49",3),"99aad8",.65,1);
    relief(t,group(87,99,capsule(0,0,55,19,9),1,-34),5,"Gold");
}

// Particle masks remain white so Spray can tint them at run time.
tile("Spark",64,64).flat(group(32,32,glint),"ffffff");
tile("Dot",64,64).flat(oval(32,32,26),"ffffff",1,3);
tile("Wave",96,96).flat('<circle cx="48" cy="48" r="43" stroke="white" stroke-width="4.5" fill="none"/>',"ffffff",1,.8);
tile("Ribbon",64,64).vinyl(shape("M25 1Q15 18 27 34T29 63H44Q54 47 42 31T41 1Z"),["ffffff","efefff"],6);
{
    const t=tile("Flash",128,128);
    t.flat(oval(64,64,30),"ffffff",.62,13);
    t.flat(oval(64,64,15),"ffffff",1,9);
    const shadow=tile("Foot",180,48);
    shadow.flat(oval(90,23,64,9),"213973",.55,7);
}

for(const color of ["Blue","Green","Red","Amber"]){
    key(tile("Button"+color,600,120,1),capsule(300,55,575,95,40),color,18,7);
}
for(const h of [700,950]){
    const t=tile("Card"+h,750,h,1);
    const body=capsule(375,h/2-5,733,h-23,88);
    t.vinyl(body,["cbdbff","7987c5"],30,{dy:10});
    t.vinyl(body,["f7fcff","e9edff"],29);
    t.vinyl(capsule(375,h/2-6,690,h-64,76),"Board",29,{gloss:.1});
    const y=h===700?245:161;
    t.flat(capsule(375,y+2,494,4,2),"ffffff");
    t.flat(capsule(375,y,493,3,1.5),"d1d9f2");
    for(let side of [-1,1]){
        relief(t,group(375+side*267,y,star,.28,side*13),5,"Gold");
        const x=375+side*270;
        t.flat(group(x,h-93,glint,.66),"cecff4");
        t.flat(group(x-side*36,h-72,glint,.39),"e5dbff");
        if(h===700){
            t.flat(group(x,124,glint,.81),"cad3ff");
            t.flat(group(x-side*31,97,glint,.45),"92d6ff");
        }
    }
}
(async()=>{
    for(const job of jobs) await job();
    console.log(`Rendered ${jobs.length} Cloud Port sprites in ${out}`);
})().catch(error=>{console.error(error);process.exitCode=1});
