// The ferry and its controls share a warm ceramic shell and brass fittings.
// All highlights, contact shadows and inset edges are baked before import.
module.exports=({tile,shape,line,oval,capsule,group,repeat,relief,key,star,glint})=>{
    const shell=["fffdf2","ffe1bd"], enamel=["fffef7","fff0dc"];
    const bronze=["ffc871","bd6848"], brass=["fff272","ff9d07"];
    const ocean=["3088e8","17479d"], navy=["182e66","285293"];
    const blue=["40c8ff","2064ce"], coral=["ff6d61","de2d42"];
    const shadow="152258";
    const both=(w,body)=>body+'<g transform="translate('+w+' 0) scale(-1 1)">'+body+'</g>';
    function bolt(t,x,y,r){
        const body=oval(x,y,r);
        t.flat(body,"ba5d20",.4,2,0,2);
        t.vinyl(body,brass,r*.93,{top:y-r,bottom:y+r,gloss:.65});
    }
    function porcelain(t,body,r){
        t.cast(body,7,shadow);
        t.vinyl(body,["efab82","cb7355"],r,{dy:7,gloss:.14});
        t.vinyl(body,shell,r,{gloss:.30});
    }
    // Read the stage in a brass porthole. The ship's name and gauge are
    // rendered separately at runtime, including when playtesting a new level.
    {
        const t=tile("Manifest",624,148);
        const plate=capsule(312,70,600,116,57,.57);
        porcelain(t,plate,16);
        t.vinyl(oval(77,70,51),bronze,6,{inset:true});
        t.vinyl(oval(77,70,49),brass,6);
        t.vinyl(oval(77,70,43),ocean,6,{inset:true,gloss:.09});
        t.flat(line("M386 37V104",3),"ffffff",.92,.6,2,1);
        t.flat(line("M386 37V104",2.7),"ce9462",.55);
        bolt(t,586,69,6);
        const track=capsule(482,94,158,20,10,.55);
        t.flat(track,"fffdf3",1,1.2,0,2);
        t.vinyl(track,navy,4.5,{inset:true,gloss:.04});
    }
    {
        const t=tile("Altitude",154,15);
        t.vinyl(capsule(77,7.5,153,14,7,.55),["5affee","0ebfaf"],3.5,{gloss:.27});
    }
    // Molded lower console, with a recessed ticker between the two utility
    // controls. The front is quiet to leave room for four coloured keys.
    {
        const t=tile("Console",900,328,1);
        const body=capsule(450,184,922,344,77,.60);
        t.flat(body,shadow,.21,6,0,-5);
        t.vinyl(body,shell,22,{gloss:.14});
        const ledge=capsule(450,207,879,214,61);
        t.vinyl(ledge,enamel,15,{gloss:.12});
        const label=capsule(450,57,626,80,40,.58);
        t.flat(label,"fffef1",.95,1,0,3);
        t.vinyl(label,["ffce8d","fff2df"],6,{inset:true,gloss:.16});
        t.vinyl(capsule(450,57,616,70,35,.57),navy,10,{inset:true,gloss:.09});
        for(const x of [41,859]) bolt(t,x,287,7);
        for(const x of [238,450,662]){
            t.flat(line("M"+x+" 156v88",3),"ffffff",.93,.6,2,2);
            t.flat(line("M"+x+" 156v88",2.5),"d5a36c",.49,.4);
        }
    }
    // Slightly wider than the hit surface to keep the soft shadow in the image.
    {
        const t=tile("Cabin",768,864,1);
        const hull=capsule(384,419,722,804,87,.61);
        t.cast(hull,15);
        t.vinyl(hull,["dc6747","cf3a3c"],24,{dy:14});
        t.vinyl(hull,["ffdaa3","d28450"],23,{dy:7});
        t.vinyl(hull,shell,23,{gloss:.17});
        const well=capsule(384,417,682,760,70,.6);
        t.vinyl(well,["ffddae","fff5db"],9,{inset:true,gloss:.10});
        t.vinyl(capsule(384,415,673,750,66,.6),["fffff7","fff4dc"],11,{gloss:.13});
        // Red hull stripes appear at the edge, just like the deck sides.
        for(const y of [349,378]){
            const stripe=shape("M23 "+y+" h22 v17 h-22z");
            t.vinyl(both(768,stripe),coral,4,{top:y,bottom:y+17});
        }
        for(const x of [56,712]) for(const y of [147,695]) bolt(t,x,y,8);
    }
    // Banner tails sit behind the face with the last fold tucked back.
    for(const [name,paint,dark] of [
        ["PortBanner",blue,["2151af","12347d"]],
        ["SignalBanner",coral,["c52945","8a2242"]]
    ]){
        const t=tile(name,804,182,1);
        const fins=both(804,shape("M22 49Q18 38 31 38H143V150H22Q12 150 19 138L48 95Z"));
        const fold=both(804,shape("M76 110H151V151L80 127Q75 125 76 110Z"));
        const face=shape("M71 48Q71 28 96 26Q402 -6 708 26Q733 28 733 48V109Q733 129 711 127Q402 99 93 127Q71 129 71 109Z");
        t.cast(fins,7);
        t.vinyl(fins,paint,9,{gloss:.2});
        t.vinyl(fold,dark,5);
        t.cast(face,7);
        t.vinyl(face,dark,11,{dy:5});
        t.vinyl(face,paint,11,{top:10,bottom:118,gloss:.38});
        t.flat(line("M92 39Q402 6 712 39",3),"ffffff",.27,1);
        for(const x of [113,691]) bolt(t,x,78,8);
    }
    // A single, tactile primary action and a quieter secondary action.
    for(const [name,cap,side] of [
        ["Sail",["2fdac1","009997"],["008886","016079"]],
        ["Return",["f2f9ff","d3e8ff"],["92c9ee","6e99d8"]],
        ["Calling",["47adff","1966d5"],["3280db","254498"]]
    ]){
        const t=tile(name,632,128,1);
        const face=capsule(316,56,608,97,44,.59);
        t.cast(face,6);
        t.vinyl(face,side,12,{dy:7,gloss:.15});
        t.vinyl(face,cap,13,{gloss:.32,top:10,bottom:102});
        t.flat(line("M41 24Q51 18 70 18H558",3.4),"ffffff",.35,1.7);
    }
    {
        const t=tile("Stop",84,84);
        const circle=oval(42,40,37);
        t.flat(circle,"b67541",.26,2,0,2);
        t.vinyl(circle,["ffffff","c0e1ff"],5);
        t.vinyl(oval(42,40,30),["e0f4ff","a6d6ff"],5,{inset:true,gloss:.13});
    }
};
