// Convert the uncompressed Unity player into a single offline document.
// No local web server, CDN, npm packages or permanent service worker.
const fs = require("node:fs");
const path = require("node:path");
const root = path.join(__dirname, "../Build/Web");
const file = name => fs.readFileSync(path.join(root,name));
const loader = file("Build/Web.loader.js").toString().replaceAll("</script", "<\\/script");
let page = file("index.html").toString().replace('<script src="Build/Web.loader.js"></script>',
    () => "<script>" + loader + "</script>");
const inline = `function resource(data, type) {
  const bytes = Uint8Array.from(atob(data), c => c.charCodeAt(0));
  return URL.createObjectURL(new Blob([bytes], { type }));
}
`;
page = page.replace("const config = {",inline+"const config = {");
for (const [name,type] of [["data","application/octet-stream"],["framework.js","text/javascript"],["wasm","application/wasm"]]) {
    const location = "Build/Web."+name;
    if (!page.includes('"'+location+'"')) throw new Error("Missing reference to "+location);
    page = page.replace('"'+location+'"', () => `resource("${file(location).toString("base64")}", "${type}")`);
}
const output = process.argv[2] || path.join(root,"../FerryPop.html");
fs.writeFileSync(output,page);
console.log("Wrote",output,Buffer.byteLength(page),"bytes");
