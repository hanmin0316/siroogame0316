#!/usr/bin/env node
// pixelfx (https://github.com/patch-gg/pixelfx, MIT) 이펙트를 게임용 스프라이트 시트로 뽑아요.
//
//   git clone https://github.com/patch-gg/pixelfx ../pixelfx && (cd ../pixelfx && npm i)
//   node Art_Source/PixelFx/export_pixelfx.mjs ../pixelfx
//
// 고를 이펙트·길이·색은 effects.json 에서 바꿔요. 결과는 Assets/Resources/Fx/PixelFx/<name>.png + <name>.json.
// - 빈 여백을 잘라 내고(모든 프레임을 합친 크기), 긴 이펙트는 maxTime 에서 끊어요 (게임에서 끝을 흐리게 지워요).
// - json: fps, loop, frames, w, h(한 칸 크기), cols, px, py(효과 기준점 = 캐릭터 발밑, 칸 왼쪽 위에서 px).
import { readFileSync, writeFileSync, mkdirSync } from "node:fs";
import { join, dirname, resolve } from "node:path";
import { fileURLToPath, pathToFileURL } from "node:url";

const here = dirname(fileURLToPath(import.meta.url));
const repo = resolve(here, "..", "..");
const pfx = resolve(process.argv[2] ?? join(repo, "..", "pixelfx"));
const only = process.argv.slice(3);
const lib = await import(pathToFileURL(join(pfx, "tools", "lib", "fxlib.mjs")).href);
const { encodePNG } = await import(pathToFileURL(join(pfx, "tools", "lib", "png.mjs")).href);
const list = JSON.parse(readFileSync(join(here, "effects.json"), "utf8"));
const out = join(repo, "Assets", "Resources", "Fx", "PixelFx");
mkdirSync(out, { recursive: true });

const MAX_W = 2048;
let total = 0;
for (const e of list.effects) {
  if (only.length && !only.includes(e.name)) continue;
  const fx = await lib.loadEffect(e.id, join(pfx, "src", "fx"));
  const fps = e.fps ?? list.fps ?? 20;
  const r = lib.renderFrames(fx, { fps, bg: "none", seed: e.seed ?? 7, options: e.palette ? { palette: e.palette } : undefined });
  let frames = r.frames;
  if (e.maxTime) frames = frames.filter((f) => f.t <= e.maxTime + 1e-6);
  // 모든 프레임에서 보이는 픽셀의 범위
  let x0 = r.w, y0 = r.h, x1 = -1, y1 = -1;
  for (const f of frames)
    for (let y = 0; y < r.h; y++)
      for (let x = 0; x < r.w; x++)
        if (f.clear[(y * r.w + x) * 4 + 3] > 8) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  if (x1 < 0) { console.error(`${e.name}: empty`); continue; }
  x0 = Math.max(0, x0 - 1); y0 = Math.max(0, y0 - 1); x1 = Math.min(r.w - 1, x1 + 1); y1 = Math.min(r.h - 1, y1 + 1);
  const w = x1 - x0 + 1, h = y1 - y0 + 1, n = frames.length;
  let cols = Math.max(1, Math.min(n, Math.ceil(Math.sqrt((n * h) / w)), Math.floor(MAX_W / w)));
  const rows = Math.ceil(n / cols);
  const W = cols * w, H = rows * h, img = new Uint8ClampedArray(W * H * 4);
  frames.forEach((f, i) => {
    const ox = (i % cols) * w, oy = Math.floor(i / cols) * h;
    for (let y = 0; y < h; y++) {
      const s = ((y + y0) * r.w + x0) * 4;
      img.set(f.clear.subarray(s, s + w * 4), ((oy + y) * W + ox) * 4);
    }
  });
  const [OX, OY] = fx.meta.origin;
  const meta = { id: e.id, fps, loop: !!fx.meta.loop, frames: n, w, h, cols, px: OX - x0, py: OY - y0 };
  const png = encodePNG(W, H, img);
  writeFileSync(join(out, e.name + ".png"), png);
  writeFileSync(join(out, e.name + ".json"), JSON.stringify(meta));
  total += png.length;
  console.log(`${e.name.padEnd(24)} ${e.id.padEnd(28)} ${n} frames ${w}x${h}  sheet ${W}x${H}  ${(png.length / 1024).toFixed(0)} KB`);
}
console.log(`total ${(total / 1024 / 1024).toFixed(1)} MB`);
