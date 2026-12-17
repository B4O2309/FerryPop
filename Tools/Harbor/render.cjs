// Original vector scenery for Ferry Pop. Run in the project root (sharp 0.35.5).
const sharp = require("sharp");
const fs = require("node:fs");
const root = "Assets/Resources/Art/Harbor";
fs.mkdirSync(root, { recursive:true });
const many=(n,f)=>Array.from({length:n},(_,i)=>f(i)).join("");
const ink="#103c64", white="#fff";
const g=(x,y,body,a=0,s=1)=>`<g transform="translate(${x} ${y}) rotate(${a}) scale(${s})">${body}</g>`;
const r=(x,y,w,h,b,c,edge="none",t=0)=>`<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${b}" fill="${c}" stroke="${edge}" stroke-width="${t}"/>`;
const p=(d,c,edge="none",t=0)=>`<path d="${d}" fill="${c}" stroke="${edge}" stroke-width="${t}"/>`;
const l=(d,c,w)=>p(d,"none",c,w);
const o=(x,y,a,b,c,e="none",t=0)=>`<ellipse cx="${x}" cy="${y}" rx="${a}" ry="${b}" fill="${c}" stroke="${e}" stroke-width="${t}"/>`;
const opacity=(opacity,body)=>`<g opacity="${opacity}">${body}</g>`;
let defs="";
function grad(name,...colors) {
  defs+=`<linearGradient id="${name}" x1="0" y1="0" x2="0" y2="1">`+
    many(colors.length,i=>`<stop offset="${i/(colors.length-1)}" stop-color="#${colors[i]}"/>`)+"</linearGradient>";
  return "url(#"+name+")";
}
const jobs=[];
function save(name,w,h,art,scale=1) {
  const svg=`<svg xmlns="http://www.w3.org/2000/svg" width="${w*scale}" height="${h*scale}" viewBox="0 0 ${w} ${h}" stroke-linejoin="round" stroke-linecap="round"><defs>${defs}</defs>${art}</svg>`;
  jobs.push(sharp(Buffer.from(svg)).png().toFile(`${root}/${name}.png`));
}
let seed=2283;
const rnd=n=>{ seed=(seed*16807)%2147483647; return Math.floor(seed*n/2147483647); };
const ocean=grad("sea","1088d6","1ac4e4","42e4dd","1bd5db","10a9d6","097bbd");
const wood=grad("wood","ffe1a2","ffbf6a","efa252");
const metal=grad("metal","ffffff","d3f4ff","98cee9");
const coral=grad("coral","ff9461","ff5546","e5343f");
const gold=grad("gold","fff76d","ffcd17","ff8a09");
const blue=grad("blue","51e3ff","13aeef","1173ce");
const glass=grad("glass","133e68","1676a4","5bd6ec");
const asphalt=grad("asphalt","405378","63789b","556b8c");
const bolt=(x,y)=>o(x,y+3,5,5,"#384669")+o(x,y,5,5,"#ecfaff");
const post=(x,y)=>g(x,y,o(0,7,17,17,"#633c39")+o(0,0,17,17,"#ba6e37")+o(0,0,13,13,wood)+o(0,0,8,8,"none","#de9753",2));
const ring=g(0,0,o(0,6,30,30,"none","#175780",18)+o(0,0,30,30,"none",white,18)+many(4,i=>g(0,0,l("M-7 -29Q0 -31 7 -29","#ff5541",17),i*90))+o(0,-2,39,39,"none","#ffc9a0",2),30);
function palm(x,y,rotation,size){
  const frond=p("M0 0Q-8 -76 90 -103Q63 -72 65 -40L54 -49L53 -27L32 -19L24 -31L24 -13Z","#10835d")+
    p("M0 0Q-8 -82 90 -103Q60 -80 57 -50L48 -59L45 -37L32 -29L28 -41L22 -21Z",grad("palm","e4fa44","85e545","18b65c"))+
    l("M6 -10 Q21 -62 67 -86","#66c643",4);
  return g(x,y,opacity(.18,o(0,17,98,98,ink))+many(7,i=>g(0,0,frond,51*i,[1,.83,.72,1,.84,.81,.91][i]))+o(0,0,19,19,"#4aaf34")+o(-10,-10,11,11,"#d9ee49"),rotation,size);
}
let sea=r(0,0,900,1600,0,ocean);
sea+=many(250,i=>opacity(.06+rnd(17)/100,g(rnd(940)-20,rnd(1600),p("M-55 0 Q-20 -12 -5 -7 T26 -6 L55 3 Q14 0 0 6 T-55 0",i%3?white:"#065fa0"),rnd(16)-8,.3+rnd(110)/100)));
sea+=many(55,()=>opacity(.38,g(rnd(900),rnd(1600),l("M-26 -1Q-15 5 -6 0 Q3 -6 16 -2 M26 -2h8",white,4),0,.45+rnd(80)/100)));
const buoy=o(0,16,26,12,"#007bb2")+o(0,19,38,16,"none","#b1f8ff",3)+o(0,8,24,17,coral)+r(-12,-22,24,34,10,white)+r(-13,-15,26,12,2,"#ff4a48")+o(0,-23,11,7,gold);
sea+=g(138,184,buoy,-12,.88)+g(779,174,buoy,13,.92);
const sand=grad("sand","ffefb0","ffe18a","ffbf69");
function island(x,y,mirror){
  return g(x,y,`<g transform="scale(${mirror} 1)">`+o(0,0,167,206,"#5df6e3")+o(0,0,147,190,"#c9ffff")+o(0,0,141,182,sand)+
    many(12,i=>o(rnd(90),rnd(215)-100,5+rnd(5),3,"#e6ae4c"))+
    o(36,-35,78,86,"#efa954")+o(30,-46,78,86,"#a0db39")+palm(58,-58,15,1.2)+palm(0,41,43,1.1)+
    g(92,84,p("M0 -22 L6 -6 23 -4 9 5 14 22 0 12 -16 22 -10 5 -23 -4 -6 -6Z",coral),20)+"</g>");
}
sea+=island(-32,537,1)+island(932,1090,-1)+island(-62,1550,1)+island(973,1579,-1);
sea+=g(103,1276,ring,8,.8)+g(811,521,ring,-8,.8);
save("Water",900,1600,sea);

