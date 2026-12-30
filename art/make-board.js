const fs = require("fs"), path = require("path");
const W = 1840, H = 3930, GAP = 8;
const pieces = [];
const add = (key, w, h, cls, html = "") => pieces.push({ key, w, h, cls, html });
const inner = (x, y, w, h, cls, html = "") => `<div class="abs ${cls}" style="left:${x}px;top:${y}px;width:${w}px;height:${h}px">${html}</div>`;
const draw = (rows) => rows.map((row, y) => [...row].map((c, x) => (c === "#" ? `M${x} ${y}h1v1H${x}z` : "")).join("")).join("");
const icon = (d) => `<svg viewBox="0 0 11 11" width="44" height="44" shape-rendering="crispEdges"><path d="${d}" fill="currentColor"/></svg>`;

add("news", 1120, 562, "card", `<div class="leaves"></div>` + inner(18, 6, 480, 96, "logo", "<span>fern</span>") + inner(516, 24, 586, 72, "title", "what's new")
  + inner(18, 104, 480, 368, "slot") + inner(516, 104, 586, 368, "slot") + inner(18, 494, 480, 48, "sign", "beware of the ferns."));
add("tv", 1120, 562, "card", `<div class="leaves"></div>` + inner(10, 10, 1100, 468, "black") + inner(442, 486, 194, 66, "slot") + inner(792, 486, 110, 66, "slot"));
add("pc", 1120, 708, "case", inner(16, 16, 1088, 676, "lip") + inner(19, 634, 1082, 55, "taskbar") + inner(944, 641, 150, 42, "sunk"));
add("wall", 1082, 615, "wall");
add("window", 1028, 590, "window", inner(14, 90, 230, 446, "sheet") + inner(10, 546, 130, 34, "sunk") + inner(146, 546, 260, 34, "sunk") + inner(412, 546, 606, 34, "sunk"));
add("bar", 1016, 42, "bar");
add("front", 920, 800, "box", `<div class="leaves"></div>` + inner(20, 20, 880, 495, "black") + inner(20, 630, 280, 150, "grill") + inner(620, 630, 280, 150, "grill")
  + inner(312, 630, 296, 68, "slot") + inner(312, 712, 140, 68, "slot") + inner(456, 702, 156, 84, "logo small", "<span>fern</span>"));

