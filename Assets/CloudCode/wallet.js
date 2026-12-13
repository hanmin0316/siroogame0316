// 다이아 지갑 (서버가 다이아 잔액을 관리해요). 폰 저장의 다이아는 보여 주기용이라, 저장 파일을 고쳐도 서버 잔액은 안 바뀌어요.
//   action = "get"        : 잔액 받기 (처음이면 지갑을 만들어요)
//   action = "earn"       : 다이아 받기 (퀘스트·출석·주말 던전·레이드 단계 보상). 기간마다 받을 수 있는 최대치를 넘으면 그만큼은 안 줘요.
//   action = "spend_shop" : 다이아 상점 구매 (가격·하루 구매 횟수를 서버 표로 확인)
//   action = "spend_look" : 의상 열기 (가격을 서버 표로 확인, 이미 연 의상은 다시 안 빼요)
//   action = "raid_claim" : 레이드 순위 보상 (순위를 서버가 리더보드에서 직접 계산)
//   action = "dev_grant"  : 테스트용 다이아 (production 환경에서는 안 돼요)
// 기간 한도·가격표(ECONOMY)는 유니티 메뉴 [IdleGacha > 서버 > 소환표·경제표를 서버 스크립트에 넣기] 로 게임 설정에서 다시 만들어요.
const { DataApi } = require("@unity-services/cloud-save-1.4");
const { LeaderboardsApi } = require("@unity-services/leaderboards-1.1");

// <<ECONOMY (메뉴가 자동으로 바꾸는 부분이에요. 직접 고치지 마세요)
const ECONOMY = {"quest":{"daily":20,"weekly":100,"monthly":200},"attendanceMaxPerDay":300,"weekendWeeklyCap":250,"raidTierWeekly":600,"raidRank":[{"maxRank":1,"diamonds":300,"material":30},{"maxRank":3,"diamonds":200,"material":20},{"maxRank":10,"diamonds":120,"material":12},{"maxRank":20,"diamonds":60,"material":6},{"maxRank":30,"diamonds":30,"material":3}],"shop":{"dia_gold_pouch":{"price":50,"dailyLimit":3},"dia_enhance_stone":{"price":100,"dailyLimit":3},"dia_star_shard":{"price":150,"dailyLimit":2},"dia_breakthrough":{"price":200,"dailyLimit":2}},"iap":{"pkg_dia_300":300,"pkg_dia_1650":1650,"pkg_dia_3600":3600,"pkg_dia_8000":8000},"looks":{"knight_05":300,"knight_06":300,"knight_07":300,"knight_08":300,"knight_09":300,"knight_10":300,"knight_11":300,"knight_12":300,"knight_13":500,"knight_14":500,"knight_15":500,"knight_16":500,"priest_05":300,"priest_06":300,"priest_07":300,"priest_08":300,"priest_09":300,"priest_10":300,"priest_11":300,"priest_12":300,"priest_13":500,"priest_14":500,"priest_15":500,"priest_16":500,"archer_05":300,"archer_06":300,"archer_07":300,"archer_08":300,"archer_09":300,"archer_10":300,"archer_11":300,"archer_12":300,"archer_13":500,"archer_14":500,"archer_15":500,"archer_16":500,"mage_05":300,"mage_06":300,"mage_07":300,"mage_08":300,"mage_09":300,"mage_10":300,"mage_11":300,"mage_12":300,"mage_13":500,"mage_14":500,"mage_15":500,"mage_16":500}};
// ECONOMY>>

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

const IMPORT_MAX = 3000;      // 지갑이 처음 생길 때 폰에 있던 다이아를 이만큼까지만 옮겨 와요
const MAX_EARN_ITEMS = 50;    // 한 번에 보내는 받기 요청 수
const LEADERBOARD_ID = "raid_weekly";

