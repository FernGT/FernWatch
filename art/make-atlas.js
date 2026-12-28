const fs = require("fs"), path = require("path");
const W = 1288, H = 3904, GAP = 8;
const pieces = [];
const add = (key, w, h, cls, html = "", style = "") => pieces.push({ key, w, h, cls, html, style });
const inner = (x, y, w, h, cls, html = "", style = "") => `<div class="abs ${cls}" style="left:${x}px;top:${y}px;width:${w}px;height:${h}px;${style}">${html}</div>`;
const draw = (rows) => rows.map((row, y) => [...row].map((c, x) => (c === "#" ? `M${x} ${y}h1v1H${x}z` : "")).join("")).join("");
const door = draw(["#######....", "##....#....", "###...#....", "###.....#..", "###.....##.", "#.#..######", "###.....##.", "###.....#..", "###...#....", "##....#....", "#######...."]);

const watchPages = {
  music: inner(20, 108, 140, 140, "slot") + inner(18, 258, 460, 34, "slot"),
  timer: inner(18, 104, 604, 100, "slot") + inner(18, 210, 296, 88, "slot") + inner(326, 210, 296, 88, "slot") + inner(223, 304, 194, 156, "slot"),
  lobby: inner(18, 106, 330, 58, "slot") + inner(20, 304, 156, 156, "slot"),
  stats: [0, 1, 2, 3, 4, 5].map((i) => inner(18 + (i % 2) * 308, 106 + Math.floor(i / 2) * 120, 296, 112, "slot")).join(""),
  watch: inner(138, 226, 364, 112, "slot") + inner(138, 346, 364, 112, "slot"),
  alerts: "",
};
const extraPages = { board: "", report: inner(18, 106, 604, 112, "slot"), keys: inner(18, 106, 604, 64, "slot") };
Object.entries(watchPages).forEach(([n, boxes], i, all) => {
  add(`watch:face:${n}`, 640, 480, "card", `<div class="leaves"></div>` + inner(18, 18, 320, 80, "slot") + boxes);
  add(`watch:logo:${i}`, 276, 92, "nav on slim mini", "<span>fern</span>" + `<em>${all.map((_, k) => `<u class="${k === i ? "here" : ""}"></u>`).join("")}</em>`);
});
Object.entries(extraPages).forEach(([n, boxes]) => add(`watch:face:${n}`, 640, 480, "card", `<div class="leaves"></div>` + inner(18, 18, 320, 80, "slot") + boxes));
add("watch:face:help", 640, 480, "card", `<div class="leaves"></div>` + inner(18, 94, 604, 112, "slot") + inner(18, 214, 604, 120, "slot"));
add("music:nocover", 152, 152, "none", "<span>fern</span>");
const media = { back: "M2 1h1v9H2zM8 1h1v9H8zM7 2h1v7H7zM6 3h1v5H6zM5 4h1v3H5zM4 5h1v1H4z", play: "M3 1h1v9H3zM4 2h1v7H4zM5 3h1v5H5zM6 4h1v3H6zM7 5h1v1H7z", pause: "M3 1h2v9H3zM6 1h2v9H6z", skip: "M8 1h1v9H8zM2 1h1v9H2zM3 2h1v7H3zM4 3h1v5H4zM5 4h1v3H5zM6 5h1v1H6z" };
const mediaIcon = (d, size) => `<svg viewBox="0 0 11 11" width="${size}" height="${size}" shape-rendering="crispEdges"><path d="${d}" fill="currentColor"/></svg>`;
for (const [n, d] of Object.entries(media)) {
  add(`watch:${n}`, 194, 156, "nav on", mediaIcon(d, 88));
  add(`watch:${n}:down`, 194, 156, "nav on down", mediaIcon(d, 88));
}
const watchIcons = {
  reset: draw(["...#####..#", "..##...##.#", ".##.....###", ".#....#####", "#..........", "#..........", "#.........#", ".#.......#.", ".##.....##.", "..##...##..", "...#####..."]),
  leave: door,
};
for (const [n, d] of Object.entries(watchIcons)) for (const [s, c] of [["", "on"], [":down", "on down"], [":dim", "off"]]) add(`watch:${n}${s}`, 194, 156, `nav ${c}${n === "leave" ? " door" : ""}`, mediaIcon(d, 88));
for (const [s, c] of [["", "on"], [":down", "on down"], [":dim", "off"]]) {
  add(`watch:wide${s}`, 604, 112, `nav ${c}`);
  add(`watch:half${s}`, 296, 112, `nav ${c}`);
  add(`watch:minus${s}`, 112, 112, `nav ${c}`, mediaIcon("M1 4h9v3H1z", 66));
  add(`watch:plus${s}`, 112, 112, `nav ${c}`, mediaIcon("M4 1h3v9H4zM1 4h9v3H1z", 66));
}
const podium = draw(["....###....", "....###....", "....###....", "....###....", "###.###....", "###.###....", "###.###....", "###.###.###", "###.###.###", "###.###.###", "###.###.###"]);
const backArrow = "M5 1h1v9H5zM4 2h1v7H4zM3 3h1v5H3zM2 4h1v3H2zM1 5h1v1H1zM6 4h4v3H6z", nextArrow = "M5 1h1v9H5zM6 2h1v7H6zM7 3h1v5H7zM8 4h1v3H8zM9 5h1v1H9zM1 4h4v3H1z";
for (const [s, c] of [["", "on"], [":down", "on down"], [":dim", "off"]]) add(`watch:players${s}`, 266, 58, `nav slim side ${c}`, mediaIcon(podium, 33));
for (const [s, c] of [["", "on"], [":down", "on down"]]) {
  add(`watch:row${s}`, 238, 54, `nav slim ${c}`);
  add(`watch:goback${s}`, 604, 62, `nav slim side ${c}`, mediaIcon(backArrow, 33));
  add(`watch:backhalf${s}`, 296, 62, `nav slim side ${c}`, mediaIcon(backArrow, 33));
  add(`watch:nexthalf${s}`, 296, 62, `nav slim side ${c}`, mediaIcon(nextArrow, 33));
}
add("watch:join", 194, 156, "nav on", "<b>JOIN</b>");
add("watch:join:down", 194, 156, "nav on down", "<b>JOIN</b>");
for (const [s, c] of [["", "on"], [":down", "on down"], [":dim", "off"]]) {
  add(`watch:erase${s}`, 120, 53, `nav slim erase ${c}`, mediaIcon("M4 2h7v1H4zM3 3h1v1H3zM2 4h1v1H2zM1 5h1v1H1zM2 6h1v1H2zM3 7h1v1H3zM4 8h7v1H4zM10 3h1v5H10zM5 4h1v1H5zM7 4h1v1H7zM6 5h1v1H6zM5 6h1v1H5zM7 6h1v1H7z", 40));
  add(`watch:go${s}`, 296, 62, `nav slim ${c}`, "<b>JOIN</b>");
}
for (const [s, c] of [["", "on"], [":down", "on down"]]) add(`watch:key${s}`, 58, 53, `nav slim ${c}`);
const speaker = ["...........", "....#......", "...##......", "#####......", "#####......", "#####......", "#####......", "#####......", "...##......", "....#......", "..........."];
const beside = (rows) => draw(speaker.map((row, i) => row.slice(0, 6) + (rows[i] || ".....")));
const quiet = beside([]), talking = beside(["", "..#..", "...#.", "#..#.", ".#..#", ".#..#", ".#..#", "#..#.", "...#.", "..#.."]), muted = beside(["", "", "", "#...#", ".#.#.", "..#..", ".#.#.", "#...#"]);
for (const [s, d, c] of [["", quiet, "on"], [":down", quiet, "on down"], [":dim", quiet, "off"], [":talking", talking, "on talks"], [":muted", muted, "on door"], [":muted:down", muted, "on down"], [":muted:dim", muted, "off"]]) add(`watch:voice${s}`, 54, 54, `nav slim ${c}`, mediaIcon(d, 33));
add("watch:talking", 40, 40, "talk", mediaIcon(talking, 33));
add("watch:row:me", 296, 54, "slot");
add("watch:arrow", 100, 100, "arrow", mediaIcon("M5 0h1v1H5zM4 1h3v1H4zM3 2h5v1H3zM2 3h7v1H2zM1 4h9v1H1zM4 5h3v6H4z", 88));