// Quay, planks, curb highlights and low-contrast asphalt grain.
let dock=r(29,38,842,845,54,"#147ca1")+r(29,15,842,850,53,"#934f32",ink,6)+r(30,5,840,842,50,wood,"#fff7bd",6);
dock+=many(19,i=>l(`M32 ${55+i*41}h836`,"#b9743e",4)+l(`M33 ${59+i*41}h834`,"#ffe29d",3));
dock+=r(55,0,790,820,33,"#334563")+r(59,0,782,814,30,asphalt,"#becde2",8);
dock+=many(1400,()=>opacity(.065,o(80+rnd(740),12+rnd(775),rnd(3)+1,1.7,rnd(2)?white:ink)));
dock+=r(69,5,762,18,7,"#d2ddeb")+many(32,i=>r(72+i*23.6,i%2?5:14,23.6,9,0,"#3a4a66"));
dock+=many(9,i=>g(115+84*i,45,p("M-20 7L0 -7L20 7L20 16L0 2L-20 16Z","#ffd765")));
dock+=many(12,i=>[0,1].map(j=>r(54+780*j,70+60*i,12,34,4,i%2?"#f9604e":white)).join(""));
dock+=many(4,i=>post(37,60+i*240)+post(863,60+i*240))+post(100,837)+post(800,837);
dock+=many(6,i=>r(187+91*i,826,62,9,4,"#db8843"));
dock+=g(42,672,ring,0,.82)+g(859,155,ring,18,.82);
dock+=palm(12,828,15,.94)+palm(896,841,52,.91);
save("Dock",900,890,dock);

// The ferry has seven molded bays. The tray and its cars bob as a single layer.
let ferry=opacity(.5,r(20,86,860,196,70,"#076698"));
ferry+=r(23,79,854,181,52,"#155498",ink,7)+r(20,69,860,173,50,coral,ink,6);
ferry+=r(18,56,864,168,46,metal,ink,7)+r(26,60,848,153,42,white);
ferry+=many(2,i=>g(266+368*i,42,r(-28,-31,56,77,12,coral,ink,6)+r(-28,-17,56,22,3,"#fff5db")+o(0,-27,26,10,"#7b3034","#ff714e",6)));
ferry+=r(302,15,296,77,30,metal,ink,5)+r(312,28,276,48,17,"#3d7aa0");
ferry+=many(6,i=>r(317+45*i,30,40,38,10,glass,white,4)+l(`M${325+45*i} 49l12 -12`,"#86efff",4));
ferry+=r(305,9,290,22,11,coral,ink,4)+r(315,11,265,6,3,"#ffb486");
ferry+=g(157,61,ring,0,.77)+g(743,61,ring,0,.77);
ferry+=r(62,76,776,146,23,"#21517b",white,5);
ferry+=many(7,i=>g(120+i*110,149,r(-51,-65,102,130,16,"#7697be")+r(-51,-65,102,125,16,"#122d54")+r(-50,-58,100,117,14,grad("bay","30486b","547199"))+
   l("M-30 -39 h-7 v9 M30 -39 h7 v9 M-30 39 h-7 v-9 M30 39 h7 v-9","#91acd3",4)));