// 받기 종류별 기간과 한도
function earnRule(source) {
  switch (source) {
    case "quest_daily": return { period: "day", cap: ECONOMY.quest.daily };
    case "quest_weekly": return { period: "week", cap: ECONOMY.quest.weekly };
    case "quest_monthly": return { period: "month", cap: ECONOMY.quest.monthly };
    case "attendance": return { period: "day", cap: ECONOMY.attendanceMaxPerDay };
    case "weekend": return { period: "week", cap: ECONOMY.weekendWeeklyCap };
    case "raid_tier": return { period: "week", cap: ECONOMY.raidTierWeekly };
    default: return null;
  }
}

function periodKey(period, nowMs) {
  if (period === "day") return kstDate(nowMs);
  if (period === "week") return kstWeek(nowMs);
  return kstMonth(nowMs);
}

function isProduction(context) {
  const env = String(context.environmentName || "production").toLowerCase();
  return env === "production";
}

function rememberId(w, id) {
  if (!id) return;
  w.ids.push(String(id));
  while (w.ids.length > 300) w.ids.shift();
}

// 한 건 받기: 실제로 준 개수를 돌려줘요 (한도를 넘은 만큼은 0)
function applyEarn(w, e, nowMs, context) {
  const amount = Math.max(0, Math.floor(Number(e.amount) || 0));
  const id = String(e.id || "");
  if (id && w.ids.includes(id)) return { id, granted: 0, duplicate: true }; // 응답을 못 받고 다시 보낸 것
  if (amount === 0) { rememberId(w, id); return { id, granted: 0 }; }

  let granted = 0;
  if (e.source === "iap") {
    // 진짜 결제 확인(영수증 검사)을 붙이기 전까지는 테스트 환경에서만 돼요
    const pack = ECONOMY.iap[String(e.ref || "")];
    granted = !isProduction(context) && pack ? Math.min(amount, pack) : 0;
  } else if (e.source === "dev") {
    granted = isProduction(context) ? 0 : Math.min(amount, 100000);
  } else {
    const rule = earnRule(e.source);
    if (rule) {
      const key = periodKey(rule.period, nowMs);
      const p = w.periods[e.source] && w.periods[e.source].key === key ? w.periods[e.source] : { key, earned: 0 };
      granted = Math.max(0, Math.min(amount, rule.cap - p.earned));
      p.earned += granted;
      w.periods[e.source] = p;
    }
  }
  w.diamonds += granted;
  rememberId(w, id);
  return { id, granted };
}

async function raidRank(context, previous) {
  const { projectId, playerId } = context;
  const lb = new LeaderboardsApi(context); // 서버 권한 (플레이어 직접 접근은 project-access.ac 로 막아요)
  try {
    if (previous) {
      const res = await lb.getLeaderboardVersions(projectId, LEADERBOARD_ID);
      const versions = ((res && res.data && res.data.results) || []).filter((v) => v && v.id);
      versions.sort((a, b) => String(b.end || "").localeCompare(String(a.end || "")));
      if (versions.length === 0) return null;
      const me = (await lb.getLeaderboardVersionPlayerScore(projectId, LEADERBOARD_ID, versions[0].id, playerId)).data;
      return { season: "v:" + versions[0].id, rank: (Number(me.rank) || 0) + 1, score: Number(me.score) || 0 };
    }
    const me = (await lb.getLeaderboardPlayerScore(projectId, LEADERBOARD_ID, playerId)).data;
    return { season: "w:" + kstWeek(Date.now()), rank: (Number(me.rank) || 0) + 1, score: Number(me.score) || 0 };
  } catch (e) {
    return null; // 기록 없음
  }
}

function rankReward(rank) {
  for (const r of ECONOMY.raidRank) if (rank <= r.maxRank) return r;
  return null;
}

