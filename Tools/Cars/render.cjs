// Ferry Pop | Toy hatchbacks. Node 22+, npm install --no-save sharp@0.35.5
// Run node Tools/Cars/render.cjs from the repository root to rebuild the sprites.
// The paths describe the left and right sides in a shared 256 x 320 projection.
const sharp = require("sharp");
const { mkdir } = require("node:fs/promises");
const { resolve } = require("node:path");

const colors = {
  //    deep      shadow    flank     paint     light     glint    roof decal
  R: ["840e35","bf1336","f01f40","ff3e48","ff7564","ffbbb1","M0 21 C-8 14 -26 3 -26 -9 C-26 -23 -10 -28 0 -16 C10 -28 26 -23 26 -9 C26 3 8 14 0 21Z"],
  B: ["0e287c","133ea9","1163dd","178aff","3eb2ff","a5ecff","M0 -26 L25 0 0 26 -25 0Z"],
  Y: ["a3480f","db7400","f6a200","ffca10","ffe644","fffbc2","M0 -26 L8 -10 27 -8 13 5 17 23 0 14 -17 23 -13 5 -27 -8 -8 -10 Z"],
  G: ["06573c","07843c","10b63d","47d638","90ed53","d2ffa8","M-7 -23 H7 V-7 H23 V7 H7 V23 H-7 V7 H-23 V-7 H-7Z"],
  P: ["441276","6922ad","9030de","af50f8","ce82ff","efcaff","M0 -23 A23 23 0 1 0 0 23 A23 23 0 1 0 0 -23 M0 -12 A12 12 0 1 1 0 12 A12 12 0 1 1 0 -12"],
  O: ["972c13","cb3e03","f46206","ff8521","ffa94a","ffdba2","M0 -24 L26 19 H-26Z"],
  T: ["075064","01788a","00a4ad","0fd2c7","50ede1","a8ffef","M-20 -20 H20 V20 H-20Z"],
};

function stops(colors) {
  return colors.map((s) => {
    const [at, rgb, alpha=1] = s.split(":");
    return `<stop offset="${at}%" stop-color="#${rgb}" stop-opacity="${alpha}"/>`;
  }).join("");
}
function grad(id, ...c) {
  return `<linearGradient id="${id}" x2="0%" y2="100%">${stops(c)}</linearGradient>`;
}
function side(id, ...c) {
  return `<linearGradient id="${id}" x2="100%" y2="0%">${stops(c)}</linearGradient>`;
}
function spot(id, x, y, r, ...c) {
  return `<radialGradient id="${id}" cx="${x}%" cy="${y}%" r="${r}%">${stops(c)}</radialGradient>`;
}
function pair(markup) {
  return markup + `<g transform="translate(256 0) scale(-1 1)">${markup}</g>`;
}

