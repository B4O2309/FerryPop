// Keep this small enough for the first paint, before Unity fetches its data.
// The editor embeds each file into the generated HTML, including offline builds.
const sharp=require("sharp");
const path=require("node:path");
const fs=require("node:fs");
const base=path.resolve(__dirname,"../..");
const out=path.join(base,"ArtSource/Launch");
fs.mkdirSync(out,{recursive:true});
(async()=>{
    for(const [name,width] of Object.entries({Sky:512,Wordmark:696,Skyship:760,SignalBanner:430,CloudBar:810})){
        const src=path.join(base,"Assets/Resources/Art/Harbor",name+".png");
        await sharp(src).resize({width}).webp({quality:86}).toFile(path.join(out,name+".webp"));
    }
})().catch(e=>{console.error(e);process.exitCode=1});