module.exports = async ({ params, context, logger }) => {
  const { projectId, playerId } = context;
  const api = new DataApi(context);
  const action = String(params.action || "get");
  const now = Date.now();

  let loaded = await loadWallet(api, projectId, playerId);
  if (!loaded) {
    if (action !== "get") return { ok: false, error: "wallet_not_ready" };
    // 처음: 폰에 있던 다이아를 한도까지만 옮겨 와요
    const w = emptyWallet();
    w.diamonds = Math.max(0, Math.min(IMPORT_MAX, Math.floor(Number(params.localDiamonds) || 0)));
    try { await saveWallet(api, projectId, playerId, w, null); } catch (e) { return { ok: false, error: "busy" }; }
    logger.info("wallet created", { imported: w.diamonds });
    return { ok: true, diamonds: w.diamonds, created: true };
  }
  const w = loaded.wallet;
  let result = { ok: true };

  switch (action) {
    case "get":
      return { ok: true, diamonds: w.diamonds };

    case "earn": {
      let list = params.earns;
      if (typeof list === "string") { try { list = JSON.parse(list); } catch (e) { list = []; } }
      if (list && !Array.isArray(list) && Array.isArray(list.earns)) list = list.earns;
      if (!Array.isArray(list)) list = [];
      const results = list.slice(0, MAX_EARN_ITEMS).map((e) => applyEarn(w, e || {}, now, context));
      result = { ok: true, results };
      break;
    }

    case "spend_shop": {
      const id = String(params.ref || "");
      const product = ECONOMY.shop[id];
      if (!product) return { ok: false, error: "unknown_product", diamonds: w.diamonds };
      const today = kstDate(now);
      if (w.shop.day !== today) w.shop = { day: today, counts: {} };
      const bought = w.shop.counts[id] || 0;
      if (product.dailyLimit > 0 && bought >= product.dailyLimit) return { ok: false, error: "limit", diamonds: w.diamonds };
      if (w.diamonds < product.price) return { ok: false, error: "not_enough_diamonds", diamonds: w.diamonds };
      w.diamonds -= product.price;
      w.shop.counts[id] = bought + 1;
      result = { ok: true, spent: product.price };
      break;
    }

    case "spend_look": {
      const id = String(params.ref || "");
      const price = ECONOMY.looks[id];
      if (price === undefined) return { ok: false, error: "unknown_look", diamonds: w.diamonds };
      if (w.looks.includes(id)) return { ok: true, spent: 0, diamonds: w.diamonds };
      if (w.diamonds < price) return { ok: false, error: "not_enough_diamonds", diamonds: w.diamonds };
      w.diamonds -= price;
      w.looks.push(id);
      result = { ok: true, spent: price };
      break;
    }

    case "raid_claim": {
      // 일요일(한국)에는 이번 시즌, 그 밖에는 지난 시즌(초기화 때 보관된 기록)
      const sunday = new Date(now + KST_MS).getUTCDay() === 0;
      const previous = !!params.previous || !sunday;
      const me = await raidRank(context, previous);
      if (!me || me.score <= 0) return { ok: false, error: "no_record", diamonds: w.diamonds };
      if (w.raidClaims.includes(me.season)) return { ok: false, error: "already_claimed", diamonds: w.diamonds };
      const reward = rankReward(me.rank);
      w.raidClaims.push(me.season);
      while (w.raidClaims.length > 60) w.raidClaims.shift();
      if (reward) w.diamonds += reward.diamonds;
      result = { ok: true, rank: me.rank, rewardDiamonds: reward ? reward.diamonds : 0, material: reward ? reward.material : 0 };
      break;
    }

    case "dev_grant": {
      if (isProduction(context)) return { ok: false, error: "production", diamonds: w.diamonds };
      w.diamonds += Math.max(0, Math.min(100000, Math.floor(Number(params.amount) || 0)));
      break;
    }

    default:
      return { ok: false, error: "unknown_action", diamonds: w.diamonds };
  }

  try {
    await saveWallet(api, projectId, playerId, w, loaded.writeLock);
  } catch (err) {
    logger.warning("wallet conflict", { action, "error.message": err.message });
    const fresh = await loadWallet(api, projectId, playerId);
    return { ok: false, error: "busy", diamonds: fresh ? fresh.wallet.diamonds : w.diamonds };
  }
  result.diamonds = w.diamonds;
  return result;
};

module.exports.params = {
  action: { type: "String", required: true },
  localDiamonds: { type: "Numeric", required: false },
  earns: { type: "Any", required: false }, // [{ id, source, amount, ref }]
  ref: { type: "String", required: false },
  previous: { type: "Boolean", required: false },
  amount: { type: "Numeric", required: false },
};
