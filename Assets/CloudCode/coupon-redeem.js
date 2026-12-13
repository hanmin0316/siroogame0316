// 쿠폰 등록. 쿠폰 목록은 서버에만 있어서 앱을 뜯어봐도 안 보여요.
// 한 계정은 같은 쿠폰을 한 번만 받을 수 있어요 (서버 지갑에 기록해요). 다이아는 서버 지갑에 바로 들어가요.
// 새 쿠폰은 아래 COUPONS 에 한 줄 더하고 다시 올리면(Deploy) 돼요.
//   code: 쿠폰 번호 (대소문자·띄어쓰기·- 는 무시해요), gold / diamonds: 보상
//   start / end: 쓸 수 있는 기간 (한국 날짜 yyyy-MM-dd, 비우면 제한 없음)
const { DataApi } = require("@unity-services/cloud-save-1.4");

// ===== 쿠폰 목록 (여기만 고치면 돼요) =====
const COUPONS = [
  { code: "WELCOME2026", gold: 10000, diamonds: 100, start: "", end: "2027-12-31" },
];
// ===== 쿠폰 목록 끝 =====

// <<WALLET_LIB (wallet.js, gacha-summon.js, coupon-redeem.js 에 똑같이 들어 있어요. 고치면 세 파일 모두 같이 고쳐요)
const WALLET_KEY = "wallet";
const KST_MS = 9 * 60 * 60 * 1000;

function kstDate(nowMs) {
  return new Date(nowMs + KST_MS).toISOString().slice(0, 10);
}
function kstWeek(nowMs) {
  const d = new Date(nowMs + KST_MS);
  const sinceMonday = (d.getUTCDay() + 6) % 7;
  return new Date(Date.UTC(d.getUTCFullYear(), d.getUTCMonth(), d.getUTCDate() - sinceMonday)).toISOString().slice(0, 10);
}
function kstMonth(nowMs) {
  return new Date(nowMs + KST_MS).toISOString().slice(0, 7);
}
function emptyWallet() {
  return { diamonds: 0, created: Date.now(), periods: {}, shop: { day: "", counts: {} }, looks: [], raidClaims: [], coupons: [], gacha: {}, ids: [] };
}
// 지갑을 읽어요. 없으면 null (새로 만드는 건 wallet.js 의 get 에서만)
async function loadWallet(api, projectId, playerId) {
  const res = await api.getProtectedItems(projectId, playerId, [WALLET_KEY]);
  const found = ((res && res.data && res.data.results) || []).find((r) => r.key === WALLET_KEY);
  if (!found || !found.value || typeof found.value !== "object") return null;
  const w = Object.assign(emptyWallet(), found.value);
  w.diamonds = Math.max(0, Math.floor(Number(w.diamonds) || 0));
  return { wallet: w, writeLock: found.writeLock };
}
// writeLock 이 다르면(그사이 다른 요청이 지갑을 바꿨으면) 실패해요 → 두 번 쓰기·복사 방지
async function saveWallet(api, projectId, playerId, wallet, writeLock) {
  await api.setProtectedItem(projectId, playerId, { key: WALLET_KEY, value: wallet, writeLock: writeLock || undefined });
}
// WALLET_LIB>>

function normalize(code) {
  return String(code || "").replace(/[\s-]/g, "").toUpperCase();
}

module.exports = async ({ params, context, logger }) => {
  const code = normalize(params.code);
  if (!code) return { status: "empty" };

  const def = COUPONS.find((c) => normalize(c.code) === code);
  if (!def) return { status: "not_found" };

  const today = kstDate(Date.now());
  if (def.start && today < def.start) return { status: "not_started" };
  if (def.end && today > def.end) return { status: "expired" };

  const { projectId, playerId } = context;
  const api = new DataApi(context);
  const loaded = await loadWallet(api, projectId, playerId);
  if (!loaded) return { status: "error" }; // 게임이 먼저 지갑을 만들어요 (wallet get)
  const w = loaded.wallet;
  if (w.coupons.includes(code)) return { status: "already_used" };

  const gold = Math.max(0, Number(def.gold) || 0);
  const diamonds = Math.max(0, Math.floor(Number(def.diamonds) || 0));
  w.coupons.push(code);
  w.diamonds += diamonds;
  try {
    await saveWallet(api, projectId, playerId, w, loaded.writeLock);
  } catch (err) {
    logger.warning("coupon wallet conflict", { "error.message": err.message });
    return { status: "error" };
  }
  logger.info("coupon redeemed", { code });
  return { status: "ok", gold, diamonds, balance: w.diamonds };
};

module.exports.params = {
  code: { type: "String", required: true },
};