const speaker = ["....#......", "...##......", "#####......", "#####......", "#####......", "#####......", "#####......", "...##......", "....#......"];
const beside = (rows) => draw(["", ...speaker.map((row, i) => row.slice(0, 6) + (rows[i] || "....."))]);
const icons = {
  back: "M2 1h1v9H2zM8 1h1v9H8zM7 2h1v7H7zM6 3h1v5H6zM5 4h1v3H5zM4 5h1v1H4z", skip: "M8 1h1v9H8zM2 1h1v9H2zM3 2h1v7H3zM4 3h1v5H4zM5 4h1v3H5zM6 5h1v1H6z",
  play: "M3 1h1v9H3zM4 2h1v7H4zM5 3h1v5H5zM6 4h1v3H6zM7 5h1v1H7z", pause: "M3 1h2v9H3zM6 1h2v9H6z", stop: "M2 2h7v7H2z",
  sound: beside(["..#..", "...#.", "#..#.", ".#..#", ".#..#", ".#..#", "#..#.", "...#.", "..#.."]), muted: beside(["", "", "#...#", ".#.#.", "..#..", ".#.#.", "#...#"]),
  loop: draw(["", "......#....", ".#######...", ".#....#..#.", ".#.......#.", ".#.......#.", ".#.......#.", ".#..#....#.", "...#######.", "....#......"]),
  list: "M1 2h2v1H1zM4 2h6v1H4zM1 5h2v1H1zM4 5h6v1H4zM1 8h2v1H1zM4 8h6v1H4z",
  minus: "M1 4h9v3H1z", plus: "M4 1h3v9H4zM1 4h9v3H1z",
};
const looks = [["", "on"], [":down", "on down"], [":dim", "off"]];
for (const [n, d] of Object.entries(icons)) for (const [s, c] of looks) add(n + s, 66, 66, `nav ${c}${n === "muted" ? " red" : n === "loop" && s !== ":dim" ? " plain" : ""}`, icon(d));
add("looping", 66, 66, "nav on down lit", icon(icons.loop)); add("looping:down", 66, 66, "nav on down lit", icon(icons.loop));
for (const [s, c] of looks.slice(0, 2)) { add(`motd${s}`, 130, 66, `nav ${c}`, "<b>MOTD</b>"); add(`videos${s}`, 240, 66, `nav ${c}`, "<b>VIDEOS &gt;&gt;</b>"); add(`return${s}`, 340, 66, `nav ${c}`, "<b>BRING IT BACK</b>"); add(`row${s}`, 460, 84, `nav ${c}`); }
for (const [s, c] of looks) { add(`before${s}`, 130, 66, `nav ${c}`, "<b>&lt;&lt;</b>"); add(`after${s}`, 130, 66, `nav ${c}`, "<b>&gt;&gt;</b>"); }
add("row:on", 460, 84, "nav on down lit");
for (const [s, c] of looks.slice(0, 2)) add(`up${s}`, 130, 66, `nav ${c}`, "<b>UP</b>");
const folder = `<svg class="abs" style="left:16px;top:16px" viewBox="0 0 12 11" width="54" height="50" shape-rendering="crispEdges"><path d="M0 1h5v1h7v8H0z" fill="#a87b00"/><path d="M0 4h12v6H0z" fill="#ffd400"/></svg>`;
for (const [s, c] of [["", "on"], [":down", "on down"], [":on", "on down lit"]]) add(`folder${s}`, 460, 84, `nav ${c}`, folder);
for (const s of ["", ":down", ":dim", ":on"]) { add(`long${s}`, 220, 58, `key k${s.slice(1)}`); add(`cell${s}`, 58, 58, `key k${s.slice(1)}`); }
for (const s of ["", ":down", ":dim"]) { add(`choice${s}`, 142, 46, `key k${s.slice(1)}`); add(`letter${s}`, 70, 44, `key k${s.slice(1)}`); add(`item${s}`, 262, 42, `item k${s.slice(1)}`); }
for (const s of ["", ":down"]) { add(`flat${s}`, 90, 34, `item k${s.slice(1)}`); add(`small${s}`, 34, 30, `key k${s.slice(1)}`); }
add("popup", 270, 316, "key"); add("leaf", 28, 28, "wall");
const pixels = {
  computer: '<path d="M2 1h12v9H2z" fill="#d8d2c0"/><path d="M3 2h10v7H3z" fill="#008080"/><path d="M4 3h4v1H4zM4 5h6v1H4z" fill="#fff"/><path d="M6 10h4v2H6z" fill="#8b8674"/><path d="M1 12h14v3H1z" fill="#d8d2c0"/><path d="M3 13h7v1H3z" fill="#555"/><path d="M12 13h1v1h-1z" fill="#0a0"/>',
  colors: '<path d="M4 2h8v1h2v2h1v6h-2v1H9v2H4v-1H2v-2H1V5h1V3h2z" fill="#c98b4a"/><path d="M4 4h2v2H4z" fill="#e01b24"/><path d="M8 3h2v2H8z" fill="#ffd400"/><path d="M11 6h2v2h-2z" fill="#1084d0"/><path d="M3 8h2v2H3z" fill="#1a9a2c"/><path d="M6 10h2v2H6z" fill="#fff"/>',
  screen: '<path d="M1 2h14v11H1z" fill="#555"/><path d="M2 3h12v9H2z" fill="#7ec8f0"/><path d="M2 9h3V8h2V7h2v1h2v1h3v3H2z" fill="#1a9a2c"/><path d="M10 4h2v2h-2z" fill="#ffd400"/>',
  commands: '<path d="M1 2h14v12H1z" fill="#c0c0c0"/><path d="M1 2h14v2H1z" fill="#000080"/><path d="M2 5h12v8H2z" fill="#000"/><path d="M3 6h1v1h1v1h1v1H5v1H4v1H3v-1h1V9h1V8H4V7H3zM7 10h4v1H7z" fill="#fff"/>',
  details: '<path d="M3 1h8v1h1v1h1v12H3z" fill="#fff"/><path d="M3 1h1v14H3zM3 14h10v1H3zM12 3h1v12h-1zM3 1h8v1H3z" fill="#555"/><path d="M5 4h5v1H5zM5 6h6v1H5zM5 8h6v1H5zM5 10h4v1H5z" fill="#1084d0"/>',
  mods: '<path d="M1 3h6v2h8v9H1z" fill="#a87b00"/><path d="M1 6h14v8H1z" fill="#ffd400"/><path d="M6 8h4v4H6z" fill="#1a9a2c"/><path d="M7 7h2v1H7zM10 9h1v2h-1z" fill="#1a9a2c"/>',
};
for (const [n, d] of Object.entries(pixels)) for (const s of ["", ":down"]) add("tile " + n + s, 200, 150, `key k${s.slice(1)}`, `<svg class="abs" style="left:56px;top:14px" viewBox="0 0 16 16" width="80" height="80" shape-rendering="crispEdges">${d}</svg>`);
add("rear", 460, 400, "box", `<div class="leaves"></div>` + inner(60, 60, 340, 100, "logo", "<span>fern</span>") + inner(90, 190, 280, 110, "vents") + inner(20, 325, 420, 40, "sign", "beware of the ferns."));
add("side", 236, 400, "box", `<div class="leaves"></div>` + inner(38, 200, 160, 160, "grill"));
add("lid", 460, 236, "box", `<div class="leaves"></div>`);

