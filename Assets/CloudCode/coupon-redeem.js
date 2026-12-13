// 쿠폰 등록. 쿠폰 목록은 서버에만 있어서 앱을 뜯어봐도 안 보여요.
// 한 계정은 같은 쿠폰을 한 번만 받을 수 있어요 (서버가 기록해요).
// 새 쿠폰은 아래 COUPONS 에 한 줄 더하고 다시 올리면(Deploy) 돼요.
//   code: 쿠폰 번호 (대소문자·띄어쓰기·- 는 무시해요), gold / diamonds: 보상
//   start / end: 쓸 수 있는 기간 (한국 날짜 yyyy-MM-dd, 비우면 제한 없음)
const { DataApi } = require("@unity-services/cloud-save-1.4");

// ===== 쿠폰 목록 (여기만 고치면 돼요) =====
const COUPONS = [
  { code: "WELCOME2026", gold: 10000, diamonds: 100, start: "", end: "2027-12-31" },
];
// ===== 쿠폰 목록 끝 =====

const KST_OFFSET_MS = 9 * 60 * 60 * 1000;
const USED_KEY = "coupons_used";

function normalize(code) {
  return String(code || "").replace(/[\s-]/g, "").toUpperCase();
}

function todayKst(nowMs) {
  return new Date(nowMs + KST_OFFSET_MS).toISOString().slice(0, 10);
}

async function readItem(api, projectId, playerId, key) {
  const res = await api.getProtectedItems(projectId, playerId, [key]);
  const found = ((res && res.data && res.data.results) || []).find((r) => r.key === key);
  return found || null;
}

module.exports = async ({ params, context, logger }) => {
  const code = normalize(params.code);
  if (!code) return { status: "empty" };

  const def = COUPONS.find((c) => normalize(c.code) === code);
  if (!def) return { status: "not_found" };

  const today = todayKst(Date.now());
  if (def.start && today < def.start) return { status: "not_started" };
  if (def.end && today > def.end) return { status: "expired" };

  const { projectId, playerId } = context;
  const api = new DataApi(context);
  const item = await readItem(api, projectId, playerId, USED_KEY);
  const used = item && Array.isArray(item.value) ? item.value : [];
  if (used.includes(code)) return { status: "already_used" };

  used.push(code);
  try {
    // writeLock: 같은 쿠폰을 동시에 두 번 눌러도 한 번만 받아요
    await api.setProtectedItem(projectId, playerId, { key: USED_KEY, value: used, writeLock: item ? item.writeLock : undefined });
  } catch (err) {
    logger.warning("coupon write conflict", { "error.message": err.message });
    return { status: "already_used" };
  }
  logger.info("coupon redeemed", { code });
  return { status: "ok", gold: Math.max(0, Number(def.gold) || 0), diamonds: Math.max(0, Math.floor(Number(def.diamonds) || 0)) };
};

module.exports.params = {
  code: { type: "String", required: true },
};