ferry+=many(2,i=>many(3,j=>bolt(43+814*i,111+38*j)));
ferry+=many(11,i=>r(120+i*69,232,39,9,5,"#ffca64"));
save("Ferry",900,290,ferry);
const barrier=r(8,22,84,77,15,ink)+r(8,13,84,72,14,"#ac5731")+r(7,6,86,66,12,wood,"#7c4d2e",4)+
  r(18,16,64,45,4,"#cc7840")+l("M23 22l54 34M77 22L23 56","#8c422c",12)+l("M23 20l54 34M77 20L23 54","#ffe493",8)+
  r(4,67,92,19,5,"#ff5a34",ink,3)+many(4,i=>p(`M${8+i*21} 83l10 -13h10l-10 13Z`,white));
save("Crate",100,100,barrier,2);
save("Space",100,120,r(3,3,94,114,12,"#334c72","#839bb2",2)+r(4,8,92,108,10,"#445d81")+l("M13 25V13H28M72 13H87V25M13 95V107H28M72 107H87V95","#7d93af",3),2);
save("Focus",100,120,r(3,3,94,114,13,"#77dfd2","#d5fff2",5)+r(8,8,84,104,10,"#3c7e91"),2);
save("Halo",100,120,r(4,4,92,112,14,"none","#ffde27",7)+r(6,6,88,108,12,"none",white,3),2);
save("Spark",64,64,p("M32 0Q35 29 64 32Q35 35 32 64Q29 35 0 32Q29 29 32 0",white),2);
save("Dot",48,48,o(24,24,23,23,white),2);
save("Wave",96,96,o(48,48,44,44,"none",white,6),2);
save("Star",90,90,p("M45 5Q49 5 58 28L83 31Q89 34 83 40L65 56L70 79Q69 87 61 82L45 73L24 84Q17 84 20 75L24 56L5 38Q0 31 11 30L33 28Q41 5 45 5",gold,"#c16921",5)+l("M17 36L36 34L45 16","#fffed3",5),2);

const icons={
  Levels:many(4,i=>r(-30+i%2*34,-30+Math.floor(i/2)*34,26,26,7,white)),
  Sound:p("M-32 -11H-19L-5 -24Q2 -30 2 -20V20Q2 30 -5 24L-19 11H-32Z",white)+l("M12 -12Q24 0 12 12 M22 -22Q44 0 22 22",white,7),
  Mute:p("M-32 -11H-19L-5 -24Q2 -30 2 -20V20Q2 30 -5 24L-19 11H-32Z",white)+l("M12 -10L31 10M12 10L31 -10",white,7),
  Undo:p("M-39 -10L-9 -36V-20Q38 -22 34 26Q23 4 -9 6V22Z",white,"#2074af",3),
  Restart:l("M-25 -12A28 28 0 1 1 -24 17",white,11)+p("M-37 -30L-38 0L-5 -5Z",white),
  Hint:p("M-14 14C-14 4 -28 2 -26 -16A26 26 0 0 1 26 -16C28 2 14 4 14 14Z","#fff8ad","#b75a23",5)+l("M-10 24H10M-5 33H5",white,7)+l("M-16 -13Q-15 -27 -3 -27",white,6)+l("M-34 6l-7 5M34 6l7 5M34 -28l7 -5M-34 -28l-7 -5",white,5),
  Close:l("M-20 -20L20 20M20 -20L-20 20",white,11)
};
for(const key in icons){
 const fill=key==="Hint"?gold:key==="Close"?coral:blue;
 const edge=key==="Hint"?"#ac5510":key==="Close"?"#a42c47":"#17509a";
 save(key,132,140,o(66,79,61,59,"#0c5382")+o(66,71,61,61,edge,ink,5)+o(66,64,60,60,metal,ink,4)+o(66,64,52,52,fill,edge,3)+
    l("M29 43Q41 20 68 19","#ffffff",5)+g(66,66,icons[key]),2);
}
Promise.all(jobs).catch(err=>{console.error(err);process.exitCode=1;});