const twice = pieces.find((p, i) => pieces.findIndex((q) => q.key === p.key) !== i);
if (twice) throw new Error("two pieces are called " + twice.key);
pieces.sort((a, b) => b.h - a.h);
let x = 0, y = 0, row = 0;
for (const p of pieces) {
  if (x + p.w > W) { y += row + GAP; x = row = 0; }
  p.x = x; p.y = y;
  x += p.w + GAP; row = Math.max(row, p.h);
  if (p.y + p.h > H) throw new Error("the sheet is full: " + p.key);
}

fs.writeFileSync(path.join(__dirname, "../Sheet.cs"), `using System.Collections.Generic;
using UnityEngine;

namespace FernWatch
{
    internal static class Sheet
    {
        public const float Width = ${W}f, Height = ${H}f;

        public static readonly Dictionary<string, Rect> Pieces = new Dictionary<string, Rect>
        {
${pieces.map((p) => `            { "${p.key}", new Rect(${p.x}f, ${p.y}f, ${p.w}f, ${p.h}f) },`).join("\n")}
        };
    }
}
`);
fs.writeFileSync(path.join(__dirname, "atlas.html"), `<!DOCTYPE html><meta charset="utf-8"><style>
*{box-sizing:border-box}body{margin:0;background:#444;width:${W}px;height:${H}px;overflow:hidden;position:relative;color:#fff;--serif:Cambria,Cochin,Georgia,Times,serif}
body>div,.abs{position:absolute;overflow:hidden}
.leaves{position:absolute;inset:0;background:url(leaves.jpg) center/cover;filter:brightness(.36) saturate(1.1)}
.nav{display:grid;place-content:center;background:#444;border:6px outset #808080}.nav.off{color:#666;background:#333;border-color:#555}
.card::after{content:"";position:absolute;inset:0;border:6px groove #393939}.slot{background:#000;border:4px inset #808080}
.nav b{font:bold 50px Arial;color:#00e800}.nav.slim b{font-size:40px}.nav.off b{color:#666}.nav.erase.on{color:#ff8a00}.nav.talks{color:#00e800}.talk{display:grid;place-content:center;color:#00e800;background:#000}.nav.door.on{color:#ff3b30}.nav.slim{border-width:4px}.nav.side{justify-content:start;padding-left:14px}.arrow{display:grid;place-content:center;background:#000;color:#00e800}.nav.mini{background:#10180c}.nav.mini span{font-size:62px}.mini em{position:absolute;right:8px;top:10px;display:grid;gap:4px}.mini u{width:9px;height:8px;background:#555}.mini u.here{background:#00e800}.nav.down{background:#222;border-style:inset;color:#00e800}
.mini,.none{display:grid;place-content:center}.none{background:#10180c}.mini span,.none span{padding:0 .12em .12em;font:italic bold 78px/1.1 var(--serif);letter-spacing:-.02em;background:linear-gradient(#ff0,#ff8a00 45%,#d00000 55%,#ffd000);-webkit-background-clip:text;color:transparent;filter:drop-shadow(2px 2px 0 #5a1500) drop-shadow(2px 2px 0 #2c0a00)}.none span{font-size:56px}
</style>${pieces.map((p) => `<div class="${p.cls}" style="left:${p.x}px;top:${p.y}px;width:${p.w}px;height:${p.h}px;${p.style}">${p.html}</div>`).join("")}`);
