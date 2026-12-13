// Cloud Code 스크립트(Assets/CloudCode/*.js) 로직 테스트. 실행: node Server/tests/run-tests.js
// 진짜 서버 대신 가짜 Cloud Save / Leaderboards 를 써요.
"use strict";
const path = require("path");
const Module = require("module");
const assert = require("assert");

const SCRIPTS = path.join(__dirname, "..", "..", "Assets", "CloudCode");

// ---------- 가짜 UGS ----------
function makeFakes() {
  let lockCounter = 0;
  const players = {}; // playerId -> key -> {value, writeLock}
  const custom = {};  // customId -> key -> {value, writeLock}
  const board = {};   // playerId -> score
  const archived = []; // [{id, end, scores: {playerId: score}}]

  function setIn(store, key, item) {
    const cur = store[key];
    if (item.writeLock !== undefined && item.writeLock !== null) {
      if (!cur || cur.writeLock !== item.writeLock) throw new Error("409 conflict");
    }
    store[key] = { value: JSON.parse(JSON.stringify(item.value)), writeLock: "w" + ++lockCounter };
  }
  function getFrom(store, keys) {
    const results = [];
    for (const k of keys || Object.keys(store)) if (store[k]) results.push({ key: k, value: JSON.parse(JSON.stringify(store[k].value)), writeLock: store[k].writeLock });
    return { data: { results } };
  }
  class DataApi {
    constructor(ctx) { this.ctx = ctx; }
    async getProtectedItems(projectId, playerId, keys) { return getFrom(players[playerId] || {}, keys); }
    async setProtectedItem(projectId, playerId, item) { setIn((players[playerId] = players[playerId] || {}), item.key, item); return { data: {} }; }
    async setProtectedItemBatch(projectId, playerId, body) { for (const it of body.data) await this.setProtectedItem(projectId, playerId, it); }
    async getPrivateCustomItems(projectId, id, keys) { return getFrom(custom[id] || {}, keys); }
    async setPrivateCustomItem(projectId, id, item) { setIn((custom[id] = custom[id] || {}), item.key, item); return { data: {} }; }
  }
  function ranked(scores) {
    return Object.entries(scores).sort((a, b) => b[1] - a[1]).map(([playerId, score], rank) => ({ playerId, score, rank }));
  }
  class LeaderboardsApi {
    async addLeaderboardPlayerScore(projectId, id, playerId, body) { board[playerId] = Math.max(board[playerId] || 0, body.score); }
    async getLeaderboardScores(projectId, id, offset, limit) { const r = ranked(board); return { data: { results: r.slice(offset, offset + limit), total: r.length } }; }
    async getLeaderboardPlayerScore(projectId, id, playerId) { const e = ranked(board).find((r) => r.playerId === playerId); if (!e) throw new Error("404"); return { data: e }; }
    async getLeaderboardVersions() { return { data: { results: archived.map((a) => ({ id: a.id, end: a.end })) } }; }
    async getLeaderboardVersionScores(projectId, id, v, offset, limit) { const r = ranked(archived.find((a) => a.id === v).scores); return { data: { results: r.slice(offset, offset + limit), total: r.length } }; }
    async getLeaderboardVersionPlayerScore(projectId, id, v, playerId) { const e = ranked(archived.find((a) => a.id === v).scores).find((r) => r.playerId === playerId); if (!e) throw new Error("404"); return { data: e }; }
  }
  function resetBoard(id, end) { archived.push({ id, end, scores: { ...board } }); for (const k of Object.keys(board)) delete board[k]; }
  return { players, custom, board, resetBoard, modules: { "@unity-services/cloud-save-1.4": { DataApi }, "@unity-services/leaderboards-1.1": { LeaderboardsApi } } };
}

let fakes;
const origResolve = Module._resolveFilename;
Module._resolveFilename = function (request, ...rest) {
  if (request.startsWith("@unity-services/")) return request;
  return origResolve.call(this, request, ...rest);
};
const origLoad = Module._load;
Module._load = function (request, ...rest) {
  if (request.startsWith("@unity-services/")) return fakes.modules[request];
  return origLoad.call(this, request, ...rest);
};

