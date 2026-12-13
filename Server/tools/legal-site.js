// 약관·개인정보처리방침·환불정책·계정 삭제 안내를 홈페이지용 HTML 로 만들어요.
// 원본은 게임이 보여 주는 글과 같은 파일이에요 (Assets/Resources/Legal/*.txt). 글을 고치면 이걸 다시 돌려요:
//   node Server/tools/legal-site.js           → docs/legal/*.html 다시 만들기
//   node Server/tools/legal-site.js --check   → 지금 HTML 이 원본과 같은지 확인만 (테스트용)
// 만든 HTML 은 GitHub Pages, 노션, 아무 웹호스팅에 그대로 올리면 돼요. 그 주소를 Play Console 에 적어요.
"use strict";
const fs = require("fs");
const path = require("path");

const ROOT = path.join(__dirname, "..", "..");
const LEGAL = path.join(ROOT, "Assets", "Resources", "Legal");
const OUT = path.join(ROOT, "docs", "legal");

const PAGES = [
  { file: path.join(LEGAL, "terms.txt"), out: "terms.html" },
  { file: path.join(LEGAL, "privacy.txt"), out: "privacy.html" },
  { file: path.join(LEGAL, "refund.txt"), out: "refund.html" },
  { file: path.join(LEGAL, "licenses.txt"), out: "licenses.html" },
  { file: path.join(OUT, "account-deletion.txt"), out: "account-deletion.html" },
];

function esc(s) {
  return s.replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;");
}
function inline(s) {
  return esc(s).replace(/(https?:\/\/[^\s)]+)/g, '<a href="$1">$1</a>');
}

function render(src) {
  const lines = src.replace(/\r/g, "").split("\n");
  const html = [];
  let title = "";
  let list = 0; // 열린 목록 깊이
  let para = [];
  const closeLists = (to) => { while (list > to) { html.push("</ul>"); list--; } };
  const flush = () => { if (para.length) { html.push("<p>" + para.map(inline).join("<br>") + "</p>"); para = []; } };
  for (const raw of lines) {
    const line = raw.replace(/\s+$/, "");
    if (!line) { flush(); closeLists(0); continue; }
    let m;
    if ((m = /^# (.*)/.exec(line))) { flush(); closeLists(0); title = m[1]; html.push("<h1>" + inline(m[1]) + "</h1>"); }
    else if ((m = /^## (.*)/.exec(line))) { flush(); closeLists(0); html.push("<h2>" + inline(m[1]) + "</h2>"); }
    else if ((m = /^( *)- (.*)/.exec(line))) {
      flush();
      const depth = m[1].length >= 2 ? 2 : 1;
      while (list < depth) { html.push("<ul>"); list++; }
      closeLists(depth);
      html.push("<li>" + inline(m[2]) + "</li>");
    } else { closeLists(0); para.push(line); }
  }
  flush();
  closeLists(0);
  return `<!DOCTYPE html>
<html lang="ko">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>${esc(title)} · 뚝딱원정대</title>
<style>
body{font-family:system-ui,-apple-system,"Apple SD Gothic Neo","Noto Sans KR",sans-serif;max-width:760px;margin:0 auto;padding:24px 20px 64px;line-height:1.7;color:#222;background:#fff}
h1{font-size:1.6em;margin:.2em 0 .8em}h2{font-size:1.15em;margin:1.8em 0 .5em;padding-top:.6em;border-top:1px solid #e5e5e5}
ul{padding-left:1.3em}li{margin:.25em 0}a{color:#1a5fb4;word-break:break-all}
nav{font-size:.9em;margin-bottom:1.5em}nav a{margin-right:1em}
</style>
</head>
<body>
<nav><a href="terms.html">이용약관</a><a href="privacy.html">개인정보처리방침</a><a href="refund.html">환불정책</a><a href="account-deletion.html">계정 삭제</a></nav>
${html.join("\n")}
</body>
</html>
`;
}

const check = process.argv.includes("--check");
let stale = [];
for (const p of PAGES) {
  const out = path.join(OUT, p.out);
  const html = render(fs.readFileSync(p.file, "utf8"));
  if (check) { if (!fs.existsSync(out) || fs.readFileSync(out, "utf8") !== html) stale.push(p.out); }
  else { fs.writeFileSync(out, html); console.log("만듦: docs/legal/" + p.out); }
}
if (check && stale.length) { console.error("홈페이지 HTML 이 원본과 달라요: " + stale.join(", ") + "\n  node Server/tools/legal-site.js 를 돌려 주세요"); process.exit(1); }
if (check) console.log("홈페이지 HTML 이 원본과 같아요");