const columns = [{ x: 0, w: 1120 }, { x: 1128, w: W - 1128 }].map((c) => ({ ...c, cx: 0, cy: 0, row: 0 }));
for (const p of pieces) {
  const c = columns[p.w >= 900 ? 0 : 1];
  if (c.cx + p.w > c.w) { c.cy += c.row + GAP; c.cx = c.row = 0; }
  p.x = c.x + c.cx; p.y = c.cy; c.cx += p.w + GAP; c.row = Math.max(c.row, p.h);
  if (p.x + p.w > W || p.y + p.h > H) throw new Error("no room for " + p.key);
}

fs.writeFileSync(path.join(__dirname, "../BoardArt.cs"), `using System.Collections.Generic;
using UnityEngine;

namespace FernWatch
{
    internal static class BoardArt
    {
        public const float Width = ${W}f, Height = ${H}f;

        public static readonly Dictionary<string, Rect> Pieces = new Dictionary<string, Rect>
        {
${pieces.map((p) => `            { "${p.key}", new Rect(${p.x}f, ${p.y}f, ${p.w}f, ${p.h}f) },`).join("\n")}
        };
    }
}
`);
fs.writeFileSync(path.join(__dirname, "board.html"), `<!DOCTYPE html><meta charset="utf-8"><style>
*{box-sizing:border-box}body{margin:0;background:#444;width:${W}px;height:${H}px;overflow:hidden;position:relative;color:#fff;--serif:Cambria,Cochin,Georgia,Times,serif}
body>div,.abs{position:absolute;overflow:hidden}
.leaves{position:absolute;inset:0;background:url(leaves.jpg) center/cover;filter:brightness(.36) saturate(1.1)}
.card::after{content:"";position:absolute;inset:0;border:6px groove #393939}
.slot{background:#000;border:4px inset #808080}.black{background:#000}
.logo{text-align:center}.logo span{display:inline-block;padding:0 .12em .12em;font:italic bold 78px/1.1 var(--serif);letter-spacing:-.02em;background:linear-gradient(#ff0,#ff8a00 45%,#d00000 55%,#ffd000);-webkit-background-clip:text;color:transparent;filter:drop-shadow(2px 2px 0 #5a1500) drop-shadow(2px 2px 0 #2c0a00)}
.title{text-align:center;font:italic bold 50px/68px var(--serif);text-shadow:3px 3px 4px #000}
.sign{text-align:center;font:26px/48px "Courier New",monospace;color:#ddd;text-shadow:2px 2px 3px #000}
.nav{display:grid;place-content:center;background:#444;border:6px outset #808080;color:#00e800}.nav.down{background:#222;border-style:inset}.nav.off{color:#666;background:#333;border-color:#555}
.nav.red.on{color:#ff3b30}.nav.plain{color:#ccc}.nav.lit{color:#ffd400}.nav b{font:bold 30px Arial}
.box::after{content:"";position:absolute;inset:0;border:10px outset #6a6a6a}.box{background:#222}
.grill{border:5px inset #808080;background:radial-gradient(circle,#000 0 4.2px,transparent 5px) 0 0/15px 15px,#3a3a3a}
.vents{background:repeating-linear-gradient(#000 0 10px,#444 10px 22px);border:4px inset #808080}
.logo.small span{font-size:62px}.logo.tiny span{font-size:52px}
.case{background:linear-gradient(#d6d0bc,#bcb6a2)}.lip{border:3px inset #a39d89;background:#000}
.taskbar{background:#c0c0c0;border-top:3px solid #fff}.sunk{border:2px inset #eee}.sheet{background:#fff;border:3px inset #ddd}
.wall{background:url(leaves.jpg) center/cover}.window{background:#c0c0c0;border:3px outset #fff}.bar{background:linear-gradient(90deg,#555,#fff)}
.key{background:#c0c0c0;border:3px outset #fff}.key.kdown{border-style:inset;background:#b0b0b0}.key.kon{border:5px solid #000;background:#fff}
.item{background:#c0c0c0}.item.kdown{background:#808080}
</style>${pieces.map((p) => `<div class="${p.cls}" style="left:${p.x}px;top:${p.y}px;width:${p.w}px;height:${p.h}px">${p.html}</div>`).join("")}`);