function load(name) {
  const file = path.join(SCRIPTS, name + ".js");
  delete require.cache[file];
  return require(file);
}
const logger = { info() {}, warning() {}, error() {}, debug() {} };
function call(name, playerId, params) {
  return load(name)({ params: params || {}, context: { projectId: "p", playerId, accessToken: "t", serviceToken: "s" }, logger });
}

// ---------- 테스트 ----------
const tests = [];
function test(name, fn) { tests.push({ name, fn }); }

test("server-time 은 지금 시각(ms)", async () => {
  const r = await call("server-time", "a");
  assert.ok(Math.abs(r.utcMs - Date.now()) < 5000);
});

test("공지 목록", async () => {
  const r = await call("notices-get", "a");
  assert.ok(r.notices.length >= 1);
  assert.strictEqual(typeof r.notices[0].important, "boolean");
});

test("쿠폰: 번호 정리, 한 번만, 없는 번호", async () => {
  assert.strictEqual((await call("coupon-redeem", "a", { code: "" })).status, "empty");
  assert.strictEqual((await call("coupon-redeem", "a", { code: "nope" })).status, "not_found");
  const ok = await call("coupon-redeem", "a", { code: "welcome-2026 " });
  assert.deepStrictEqual(ok, { status: "ok", gold: 10000, diamonds: 100 });
  assert.strictEqual((await call("coupon-redeem", "a", { code: "WELCOME2026" })).status, "already_used");
  assert.strictEqual((await call("coupon-redeem", "b", { code: "WELCOME2026" })).status, "ok"); // 다른 계정은 받아요
});

test("닉네임: 형식, 중복(대소문자 무시), 예전 이름 놓아주기", async () => {
  assert.strictEqual((await call("nickname-check", "a", { name: "가" })).error, "too_short");
  assert.strictEqual((await call("nickname-check", "a", { name: "가나다라마바사아자" })).error, "too_long");
  assert.strictEqual((await call("nickname-check", "a", { name: "abc!" })).error, "bad_character");
  assert.ok((await call("nickname-check", "a", { name: "abcdefghijkl" })).ok);
  assert.ok((await call("nickname-register", "a", { name: "Siroo" })).ok);
  assert.strictEqual((await call("nickname-check", "b", { name: "siroo" })).error, "taken");
  assert.strictEqual((await call("nickname-register", "b", { name: "SIROO" })).error, "taken");
  assert.ok((await call("nickname-check", "a", { name: "siroo" })).ok, "내 이름은 다시 써도 돼요");
  assert.ok((await call("nickname-register", "a", { name: "포캉이" })).ok);
  assert.ok((await call("nickname-register", "b", { name: "siroo" })).ok, "a 가 이름을 바꿔서 siroo 가 풀려요");
  assert.strictEqual(fakes.players.a.nickname.value, "포캉이");
});

test("소환: 1회·10회, 천장, 기록, 폰 기록 가져오기", async () => {
  const r1 = await call("gacha-summon", "g", { bannerId: "equipment", count: 1, localPulls: 5, localPity: 7 });
  assert.ok(r1.ok);
  assert.strictEqual(r1.grades.length, 1);
  assert.strictEqual(r1.pulls, 6, "폰 기록 5회 + 1");
  // 두 번째부터는 폰이 보낸 값을 무시해요
  const r2 = await call("gacha-summon", "g", { bannerId: "equipment", count: 10, localPulls: 99999, localPity: 299 });
  assert.strictEqual(r2.pulls, 16);
  assert.strictEqual(r2.grades.length, 10);
  assert.ok(r2.grades.some((g) => g >= 2), "10회는 상급 이상 1개 확정");
  r2.itemIds.forEach((id, i) => assert.ok(id.startsWith("") && id.includes("_eq_" + r2.grades[i]), id));
  assert.strictEqual(fakes.players.g.gacha_log.value.length, 2);
  assert.strictEqual((await call("gacha-summon", "g", { bannerId: "nope", count: 1 })).error, "unknown_banner");
});

