const fs = require("fs"), path = require("path");
const W = 1536, H = 1132, GAP = 8;
const pieces = [];
const add = (key, w, h, cls, html = "") => pieces.push({ key, w, h, cls, html });
const inner = (x, y, w, h, cls, html = "") => `<div class="abs ${cls}" style="left:${x}px;top:${y}px;width:${w}px;height:${h}px">${html}</div>`;
const draw = (rows) => rows.map((row, y) => [...row].map((c, x) => (c === "#" ? `M${x} ${y}h1v1H${x}z` : "")).join("")).join("");
const icon = (d) => `<svg viewBox="0 0 11 11" width="44" height="44" shape-rendering="crispEdges"><path d="${d}" fill="currentColor"/></svg>`;

add("news", 1120, 562, "card", `<div class="leaves"></div>` + inner(18, 6, 480, 96, "logo", "<span>fern</span>") + inner(516, 24, 586, 72, "title", "what's new")
  + inner(18, 104, 480, 368, "slot") + inner(516, 104, 586, 368, "slot") + inner(18, 494, 480, 48, "sign", "beware of the ferns."));
add("tv", 1120, 562, "card", `<div class="leaves"></div>` + inner(10, 10, 1100, 468, "black") + inner(300, 486, 340, 66, "slot") + inner(792, 486, 110, 66, "slot"));

const speaker = ["....#......", "...##......", "#####......", "#####......", "#####......", "#####......", "#####......", "...##......", "....#......"];
const beside = (rows) => draw(["", ...speaker.map((row, i) => row.slice(0, 6) + (rows[i] || "....."))]);
const icons = {
  back: "M2 1h1v9H2zM8 1h1v9H8zM7 2h1v7H7zM6 3h1v5H6zM5 4h1v3H5zM4 5h1v1H4z", skip: "M8 1h1v9H8zM2 1h1v9H2zM3 2h1v7H3zM4 3h1v5H4zM5 4h1v3H5zM6 5h1v1H6z",
  play: "M3 1h1v9H3zM4 2h1v7H4zM5 3h1v5H5zM6 4h1v3H6zM7 5h1v1H7z", pause: "M3 1h2v9H3zM6 1h2v9H6z", stop: "M2 2h7v7H2z",
  sound: beside(["..#..", "...#.", "#..#.", ".#..#", ".#..#", ".#..#", "#..#.", "...#.", "..#.."]), muted: beside(["", "", "#...#", ".#.#.", "..#..", ".#.#.", "#...#"]),
  minus: "M1 4h9v3H1z", plus: "M4 1h3v9H4zM1 4h9v3H1z",
};
const looks = [["", "on"], [":down", "on down"], [":dim", "off"]];
for (const [n, d] of Object.entries(icons)) for (const [s, c] of looks) add(n + s, 66, 66, `nav ${c}${n === "muted" ? " red" : ""}`, icon(d));
for (const [s, c] of looks.slice(0, 2)) { add(`motd${s}`, 130, 66, `nav ${c}`, "<b>MOTD</b>"); add(`videos${s}`, 240, 66, `nav ${c}`, "<b>VIDEOS &gt;&gt;</b>"); }

const columns = [{ x: 0, w: 1120 }, { x: 1128, w: W - 1128 }].map((c) => ({ ...c, cx: 0, cy: 0, row: 0 }));
for (const p of pieces) {
  const c = columns[p.w === 1120 ? 0 : 1];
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
.nav.red.on{color:#ff3b30}.nav b{font:bold 30px Arial}
</style>${pieces.map((p) => `<div class="${p.cls}" style="left:${p.x}px;top:${p.y}px;width:${p.w}px;height:${p.h}px">${p.html}</div>`).join("")}`);
