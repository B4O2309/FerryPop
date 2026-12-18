// Cảng Mây's home screen shows the same ferry from just above the bow.
// Paint from the stern towards the keel. Material ranges follow each part
// rather than the whole canvas so even small fixtures have a rounded face.
module.exports=({tile,shape,line,oval,capsule,group,repeat,star,glint})=>{
    // The loading image and the moving Home model share every layer except
    // the two propellers, which have a separate, center-pivoted texture.
    const still=tile("Skyship",820,610,1), hullOnly=tile("SkyshipHull",820,610,1);
    const pair=method=>(...args)=>{
        still[method](...args);
        hullOnly[method](...args);
    };
    const t={cast:pair("cast"),flat:pair("flat"),vinyl:pair("vinyl")};
    const cherry=["ff6757","d71937"], darkRed=["d32238","891637"];
    const gold=["fff146","ff9c08"], bronze=["ffc524","c36014"];
    const glass=["0f427c","2cccff"], glassEdge=["122453","1d5394"];
    const cream=["fffef4","ffd9ad"], porcelain=["fffffd","fff1db"];
    const shadow=["e1a787","9a5c63"], dark=["394577","191932"];
    const v=(s,p,r,top,bottom,gloss=.26,inset=false)=>t.vinyl(s,p,r,{top,bottom,gloss,inset});
    const shine=(s,alpha=.72,blur=1)=>t.flat(s,"ffffff",alpha,blur);
    const rim=(s,depth=4,c="34142c")=>t.cast(s,depth,c);
    const mirror=s=>s+'<g transform="scale(-1 1)">'+s+'</g>';

    // Short stabilizers and a pair of capped funnels behind the bridge.
    const fins=shape("M157 293Q84 253 77 208Q74 187 98 195L237 238Z M631 314Q723 327 796 237Q815 209 778 220Q678 253 602 233Z");
    v(fins,cream,17,201,314);
    v(shape("M83 226Q73 207 78 198Q81 191 96 194L118 201L125 233Z M741 233L778 220Q811 211 800 231L781 256L733 261Z"),cherry,8,196,257);
    const pipes=a=>group(260,206,a,.87,-7)+group(619,232,a,1,9);
    v(pipes(capsule(0,0,69,123,30)),cream,22,159,278);
    v(pipes(capsule(0,-41,78,42,18)),cherry,12,152,210);
    v(pipes(oval(0,-56,29,7)),dark,4,149,192,.14,true);
    v(pipes(capsule(0,8,69,12,5)),bronze,6,165,258);

    // The bridge sits behind the loading deck. Its outboard window is
    // narrower, following the same vanishing point as the starboard hull.
    const cabin=shape("M261 275Q257 158 322 135Q430 96 552 143Q608 168 606 287L566 314L273 286Z");
    rim(cabin,9);
    v(cabin,cream,30,147,299,.21);
    const windows=shape("M284 230Q287 175 320 163L355 154Q333 182 331 235Q274 244 284 230Z M350 223Q354 155 386 155Q444 151 481 166Q517 175 511 241Q510 256 494 254L362 241Q349 240 350 223Z M526 174Q569 182 580 231Q587 254 576 258L540 258Q532 258 532 247Q532 202 519 183Q515 171 526 174Z");
    rim(windows,4,"80564b");
    v(windows,glass,18,162,248,.38,true);
    shine(shape("M391 179L425 179L385 235L358 233Z M442 180L452 181L414 237L403 236Z M543 193L557 199L539 222Z"),.21,.75);
    shine(line("M386 218L451 226 M301 216L320 217 M549 238L567 238",4),.22,3);
    const cap=shape("M279 146C300 114 356 90 431 94C524 97 578 135 592 165C603 190 568 188 548 184Q430 151 294 168Q262 171 279 146Z");
    rim(cap,11);
    v(group(0,6,cap),darkRed,14,129,184);
    v(cap,cherry,27,104,170,.37);
    shine(line("M305 141Q329 120 369 114",6),.74,2);

    // Folded signal flag.
    v(shape("M431 17C468 -6 502 54 553 30Q576 21 560 43L534 65Q506 88 469 63Q452 51 432 60Z"),gold,11,16,65,.28);
    v(shape("M486 28Q527 44 553 30Q576 21 560 43L534 65Q518 76 503 73Q481 66 486 28Z"),["ffe229","ee8c06"],8,33,72);
    v(capsule(427,61,13,95,6),bronze,6,17,107,.47);
    v(oval(427,18,12),gold,11,8,30,.63);
    rim(oval(427,108,27,10),5);
    v(capsule(427,102,50,24,12),gold,10,95,114);

    // The stern is offset to the right. The deck lip encloses a recessed
    // periwinkle alloy platform like the one in the playable board.
    const deck=shape("M94 305Q112 257 213 232Q392 201 606 245Q740 270 731 352L682 458Q412 528 138 428Z");
    rim(deck,6);
    v(deck,cream,22,230,358);
    v(shape("M121 305Q201 221 413 247Q683 256 711 344L636 438L166 401Z"),["334889","aeb5ff"],30,244,398,.22,true);

    // Blunt nose, dropped keel, rub rails and continuous painted hull bands.
    const keel=shape("M178 478Q177 549 268 572Q465 641 603 503Z");
    rim(keel,8);
    v(keel,["8d1f42","432343"],26,505,595);
    const hull=shape("M111 344C148 352 376 420 532 379Q619 358 731 330C711 489 596 559 423 570Q111 588 111 344Z");
    rim(hull,6);
    v(group(0,8,hull),darkRed,38,412,572);
    v(hull,["ff7064","b90c36"],51,407,557);
    const band=shape("M103 338Q216 373 395 376Q600 390 735 319Q720 407 647 467Q516 555 301 524Q137 507 103 338Z");
    v(band,cream,26,390,511,.18);
    const edge=shape("M136 450Q230 540 424 518Q616 503 705 400Q623 518 427 533Q210 546 136 450Z");
    v(edge,bronze,5,478,534,.27);
    const engineWell=shape("M113 306Q556 377 730 302Q758 356 693 381Q425 470 143 384Q92 374 113 306Z");
    rim(engineWell,4);
    v(engineWell,["223369","5564a0"],15,325,434,.14);
    const bumper=shape("M101 344C139 373 343 418 545 384Q658 367 712 334L661 389Q427 484 166 400Z");
    v(bumper,["455495","9fafff"],12,362,433,.14);

    // Three small electric cars, each with its Fleet symbol on the bonnet.
    const heart=shape("M0 -23C-16 -49 -55 -25 -35 1Q-18 24 0 31Q17 22 35 1C56 -25 18 -49 0 -23Z");
    const diamond=group(0,0,capsule(0,0,53,53,9),1,45);
    function car(x,y,s,rotation,paint,mark){
        const at=body=>group(x,y,body,s,rotation);
        const body=shape("M-84 21Q-92 -81 -42 -87Q-8 -94 28 -86Q71 -79 79 -7Q103 82 58 83H-63Q-93 79 -84 21Z");
        rim(at(body),10);
        v(at(mirror(capsule(68,65,32,50,12))),dark,10,y+49,y+79);
        v(at(body),paint,23,y-76,y+55,.36);
        const wind=shape("M-65 -25Q-62 -68 -38 -71Q-6 -77 26 -69Q47 -65 53 -26Q54 -17 39 -17Q-6 -23 -55 -16Q-68 -15 -65 -25Z");
        v(at(wind),glassEdge,9,y-70,y-12,.51,true);
        shine(at(shape("M-25 -68L-4 -68L-41 -23L-59 -20Z M3 -67L12 -67L-23 -24L-31 -24Z")),.29,.7);
        shine(at(line("M-47 -77Q-31 -84 -7 -84",3)),.6,1.3);
        const mirrors=at(mirror(capsule(82,-20,28,21,10)));
        rim(mirrors,3);v(mirrors,paint,9,y-33,y-10,.43);
        const face=at(capsule(-6,34,166,89,35));
        rim(face,6);
        v(face,paint,22,y-5,y+66,.34);
        const grille=at(group(-6,57,capsule(0,0,83,21,10)));
        v(grille,dark,5,y+51,y+64,.15,true);
        v(at(capsule(-6,62,48,12,5)),["f0f3fb","a8b5df"],4,y+50,y+67);
        const light=at(group(-6,0,mirror(oval(56,31,16,13))));
        rim(light,3);
        v(light,["fffef7","ffcd68"],10,y+19,y+42,.47);
        shine(at(group(-7,0,mirror(oval(53,28,8,5)))),.91,1.3);
        const badge=at(group(-6,19,mark,mark===star ? .45 : .54));
        rim(badge,4);v(badge,porcelain,4,y-8,y+40,.44);
    }
    car(209,296,.80,6,["4bbbff","0962dc"],diamond);
    car(524,322,.88,-1,["ffe942","ff9906"],star);
    car(354,318,1,4,["ff615c","e00b3b"],heart);

    // Round rail wraps over the wheel wells and joins both engine mounts.
    const rail=shape("M95 324Q107 307 132 322C227 396 519 430 689 337Q727 317 732 343Q736 360 707 382C542 482 232 451 114 371Q84 350 95 324Z");
    rim(rail,10);
    v(group(0,7,rail),shadow,14,350,423,.13);
    v(rail,porcelain,17,347,429,.27);
    const stripes=shape("M183 323L222 346L188 419L141 408Z M566 369L607 345L637 435L595 446Z");
    const clip='<defs><clipPath id="rail">'+rail+'</clipPath></defs><g clip-path="url(#rail)">';
    v(clip+stripes+'</g>',cherry,12,344,421,.27);
    // Portholes and flight crest.
    for(const [x,y,r] of [[188,431,16],[231,454,19],[510,471,21],[559,454,19],[601,435,16]]){
        const port=oval(x,y,r,r*.93);
        rim(port,4,"7f3319");v(port,gold,6,y-r,y+r);
        v(oval(x,y,r-5,r*.93-5),glassEdge,6,y-r,y+r,.55,true);
        shine(oval(x-4,y-5,r*.28,r*.14),.7,1);
    }
    const wing=shape("M-42 -15L-94 -25Q-107 -29 -91 -8Q-103 -10 -81 7Q-85 11 -47 22Z");
    const atBow=s=>group(369,470,s,1,2);
    rim(atBow(mirror(wing)),5);
    v(atBow(mirror(wing)),gold,7,452,497);
    rim(oval(369,470,53),7);
    v(oval(369,470,53),gold,10,417,523,.47);
    v(oval(369,470,42),["083c9e","0bb8f1"],10,428,512,.18,true);
    rim(atBow(group(0,0,star,.65)),4);
    v(atBow(group(0,0,star,.65)),porcelain,7,440,500,.49);

    function motor(x,y,s,a){
        const local=b=>group(x,y,b,s);
        const nozzle=local(shape("M-56 -27Q-45 -87 81 -104Q103 -110 105 -70Q116 -4 55 37Q-27 88 -56 -27Z"));
        rim(nozzle,7);
        v(nozzle,cream,30,y-88,y+27);
        v(local(shape("M7 -85Q35 -94 49 -98Q108 -50 59 33Q39 48 14 47Q51 -36 7 -85Z")),cherry,12,y-92,y+28);
        const ring=local(oval(4,-1,62,62));
        rim(ring,6);v(ring,cream,13,y-59,y+64);
        v(local(oval(2,0,53)),glassEdge,12,y-52,y+51,.2,true);
        v(local(oval(1,0,34)),bronze,11,y-34,y+34);
        fan(still,x-6*s,y,s,a);
    }
    function fan(layer,x,y,s,angle){
        const blade=shape("M-10 2Q-35 -52 -19 -77C-6 -102 17 -97 21 -73Q28 -36 7 8Z");
        const rotor=group(x,y,repeat(3,i=>group(0,0,blade,1,angle+i*120)),s);
        const hub=oval(x,y,26*s);
        layer.cast(rotor,6*s,"34142c");
        layer.vinyl(group(s,4*s,rotor),bronze,13*s,{top:y-80*s,bottom:y+72*s,gloss:.18});
        layer.vinyl(rotor,gold,17*s,{top:y-80*s,bottom:y+72*s,gloss:.46});
        layer.cast(hub,4*s,"34142c");
        layer.vinyl(hub,gold,22*s,{top:y-23*s,bottom:y+23*s,gloss:.58});
        layer.flat(oval(x-6*s,y-8*s,6*s,4*s),"ffffff",.73,1.9*s);
    }
    fan(tile("SkyshipFan",200,200,2),100,100,1,0);
    motor(82,312,.77,-11);
    motor(692,370,1.06,21);
    shine(group(322,453,glint,.54),.89,1);
    shine(group(515,118,glint,.56),.99,.6);
};