function car([deep, dark, flank, base, light, glint, emblem]) {
  // The hollow ring has a second contour. Keep its backdrop solid for contrast.
  const decalBacking = emblem.split(" M")[0];
  const body = "M128 8 C59 8 35 13 29 53 Q21 109 25 246 Q26 281 51 289 Q78 298 128 298 Q178 298 205 289 Q230 281 231 246 Q235 109 227 53 C221 13 197 8 128 8Z";
  const cabin = "M128 57 C79 57 47 65 42 91 C34 128 34 184 44 222 Q50 247 72 250 Q128 257 184 250 Q206 247 212 222 C222 184 222 128 214 91 C209 65 177 57 128 57Z";
  const screen = "M53 84 C61 59 195 59 203 84 L190 120 Q128 105 66 120Z";
  const back = "M59 201 Q128 192 197 201 L204 230 Q205 243 188 246 Q128 254 68 246 Q51 243 52 230Z";
  const roof = "M128 99 C73 99 60 104 57 132 Q53 165 57 194 C60 211 68 214 84 216 Q128 221 172 216 C188 214 196 211 199 194 Q203 165 199 132 C196 104 183 99 128 99Z";
  return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 256 320" width="1024" height="1280"
          stroke-linecap="round" stroke-linejoin="round">
  <defs>
    <filter id="blur" x="-30%" y="-30%" width="160%" height="160%"><feGaussianBlur stdDeviation="5"/></filter>
    <filter id="soft"><feGaussianBlur stdDeviation="2.5"/></filter>
    ${grad("under","0:"+dark,"76:"+deep,"90:"+flank,"99:"+deep)}
    ${grad("body","0:"+glint,"3:"+light,"11:"+base,"40:"+flank,"79:"+flank,"88:"+base,"95:"+dark,"100:"+deep)}
    ${side("round","0:"+deep+":.78","1.8:"+dark+":.45","5:"+glint+":.61","11:"+base+":0","82:"+flank+":0","93:"+dark+":.32","97:"+dark+":.62","99:"+glint+":.40","100:"+deep+":.8")}
    ${spot("paint",34,22,84,"0:"+light,"42:"+base,"80:"+flank,"100:"+dark)}
    ${grad("rim","0:"+glint,"10:"+light,"35:"+base,"76:"+flank,"99:"+dark)}
    ${grad("gloss","0:ffffff:.62","48:ffffff:.1","100:ffffff:0")}
    ${grad("wheel","0:344059","35:192540","82:111c30","100:0c1426")}
    ${side("tread","0:13213b","18:374359","62:1c2543","100:0e1730")}
    ${grad("glass","0:24528a","28:457da8","100:132046")}
    ${grad("rear","0:171f46","58:264977","100:29689a")}
    ${side("window","0:4086b1","35:255186","85:152447","100:0d1434")}
    ${grad("lamp","0:ffecb7","24:ffad8c","47:ff3a39","84:d91642","100:941434")}
    ${grad("chrome","0:ffffff","40:d5f6ff","91:7cc6e7","100:68a1cb")}
    <clipPath id="windscreen"><path d="${screen}"/></clipPath>
    <clipPath id="tail"><path d="${back}"/></clipPath>
    <clipPath id="coachwork"><path d="${body}"/></clipPath>
  </defs>

  <!-- Soft contact shadows, exposed rubber and running boards -->
  <path d="${body}" transform="translate(2 8)" fill="#071531" opacity=".43" filter="url(#blur)"/>
  <path d="${body}" transform="translate(0 5)" fill="#101932" opacity=".48" filter="url(#soft)"/>
  ${pair(`
    <rect x="20" y="52" width="26" height="59" rx="10" fill="url(#tread)"/>
    <rect x="18" y="209" width="38" height="84" rx="12" fill="url(#tread)"/>
    <rect x="19" y="264" width="39" height="35" rx="12" fill="url(#wheel)"/>
    <path d="M23 276 Q22 287 29 291" stroke="#485069" stroke-width="3" fill="none"/>
    <rect x="22" y="96" width="14" height="134" rx="7" fill="#141d3b"/>`)}
  <path d="${body}" fill="url(#under)" stroke="#${deep}" stroke-width="2.5"/>
  <g clip-path="url(#coachwork)">
    <path d="${body}" transform="translate(0 -6)" fill="url(#body)"/>
    <path d="${body}" fill="url(#round)"/>
    <path d="M26 228 Q33 260 73 261 Q128 266 183 261 Q223 260 230 228 L230 253 Q212 272 128 272 Q44 272 26 253Z" fill="#${light}" opacity=".64"/>
    <path d="M32 52 Q35 12 128 14 Q221 12 224 52 Q128 10 32 52" fill="url(#gloss)"/>
    <path d="M60 26 Q128 14 196 26 Q208 39 212 79 Q128 47 44 79 Q48 39 60 26Z" fill="url(#paint)"/>
    <path d="M52 61 Q58 32 65 28 Q125 16 191 28 C142 21 74 37 52 61" fill="#${glint}" opacity=".53"/>
    ${pair(`
      <path d="M67 24 Q53 33 48 75" stroke="#${flank}" stroke-width="2" fill="none"/>
      <path d="M65 22 Q49 29 44 71 Q43 35 48 29 Q55 22 65 22Z" fill="#${glint}"/>
      <path d="M33 51 C42 12 52 26 57 30 Q44 38 40 53Z" fill="#${dark}"/>
      <path d="M35 49 Q37 27 49 25 L54 27 Q46 46 35 49Z" fill="url(#chrome)"/>
      <path d="M31 91 Q27 139 32 196 Q35 135 36 96Z" fill="#${glint}" opacity=".67"/>
      <path d="M29 164 H40 M29 229 L45 222" stroke="#${dark}" stroke-width="2"/>
      <path d="M30 152 L30 143 M31 214 L31 205" stroke="#${deep}" stroke-width="5.5"/>
      <path d="M29 150 L29 142 M30 212 L30 204" stroke="#${glint}" stroke-width="3.5"/>`)}
  </g>

  <!-- Tinted windshield and rear glass, cut by painted pillars -->
  <path d="${cabin}" fill="#101937" stroke="#${dark}" stroke-width="7"/>
  <path d="${cabin}" fill="#0d1c3c" stroke="#131c3d" stroke-width="2"/>
  <path d="${screen}" fill="url(#glass)"/>
  <g clip-path="url(#windscreen)">
    <path d="M36 92 Q112 53 220 89 L200 61 H49Z" fill="#8ad9ff" opacity=".46"/>
    <path d="M98 57 L122 57 78 113 H54Z M132 57 H141 L97 113 H88Z" fill="#c4f4ff" opacity=".21"/>
    <path d="M140 115 L210 64 224 116Z" fill="#101939" opacity=".33"/>
    <path d="M58 81 Q98 58 184 74" fill="none" stroke="#c5ebff" stroke-width="2.2" opacity=".6"/>
  </g>
  <path d="${back}" fill="url(#rear)"/>
  <g clip-path="url(#tail)">
    <path d="M44 240 L96 207 H143 L68 257 H48Z M81 257 L159 207 H171 L93 257Z" fill="#a0e7ff" opacity=".22"/>
    <path d="M48 235 C73 254 185 257 209 231" fill="none" stroke="#7cc8ff" stroke-width="3" opacity=".4"/>
  </g>
  ${pair(`
    <path d="M47 97 L67 133 64 206 47 212 Q35 165 47 97" fill="url(#window)"/>
    <path d="M46 123 L47 148 39 158Z M43 191 L56 176 55 191 44 204Z" fill="#94deff" opacity=".28"/>
    <path d="M40 164 L61 159" fill="none" stroke="#101a3d" stroke-width="8"/>
    <path d="M46 86 Q53 80 81 115 L61 134Z" fill="#${flank}"/>
    <path d="M45 83 Q51 75 73 113 L66 118Z" fill="#${light}"/>
    <path d="M42 211 L66 187 80 207 48 236Z" fill="#${flank}"/>
    <path d="M41 207 L62 190 68 202 44 224Z" fill="#${light}"/>
    <path d="M30 104 L44 117 42 129 18 116Z" fill="#141d41"/>
    <path d="M35 102 Q27 94 12 105 Q3 112 9 122 Q15 133 30 121 Q39 115 35 102Z" fill="#111a3c"/>
    <path d="M35 103 Q32 93 13 103 Q3 108 9 118 Q13 125 26 119 Q38 116 35 103Z" fill="url(#rim)" stroke="#${deep}" stroke-width="2"/>
    <path d="M12 111 Q16 103 27 103" fill="none" stroke="#fff" stroke-width="3.5" opacity=".77"/>`)}

  <!-- Rounded candy shell, sun glint, color-independent decal -->
  <path d="${roof}" fill="#0d1632" opacity=".65" transform="translate(2 7)" filter="url(#soft)"/>
  <path d="${roof}" fill="url(#rim)" stroke="#${deep}" stroke-width="2"/>
  <path d="${roof}" fill="url(#round)"/>
  <path d="M128 105 C78 105 67 111 65 132 Q62 158 65 183 Q67 204 85 207 Q128 213 171 207 Q189 204 191 183 Q194 158 191 132 C189 111 178 105 128 105Z" fill="url(#paint)"/>
  <path d="M64 167 Q59 121 76 114 C88 105 146 104 166 109 Q78 113 64 167Z" fill="url(#gloss)"/>
  <path d="M67 123 Q74 106 126 107" fill="none" stroke="#fff" stroke-width="4" opacity=".58"/>
  <path d="M66 128 L65 133" fill="none" stroke="#fff" stroke-width="4" opacity=".84"/>
  <path d="M82 210 Q135 216 178 208" fill="none" stroke="#${light}" stroke-width="2" opacity=".72"/>
  <path d="${decalBacking}" transform="translate(128 158.5)" fill="#${deep}" stroke="#${deep}" stroke-width="11" opacity=".73"/>
  <path d="${emblem}" fill-rule="evenodd" transform="translate(128 157)" fill="#fffdf0" stroke="#fffdf0" stroke-width="2.5"/>

  <!-- LED light clusters, integrated bumper and number plate -->
  <path d="M52 278 Q128 288 204 278 L194 293 Q128 309 62 293Z" fill="#111b34"/>
  <path d="M54 278 Q128 285 202 278 L189 287 Q128 297 67 287Z" fill="#334566"/>
  ${pair(`
    <path d="M34 244 Q48 253 83 257 Q93 260 89 271 Q86 281 54 275 Q32 272 31 259Z" fill="#${deep}"/>
    <path d="M36 248 Q49 256 83 259 Q90 261 86 268 Q84 276 55 272 Q33 269 34 258Z" fill="#331b3f"/>
    <path d="M38 251 Q49 257 78 261 Q82 263 77 269 Q41 271 38 258Z" fill="url(#lamp)"/>
    <path d="M43 256 L57 260" fill="none" stroke="#fff8cb" stroke-width="3.8"/>
    <path d="M70 264 L81 265" fill="none" stroke="#ffefe0" stroke-width="4.2"/>`)}
  <rect x="99" y="265" width="58" height="23" rx="7" fill="#${deep}"/>
  <rect x="103" y="268" width="50" height="17" rx="5" fill="url(#chrome)"/>
  <path d="M115 276 H141" stroke="#597192" stroke-width="5"/>
  </svg>`;
}

async function main() {
  const out = resolve(__dirname, "../../Assets/Resources/Art/Cars");
  await mkdir(out, {recursive:true});
  for (const [name, palette] of Object.entries(colors)) {
    await sharp(Buffer.from(car(palette))).resize(256, 320)
      .png({compressionLevel:9}).toFile(resolve(out, name + ".png"));
  }
}
main().catch(error => { console.error(error); process.exitCode = 1; });
