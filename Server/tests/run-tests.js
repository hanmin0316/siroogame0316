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
  const tokens = [];   // 서비스 SDK 를 어떤 토큰으로 만들었는지 (serviceToken / accessToken)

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
    async deletePrivateCustomItem(key, projectId, id) { if (!custom[id] || !custom[id][key]) throw new Error("404 not found"); delete custom[id][key]; }
    async deleteProtectedItems(projectId, playerId) { delete players[playerId]; }
    async deleteItems() {}
    async deletePublicItems() {}
  }
  function ranked(scores) {
    return Object.entries(scores).sort((a, b) => b[1] - a[1]).map(([playerId, score], rank) => ({ playerId, score, rank }));
  }
  class LeaderboardsApi {
    // 진짜 SDK 처럼: context 를 넘기면 serviceToken, { accessToken } 을 넘기면 플레이어 토큰
    constructor(opts) { this.token = opts && opts.serviceToken ? "service" : opts && opts.accessToken ? "player" : "none"; tokens.push(this.token); }
    async addLeaderboardPlayerScore(projectId, id, playerId, body) {
      if (this.token !== "service") throw new Error("403 플레이어 토큰으로는 리더보드에 못 써요 (project-access.ac)");
      board[playerId] = Math.max(board[playerId] || 0, body.score);
    }
        async getLeaderboardScores(projectId, id, offset, limit) { const r = ranked(board); return { data: { results: r.slice(offset, offset + limit), total: r.length } }; }
    async getLeaderboardPlayerScore(projectId, id, playerId) { const e = ranked(board).find((r) => r.playerId === playerId); if (!e) throw new Error("404"); return { data: e }; }
    async getLeaderboardVersions() { return { data: { results: archived.map((a) => ({ id: a.id, end: a.end })) } }; }
    async getLeaderboardVersionScores(projectId, id, v, offset, limit) { const r = ranked(archived.find((a) => a.id === v).scores); return { data: { results: r.slice(offset, offset + limit), total: r.length } }; }
    async getLeaderboardVersionPlayerScore(projectId, id, v, playerId) { const e = ranked(archived.find((a) => a.id === v).scores).find((r) => r.playerId === playerId); if (!e) throw new Error("404"); return { data: e }; }
  }
  function resetBoard(id, end) { archived.push({ id, end, scores: { ...board } }); for (const k of Object.keys(board)) delete board[k]; }
  return { players, custom, board, tokens, resetBoard, modules: { "@unity-services/cloud-save-1.4": { DataApi }, "@unity-services/leaderboards-1.1": { LeaderboardsApi } } };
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
let envName = "production";
function call(name, playerId, params) {
  return load(name)({ params: params || {}, context: { projectId: "p", playerId, accessToken: "t", serviceToken: "s", environmentName: envName }, logger });
}
async function wallet(playerId, params) { return call("wallet", playerId, params); }
async function newWallet(playerId, diamonds) { return wallet(playerId, { action: "get", localDiamonds: diamonds || 0 }); }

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

