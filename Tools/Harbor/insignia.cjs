// All three insignia share a mounting point and the wings from the ferry's
// gift seal. Paint the feathers as pairs so their highlights face one light.
module.exports=({tile,shape,line,oval,capsule,group,repeat,relief,star,glint})=>{
    const gold=["ffed55","ff9f08"], brass=["f8ad26","bd5212"];
    const porcelain=["fffef7","ffead4"], ocean=["134392","18acfa"];
    const disc=r=>oval(150,78,r);
    const ring=(r,weight)=>`<circle cx="150" cy="78" r="${r}" fill="none" stroke="white" stroke-width="${weight}"/>`;
    const pair=body=>body+'<g transform="translate(300 0) scale(-1 1)">'+body+'</g>';
    const radial=(body,n,a=0)=>repeat(n,i=>group(150,78,body,1,a+i*360/n));
    function wings(name){
        const t=tile(name+"Wings",300,158);
        const feathers=[
            "M111 125C87 132 61 125 50 106Q44 94 57 94L112 93Z",
            "M105 106C67 114 35 103 23 78Q16 64 33 66L111 69Z",
            "M108 84C57 93 15 74 7 41Q4 27 16 32C46 44 71 38 110 50Z"
        ].map(d=>pair(shape(d)));
        const mount=feathers.join("");
        t.cast(mount,4);
        t.vinyl(mount,brass,7,{dy:5});
        t.vinyl(mount,gold,7,{dy:3});
        for(const feather of feathers){
            t.cast(feather,3,"833929");
            t.vinyl(feather,porcelain,13,{gloss:.2,top:36,bottom:117});
        }
        return t;
    }
    {
        const t=wings("Pilot");
        const handles=radial(capsule(0,-56,17,29,8.5),8);
        const spokes=radial(capsule(0,-29,11,38,5),8);
        t.cast(disc(53)+handles,4);
        t.vinyl(handles,brass,6,{dy:2});
        t.vinyl(handles,gold,7);
        t.vinyl(disc(51),ocean,11,{inset:true});
        relief(t,spokes,5,gold);
        const rim=ring(46,17);
        t.cast(rim,3);
        t.vinyl(rim,brass,7,{dy:3});
        t.vinyl(rim,gold,8);
        relief(t,disc(24),7,gold);
        t.vinyl(disc(18),["49e9fd","026cdb"],9,{top:61,bottom:94,gloss:.66});
        t.flat(oval(144,71,4.5,3),"ffffff",.8,.7);
    }
    {
        const t=wings("Star");
        t.cast(disc(67),4);
        t.vinyl(disc(67),brass,7,{dy:4});
        t.vinyl(disc(67),gold,8);
        t.vinyl(disc(58),ocean,13,{inset:true,gloss:.28});
        const pin=group(150,77,star,1.02);
        t.cast(pin,6);
        t.vinyl(pin,brass,9,{dy:4});
        t.vinyl(pin,["fff441","ffac06"],14,{top:37,bottom:118,gloss:.58});
        t.flat(group(192,38,glint,.48)+group(110,108,glint,.29),"fffbe2");
    }
    {
        const t=wings("Rescue");
        const red=["ff554f","dc1937"];
        t.cast(disc(68),4);
        t.vinyl(disc(69),gold,4,{dy:1});
        t.vinyl(disc(45),ocean,21,{inset:true,top:50,bottom:108});
        const tube=ring(47,38);
        t.vinyl(tube,["e63639","ac1632"],16,{dy:4});
        t.vinyl(tube,red,18,{gloss:.47});
        // Straps bulge very slightly where they wrap around the tube.
        const strap=shape("M-11 -26Q-20 -36 -20 -62Q-17 -69 0 -69Q17 -69 20 -62Q20 -36 11 -26Q0 -24 -11 -26Z");
        const wraps=radial(strap,4,45);
        t.cast(wraps,2.3,"911d24");
        t.vinyl(wraps,porcelain,12);
        t.flat(line("M137 34Q145 31 156 32",4),"fff3e9",.68,1.1);
    }
};
