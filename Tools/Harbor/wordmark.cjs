// Letter outlines are drawn about their own optical centers so that the two
// arcs, the counters and the bevels remain independent of installed fonts.
module.exports=({tile,shape,line,oval,group,glint})=>{
    const t=tile("Wordmark",730,408);
    const cut=d=>'<path fill-rule="evenodd" d="'+d+'"/>';
    const f=shape("M-55 54V-49Q-55 -70 -33 -70H37Q56 -70 56 -49Q56 -27 37 -27H-6V-13H25Q45 -13 45 6Q45 25 25 25H-6V53Q-6 73 -31 73Q-55 73 -55 54Z");
    const e=shape("M-54 50V-47Q-54 -70 -33 -70H33Q53 -70 53 -50Q53 -31 33 -31H-8V-17H22Q42 -17 42 0Q42 17 22 17H-8V31H36Q55 31 55 51Q55 71 36 71H-33Q-54 71 -54 50Z");
    const r=cut("M-60 52V-49Q-60 -71 -36 -71H5C42 -71 60 -52 60 -21Q60 5 37 19L59 42Q71 58 51 69Q30 80 18 63L-6 30H-12V52Q-12 73 -37 73Q-60 73 -60 52ZM-12 -34V-5H0Q16 -5 16 -20Q16 -34 0 -34Z");
    const y=shape("M-24 51V19L-63 -43Q-71 -60 -50 -69Q-28 -78 -19 -59L1 -22L21 -60Q32 -78 52 -68Q72 -57 62 -41L24 18V52Q24 73 0 73Q-24 73 -24 51Z");
    const p=cut("M-70 60V-57Q-70 -82 -45 -82H4Q71 -82 71 -23C71 17 47 39 8 39H-12V60Q-12 84 -41 84Q-70 84 -70 60ZM-13 -35V-3H1Q20 -3 20 -20Q20 -35 1 -35Z");
    const o=cut("M-78 1C-78 -55 -50 -84 0 -84C51 -84 78 -54 78 -1C78 51 52 85 0 85C-51 85 -78 51 -78 1ZM-21 0Q-21 37 0 37Q22 37 22 0Q22 -37 0 -37Q-21 -37 -21 0Z");
    const bang=shape("M-34 -59Q-37 -83 0 -83Q37 -83 34 -59L25 -6Q23 11 0 11Q-23 11 -25 -6Z")+oval(0,56,30,28);
    const ferry='<g transform="translate(0 2) scale(1 .96)">'+
        group(103,124,f,1.005,-11)+group(220,107,e,1,-6)+
        group(349,98,r,.99,-2)+group(482,101,r,.995,5)+group(616,112,y,1.03,12)+'</g>';
    const pop=group(168,281,p,.99,-9)+group(327,271,o,1.04,-2)+
        group(489,273,p,1.01,4)+group(605,284,bang,1,12);

    const mirror=body=>body+'<g transform="translate(730 0) scale(-1 1)">'+body+'</g>';
    const feather=[
        shape("M110 304Q99 322 66 322Q51 322 49 308Q47 303 55 302L99 291Z"),
        shape("M106 286Q82 311 45 301Q26 295 25 273Q24 267 35 270L100 264Z"),
        shape("M106 259Q83 289 38 275Q14 267 10 235Q10 228 20 232Q49 247 100 239Z")
    ];
    const wing=mirror(feather.join(""));
    t.cast(wing,4);
    t.vinyl(wing,["ffc329","ef850f"],6,{dy:4});
    for(const pair of feather){
        t.cast(mirror(pair),3,"a06646");
        t.vinyl(mirror(pair),["fffefa","ffe8ca"],12,{top:225,bottom:329,gloss:.23});
    }
    // Padded navy backing, then a small contact shadow for each raised word.
    const grow=(body,n)=>'<g stroke="white" stroke-linejoin="round" stroke-width="'+n*2+'">'+body+'</g>';
    const backing=ferry+pop+shape("M65 121Q364 1 626 109L609 288L514 275L292 284L162 292Z");
    t.cast(grow(group(0,6,backing),22),4);
    t.vinyl(grow(group(0,5,backing),24),["fffef5","fff1cd"],6,{gloss:.26});
    t.vinyl(grow(group(0,6,backing),18),["168acb","17346f"],6,{gloss:.27});
    t.vinyl(grow(backing,15),["1e58a7","162966"],5,{gloss:.15});
    function letterpress(body,face,edges,top,bottom,radius){
        const scale={top,bottom};
        t.flat(grow(body,5),"0a1643",.87,2.7,0,11);
        t.vinyl(body,edges,9,{...scale,dy:11,gloss:.18});
        t.vinyl(body,face,radius,{...scale,gloss:.58});
    }
    letterpress(ferry,["ffffff","fff1d9"],["43dafe","379aee"],47,206,15);
    letterpress(pop,["fff256","ffa508"],["ff972f","ef590b"],204,355,19);
    t.flat(line("M107 231Q109 224 121 223L145 219 M273 219Q288 203 316 203 M434 208Q436 203 454 203 M599 216Q601 212 612 214",5),"ffffe5",.65,2);
    t.flat(group(267,209,glint,.59)+group(530,210,glint,.38),"fffef1");
};