test("쿠폰: 번호 정리, 한 번만, 없는 번호, 다이아는 서버 지갑으로", async () => {
  await newWallet("a"); await newWallet("b");
  assert.strictEqual((await call("coupon-redeem", "a", { code: "" })).status, "empty");
  assert.strictEqual((await call("coupon-redeem", "a", { code: "nope" })).status, "not_found");
  const ok = await call("coupon-redeem", "a", { code: "welcome-2026 " });
  assert.deepStrictEqual(ok, { status: "ok", gold: 10000, diamonds: 100, balance: 100 });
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

test("소환: 1회·10회, 천장, 기록, 폰 기록 가져오기, 다이아 차감", async () => {
  assert.strictEqual((await call("gacha-summon", "g", { bannerId: "equipment", count: 1 })).error, "wallet_not_ready");
  await newWallet("g", 3000);
  fakes.players.g.wallet.value.diamonds = 1000;
  const r1 = await call("gacha-summon", "g", { bannerId: "equipment", count: 1, localPulls: 5, localPity: 7 });
  assert.ok(r1.ok);
  assert.strictEqual(r1.grades.length, 1);
  assert.strictEqual(r1.pulls, 6, "폰 기록 5회 + 1");
  assert.strictEqual(r1.diamonds, 950, "1회 = 50 다이아");
  // 두 번째부터는 폰이 보낸 값을 무시해요
  const r2 = await call("gacha-summon", "g", { bannerId: "equipment", count: 10, localPulls: 99999, localPity: 299 });
  assert.strictEqual(r2.pulls, 16);
  assert.strictEqual(r2.diamonds, 500, "10회 = 450 다이아");
  assert.strictEqual(r2.grades.length, 10);
  assert.ok(r2.grades.some((g) => g >= 2), "10회는 상급 이상 1개 확정");
  r2.itemIds.forEach((id, i) => assert.ok(id.startsWith("") && id.includes("_eq_" + r2.grades[i]), id));
  assert.strictEqual(fakes.players.g.gacha_log.value.length, 2);
  assert.strictEqual((await call("gacha-summon", "g", { bannerId: "nope", count: 1 })).error, "unknown_banner");
  fakes.players.g.wallet.value.diamonds = 400;
  const poor = await call("gacha-summon", "g", { bannerId: "equipment", count: 10 });
  assert.strictEqual(poor.error, "not_enough_diamonds");
  assert.strictEqual(poor.diamonds, 400);
});

test("소환: 신화 천장 300회 (운이 아무리 나빠도)", async () => {
  const orig = Math.random;
  Math.random = () => 0.999999; // 항상 하급
  await newWallet("p");
  fakes.players.p.wallet.value.diamonds = 100000;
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
    fakes.players.d = { wallet: { value: { diamonds: 1000, gacha: { equipment: { pulls: 1000, pity: 0 } } }, writeLock: "x" } };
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

test("지갑: 처음 만들 때 폰 다이아는 3000까지만, 저장 파일을 고쳐도 서버 잔액은 그대로", async () => {
  assert.strictEqual((await wallet("w", { action: "earn", earns: [] })).error, "wallet_not_ready");
  assert.strictEqual((await newWallet("w", 999999)).diamonds, 3000);
  assert.strictEqual((await newWallet("w", 999999)).diamonds, 3000, "두 번째부터는 폰 값을 무시");
});

test("지갑: 기간 한도 (일일 퀘스트 20, 주간 100, 주말 던전 주 250 …), 같은 요청 두 번은 한 번만", async () => {
  await newWallet("e");
  let r = await wallet("e", { action: "earn", earns: [{ id: "1", source: "quest_daily", amount: 20 }, { id: "2", source: "quest_daily", amount: 20 }] });
  assert.deepStrictEqual(r.results.map((x) => x.granted), [20, 0], "하루 20 까지");
  assert.strictEqual(r.diamonds, 20);
  r = await wallet("e", { action: "earn", earns: [{ id: "1", source: "quest_daily", amount: 20 }] });
  assert.strictEqual(r.results[0].duplicate, true);
  r = await wallet("e", { action: "earn", earns: JSON.stringify([{ id: "3", source: "weekend", amount: 200 }, { id: "4", source: "weekend", amount: 200 }]) });
  assert.deepStrictEqual(r.results.map((x) => x.granted), [200, 50], "주 250 까지");
  r = await wallet("e", { action: "earn", earns: [{ id: "5", source: "hack", amount: 99999 }, { id: "6", source: "dev", amount: 5000 }, { id: "7", source: "iap", ref: "pkg_dia_300", amount: 300 }] });
  assert.deepStrictEqual(r.results.map((x) => x.granted), [0, 0, 0], "모르는 종류·테스트 지급·결제 확인 전 패키지는 production 에서 0");
  assert.strictEqual(r.diamonds, 270);
  envName = "development";
  r = await wallet("e", { action: "earn", earns: [{ id: "8", source: "iap", ref: "pkg_dia_300", amount: 300 }, { id: "9", source: "dev", amount: 1000 }] });
  assert.deepStrictEqual(r.results.map((x) => x.granted), [300, 1000], "테스트 환경에서는 돼요");
  envName = "production";
});

test("지갑: 상점·의상 차감 (가격·하루 횟수는 서버 표)", async () => {
  await newWallet("s1", 1000);
  let r = await wallet("s1", { action: "spend_shop", ref: "dia_star_shard" });
  assert.deepStrictEqual([r.ok, r.diamonds], [true, 850]);
  await wallet("s1", { action: "spend_shop", ref: "dia_star_shard" });
  r = await wallet("s1", { action: "spend_shop", ref: "dia_star_shard" });
  assert.strictEqual(r.error, "limit", "하루 2번");
  assert.strictEqual((await wallet("s1", { action: "spend_shop", ref: "gold_skill_book" })).error, "unknown_product");
  r = await wallet("s1", { action: "spend_look", ref: "knight_05" });
  assert.deepStrictEqual([r.ok, r.diamonds], [true, 400]);
  r = await wallet("s1", { action: "spend_look", ref: "knight_05" });
  assert.deepStrictEqual([r.ok, r.diamonds], [true, 400], "이미 연 의상은 다시 안 빼요");
  assert.strictEqual((await wallet("s1", { action: "spend_look", ref: "knight_13" })).error, "not_enough_diamonds");
});

test("지갑: 레이드 순위 보상은 서버가 순위를 계산하고 시즌마다 한 번", async () => {
  await newWallet("r1"); await newWallet("r2");
  await call("raid-submit", "r1", { score: 500 });
  await call("raid-submit", "r2", { score: 300 });
  fakes.resetBoard("v1", "2026-12-14T15:00:00Z");
  let r = await wallet("r2", { action: "raid_claim", previous: true });
  assert.deepStrictEqual([r.ok, r.rank, r.rewardDiamonds, r.material, r.diamonds], [true, 2, 200, 20, 200]);
  assert.strictEqual((await wallet("r2", { action: "raid_claim", previous: true })).error, "already_claimed");
  await newWallet("r3");
  assert.strictEqual((await wallet("r3", { action: "raid_claim", previous: true })).error, "no_record");
});

test("지갑: 동시에 두 번 보내도 다이아가 복사되거나 두 번 빠지지 않아요", async () => {
  await newWallet("c");
  fakes.players.c.wallet.value.diamonds = 450;
  const [a, b] = await Promise.all([
    call("gacha-summon", "c", { bannerId: "skill", count: 10 }),
    call("gacha-summon", "c", { bannerId: "skill", count: 10 }),
  ]);
  assert.strictEqual([a, b].filter((r) => r.ok).length, 1, "한 번만 성공");
  assert.strictEqual(fakes.players.c.wallet.value.diamonds, 0);
  const [x, y] = await Promise.all([
    wallet("c", { action: "earn", earns: [{ id: "q1", source: "quest_weekly", amount: 100 }] }),
    wallet("c", { action: "earn", earns: [{ id: "q2", source: "quest_weekly", amount: 100 }] }),
  ]);
  assert.strictEqual(fakes.players.c.wallet.value.diamonds, 100, "주간 한도 100 을 넘지 않아요");
});

test("지갑 코드가 세 파일에서 똑같아요", async () => {
  const fs = require("fs");
  const block = (f) => { const s = fs.readFileSync(path.join(SCRIPTS, f), "utf8"); return s.slice(s.indexOf("// <<WALLET_LIB"), s.indexOf("// WALLET_LIB>>")); };
  assert.strictEqual(block("gacha-summon.js"), block("wallet.js"));
  assert.strictEqual(block("coupon-redeem.js"), block("wallet.js"));
});

test("저장 받기 (다른 기기에서 이어 하기)", async () => {
  assert.strictEqual((await call("save-get", "x")).exists, false);
  await call("save-put", "x", { json: JSON.stringify({ gold: 7 }) });
  const r = await call("save-get", "x");
  assert.strictEqual(JSON.parse(r.json).gold, 7);
});

test("저장 백업: 크기·JSON 확인", async () => {
  assert.strictEqual((await call("save-put", "s", { json: "" })).ok, false);
  assert.strictEqual((await call("save-put", "s", { json: "{bad" })).ok, false);
  assert.ok((await call("save-put", "s", { json: JSON.stringify({ gold: 1 }), savedAtTicks: 1 })).ok);
  assert.strictEqual(JSON.parse(fakes.players.s.save.value).gold, 1);
});

test("계정 탈퇴: 확인 글자가 있어야 하고, 내 데이터만 지워요", async () => {
  assert.strictEqual((await call("account-delete", "d1", {})).error, "confirm");
  await call("nickname-register", "d1", { name: "탈퇴할사람" });
  await call("nickname-register", "d2", { name: "남을사람" });
  await call("save-put", "d1", { json: JSON.stringify({ gold: 1 }) });
  await call("save-put", "d2", { json: JSON.stringify({ gold: 2 }) });
  await newWallet("d1", 100);
  await newWallet("d2", 200);
  assert.ok((await call("account-delete", "d1", { confirm: "DELETE" })).ok);
  assert.strictEqual(fakes.players.d1, undefined, "d1 의 저장·지갑·닉네임이 다 지워져요");
  assert.strictEqual((await call("save-get", "d1")).exists, false);
  assert.strictEqual(JSON.parse((await call("save-get", "d2")).json).gold, 2, "다른 사람 데이터는 그대로");
  assert.strictEqual((await wallet("d2", { action: "get" })).diamonds, 200);
  assert.strictEqual(fakes.custom.player_nicknames.p_d1, undefined);
  assert.strictEqual(fakes.custom.player_nicknames.p_d2.value, "남을사람");
  assert.ok((await call("nickname-register", "d3", { name: "탈퇴할사람" })).ok, "탈퇴한 사람의 닉네임은 풀려요");
  assert.strictEqual((await call("nickname-check", "d3", { name: "남을사람" })).error, "taken");
  assert.ok((await call("account-delete", "d1", { confirm: "DELETE" })).ok, "두 번 불러도 괜찮아요 (다시 시도)");
});

test("계정 탈퇴: 레이드 순위표에서 바로 사라져요", async () => {
  await call("nickname-register", "k1", { name: "일등" });
  await call("nickname-register", "k2", { name: "이등" });
  await call("raid-submit", "k1", { score: 900 });
  await call("raid-submit", "k2", { score: 100 });
  await call("account-delete", "k1", { confirm: "DELETE" });
  const b = await call("raid-board", "k2", {});
  assert.deepStrictEqual(b.entries.map((e) => e.name), ["이등"]);
  fakes.resetBoard("v1", "2026-12-14T15:00:00Z");
  const prev = await call("raid-board", "k2", { previous: true });
  assert.deepStrictEqual(prev.entries.map((e) => e.name), ["이등"], "지난 시즌 순위표에서도 숨겨요");
});

test("접근 권한: 모든 스크립트는 부른 사람(context.playerId)의 데이터만 써요", async () => {
  const fs = require("fs");
  for (const f of fs.readdirSync(SCRIPTS).filter((n) => n.endsWith(".js"))) {
    const src = fs.readFileSync(path.join(SCRIPTS, f), "utf8");
    // 다른 사람 id 를 넘겨받는 파라미터가 없어야 해요
    assert.ok(!/params\.(playerId|player|otherPlayerId|targetId|userId|uid)\b/.test(src), f + ": 다른 플레이어 id 를 받으면 안 돼요");
    assert.ok(!/playerId\s*:\s*\{\s*type/.test(src), f + ": playerId 파라미터를 선언하면 안 돼요");
    // 플레이어 데이터를 읽거나 쓸 때 playerId 는 context 에서만 와요
    const uses = src.match(/(get|set|delete)(Protected|Public)?Items?(Batch)?\(projectId, ([a-zA-Z.]+)/g) || [];
    for (const u of uses) assert.ok(/, playerId$/.test(u), f + ": " + u);
  }
});

test("접근 권한: 리더보드는 서버 권한으로만 읽고 쓰고, 플레이어 직접 접근은 막아요", async () => {
  await call("raid-submit", "t1", { score: 5 });
  assert.strictEqual(fakes.board.t1, 5);
  assert.strictEqual(fakes.tokens[fakes.tokens.length - 1], "service");
  const fs = require("fs");
  const policy = JSON.parse(fs.readFileSync(path.join(SCRIPTS, "project-access.ac"), "utf8"));
  const denies = policy.Statements.filter((s) => s.Effect === "Deny" && s.Principal === "Player" && (s.Action.includes("Write") || s.Action.includes("*"))).map((s) => s.Resource);
  assert.ok(denies.includes("urn:ugs:leaderboards:/**"), "플레이어가 리더보드에 직접 점수 쓰기 금지");
  await call("raid-board", "t1", {});
  await wallet("t1", { action: "get", localDiamonds: 0 });
  await wallet("t1", { action: "raid_claim" });
  assert.ok(fakes.tokens.every((t) => t === "service"), "리더보드는 모두 서버 권한으로 읽고 써요 (플레이어 토큰 " + fakes.tokens.join(",") + ")");
  for (const f of require("fs").readdirSync(SCRIPTS).filter((n) => n.endsWith(".js")))
    assert.ok(!/LeaderboardsApi\(\{\s*accessToken/.test(require("fs").readFileSync(path.join(SCRIPTS, f), "utf8")), f + ": 리더보드를 플레이어 토큰으로 열면 접근 제어에 막혀요");
  assert.ok(denies.includes("urn:ugs:cloud-save:/**"), "플레이어가 Cloud Save 에 직접 쓰기 금지");
});

test("관리자(테스트) 기능: 운영(production) 서버에서는 다이아 지급이 안 돼요", async () => {
  await newWallet("adm", 0);
  envName = "production";
  const r = await wallet("adm", { action: "earn", earns: [{ id: "x1", source: "dev", amount: 5000 }] });
  assert.strictEqual(r.diamonds, 0);
  const iap = await wallet("adm", { action: "earn", earns: [{ id: "x2", source: "iap", amount: 500, ref: "pkg_dia_300" }] });
  assert.strictEqual(iap.diamonds, 0, "영수증 검사 전에는 운영 서버에서 결제 다이아도 안 들어와요");
});

test("홈페이지용 약관 HTML 이 게임 안 글과 같아요", async () => {
  const r = require("child_process").spawnSync(process.execPath, [path.join(__dirname, "..", "tools", "legal-site.js"), "--check"], { encoding: "utf8" });
  assert.strictEqual(r.status, 0, r.stderr);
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