test("소환: 신화 천장 300회 (운이 아무리 나빠도)", async () => {
  const orig = Math.random;
  Math.random = () => 0.999999; // 항상 하급
  try {
    let myth = 0, last;
    for (let i = 0; i < 30; i++) {
      last = await call("gacha-summon", "p", { bannerId: "skill", count: 10 });
      myth += last.grades.filter((g) => g === 4).length;
    }
    assert.strictEqual(myth, 1, "300회째에 신화 1개");
    assert.strictEqual(last.grades[9], 4);
    assert.strictEqual(last.pity, 0);
  } finally { Math.random = orig; }
});

test("소환: 확률 분포 (Lv.10, 4천 회)", async () => {
  // 서버 확률 코드가 게임 확률표와 같은지 (상급 이상 확정·천장 없이 1회씩)
  const src = require("fs").readFileSync(path.join(SCRIPTS, "gacha-summon.js"), "utf8");
  const m = src.match(/const GACHA_TABLES = (\{.*\});/);
  const table = JSON.parse(m[1]).equipment;
  const counts = [0, 0, 0, 0, 0];
  const mod = load("gacha-summon");
  // 레벨 10 에서 1회 소환만 반복: 서버 상태를 매번 높은 레벨·낮은 천장으로 둬요
  for (let i = 0; i < 4000; i++) {
    fakes.players.d = { gacha: { value: { equipment: { pulls: 1000, pity: 0 } }, writeLock: "x" } };
    const r = await mod({ params: { bannerId: "equipment", count: 1 }, context: { projectId: "p", playerId: "d" }, logger });
    counts[r.grades[0]]++;
  }
  const expected = table.levels[9].rates;
  for (let g = 0; g < 3; g++) {
    const pct = (counts[g] / 4000) * 100;
    assert.ok(Math.abs(pct - expected[g]) < 3, "등급 " + g + ": " + pct.toFixed(2) + "% (기대 " + expected[g] + "%)");
  }
});

test("레이드 랭킹: 점수, 닉네임, 내 순위, 지난 시즌", async () => {
  await call("nickname-register", "r1", { name: "일등" });
  await call("raid-submit", "r1", { score: 500 });
  await call("raid-submit", "r2", { score: 300 });
  await call("raid-submit", "r2", { score: 100 }); // 최고 기록 유지
  assert.strictEqual((await call("raid-submit", "r2", { score: -5 })).ok, false);
  const b = await call("raid-board", "r2", {});
  assert.strictEqual(b.total, 2);
  assert.deepStrictEqual(b.entries[0], { rank: 1, name: "일등", score: 500, isMe: false });
  assert.deepStrictEqual(b.entries[1], { rank: 2, name: "모험가", score: 300, isMe: true });
  fakes.resetBoard("v1", "2026-12-14T15:00:00Z");
  const now = await call("raid-board", "r2", {});
  assert.strictEqual(now.entries.length, 0);
  const prev = await call("raid-board", "r2", { previous: true });
  assert.strictEqual(prev.entries[1].isMe, true);
  assert.strictEqual(prev.entries[1].rank, 2);
});

test("저장 백업: 크기·JSON 확인", async () => {
  assert.strictEqual((await call("save-put", "s", { json: "" })).ok, false);
  assert.strictEqual((await call("save-put", "s", { json: "{bad" })).ok, false);
  assert.ok((await call("save-put", "s", { json: JSON.stringify({ gold: 1 }), savedAtTicks: 1 })).ok);
  assert.strictEqual(JSON.parse(fakes.players.s.save.value).gold, 1);
});

(async () => {
  let failed = 0;
  for (const t of tests) {
    fakes = makeFakes();
    try { await t.fn(); console.log("  ok   " + t.name); }
    catch (e) { failed++; console.log("  FAIL " + t.name + "\n       " + e.message); }
  }
  console.log(failed ? failed + " 개 실패" : "모두 통과 (" + tests.length + "개)");
  process.exit(failed ? 1 : 0);
})();
