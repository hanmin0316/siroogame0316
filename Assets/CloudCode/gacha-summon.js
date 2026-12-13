// 장비·스킬 소환 (서버에서 확률을 굴려요). 한국 확률형 아이템 규정 대응:
//   · 등급 확률, 소환 레벨, 신화 천장(300회), 10회 소환 상급 이상 1개 확정을 게임과 똑같이 서버에서 계산해요.
//   · 천장 카운트와 누적 소환 횟수는 서버가 보관하고(플레이어가 못 고쳐요), 소환 기록을 최근 300번까지 남겨요.
// 소환표(GACHA_TABLES)는 유니티 메뉴 [IdleGacha > 서버 > 소환표를 서버 스크립트에 넣기] 로 게임 설정에서 다시 만들 수 있어요.
// 확률이나 아이템을 바꾸면 그 메뉴를 누르고 이 파일을 다시 올려야(Deploy) 게임과 서버가 같아져요.
const { DataApi } = require("@unity-services/cloud-save-1.4");

// <<GACHA_TABLES (메뉴가 자동으로 바꾸는 부분이에요. 직접 고치지 마세요)
const GACHA_TABLES = {"equipment":{"singleCost":50,"tenCost":450,"mythPity":300,"tenPullGuaranteeHigh":true,"levels":[{"pullsToReach":0,"rates":[80,18,2,0,0]},{"pullsToReach":10,"rates":[77,20,3,0,0]},{"pullsToReach":30,"rates":[74,22,4,0,0]},{"pullsToReach":60,"rates":[71,24,5,0,0]},{"pullsToReach":100,"rates":[67.5,26,6,0.5,0]},{"pullsToReach":160,"rates":[64,28,7.3,0.7,0]},{"pullsToReach":250,"rates":[60.45,30,8.5,1,0.05]},{"pullsToReach":380,"rates":[56.9,32,9.7,1.3,0.1]},{"pullsToReach":550,"rates":[53.35,34,10.9,1.6,0.15]},{"pullsToReach":800,"rates":[49.8,36,12,2,0.2]}],"items":[["knight_eq_00","knight_eq_01","knight_eq_02","knight_eq_03","knight_eq_04","mage_eq_00","mage_eq_01","mage_eq_02","mage_eq_03","mage_eq_04","archer_eq_00","archer_eq_01","archer_eq_02","archer_eq_03","archer_eq_04","priest_eq_00","priest_eq_01","priest_eq_02","priest_eq_03","priest_eq_04"],["knight_eq_10","knight_eq_11","knight_eq_12","knight_eq_13","knight_eq_14","mage_eq_10","mage_eq_11","mage_eq_12","mage_eq_13","mage_eq_14","archer_eq_10","archer_eq_11","archer_eq_12","archer_eq_13","archer_eq_14","priest_eq_10","priest_eq_11","priest_eq_12","priest_eq_13","priest_eq_14"],["knight_eq_20","knight_eq_21","knight_eq_22","knight_eq_23","knight_eq_24","mage_eq_20","mage_eq_21","mage_eq_22","mage_eq_23","mage_eq_24","archer_eq_20","archer_eq_21","archer_eq_22","archer_eq_23","archer_eq_24","priest_eq_20","priest_eq_21","priest_eq_22","priest_eq_23","priest_eq_24"],["knight_eq_30","knight_eq_31","knight_eq_32","knight_eq_33","knight_eq_34","mage_eq_30","mage_eq_31","mage_eq_32","mage_eq_33","mage_eq_34","archer_eq_30","archer_eq_31","archer_eq_32","archer_eq_33","archer_eq_34","priest_eq_30","priest_eq_31","priest_eq_32","priest_eq_33","priest_eq_34"],["knight_eq_40","knight_eq_41","knight_eq_42","mage_eq_40","mage_eq_41","mage_eq_42","archer_eq_40","archer_eq_41","archer_eq_42","priest_eq_40","priest_eq_41","priest_eq_42"]]},"skill":{"singleCost":50,"tenCost":450,"mythPity":300,"tenPullGuaranteeHigh":true,"levels":[{"pullsToReach":0,"rates":[80,18,2,0,0]},{"pullsToReach":10,"rates":[77,20,3,0,0]},{"pullsToReach":30,"rates":[74,22,4,0,0]},{"pullsToReach":60,"rates":[71,24,5,0,0]},{"pullsToReach":100,"rates":[67.5,26,6,0.5,0]},{"pullsToReach":160,"rates":[64,28,7.3,0.7,0]},{"pullsToReach":250,"rates":[60.45,30,8.5,1,0.05]},{"pullsToReach":380,"rates":[56.9,32,9.7,1.3,0.1]},{"pullsToReach":550,"rates":[53.35,34,10.9,1.6,0.15]},{"pullsToReach":800,"rates":[49.8,36,12,2,0.2]}],"items":[["knight_sk_00","knight_sk_01","knight_sk_02","mage_sk_00","mage_sk_01","mage_sk_02","archer_sk_00","archer_sk_01","archer_sk_02","priest_sk_00","priest_sk_01","priest_sk_02"],["knight_sk_10","knight_sk_11","knight_sk_12","mage_sk_10","mage_sk_11","mage_sk_12","archer_sk_10","archer_sk_11","archer_sk_12","priest_sk_10","priest_sk_11","priest_sk_12"],["knight_sk_20","knight_sk_21","knight_sk_22","mage_sk_20","mage_sk_21","mage_sk_22","archer_sk_20","archer_sk_21","archer_sk_22","priest_sk_20","priest_sk_21","priest_sk_22"],["knight_sk_30","knight_sk_31","knight_sk_32","mage_sk_30","mage_sk_31","mage_sk_32","archer_sk_30","archer_sk_31","archer_sk_32","priest_sk_30","priest_sk_31","priest_sk_32"],["knight_sk_40","knight_sk_41","mage_sk_40","mage_sk_41","archer_sk_40","archer_sk_41","priest_sk_40","priest_sk_41"]]}};
// GACHA_TABLES>>

const GRADE_COUNT = 5; // 하급, 중급, 상급, 최상급, 신화
const MYTH = 4, HIGH = 2;
const STATE_KEY = "gacha";
const LOG_KEY = "gacha_log";
const LOG_MAX = 300;
const MAX_IMPORTED_PULLS = 100000; // 서버 기록이 생기기 전 폰 기록을 한 번 가져올 때의 상한

// ---------- 게임(GachaRules.cs)과 똑같은 계산 ----------

function levelFor(table, totalPulls) {
  let level = 1;
  for (let i = 0; i < table.levels.length; i++) if (totalPulls >= table.levels[i].pullsToReach) level = i + 1;
  return level;
}

function rate(table, level, grade) {
  if (table.levels.length === 0) return grade === 0 ? 100 : 0;
  const l = table.levels[Math.max(0, Math.min(table.levels.length - 1, level - 1))];
  return l.rates && grade < l.rates.length ? l.rates[grade] : 0;
}

// pityRef = { value }: 신화 없이 소환한 횟수 (뽑은 뒤 갱신)
function roll(table, level, pityRef, forceHigh, random) {
  let result;
  if (table.mythPity > 0 && pityRef.value + 1 >= table.mythPity) {
    result = MYTH;
  } else {
    const u = random() * 100;
    let acc = 0;
    result = 0;
    for (let g = GRADE_COUNT - 1; g >= 1; g--) {
      acc += rate(table, level, g);
      if (u < acc) { result = g; break; }
    }
    if (forceHigh && result < HIGH) result = HIGH;
  }
  pityRef.value = result === MYTH ? 0 : pityRef.value + 1;
  return result;
}

function rollMany(table, count, totalPullsBefore, pityRef, random) {
  const results = [];
  let gotHigh = false;
  for (let i = 0; i < count; i++) {
    const force = table.tenPullGuaranteeHigh && count >= 10 && i === count - 1 && !gotHigh;
    const level = levelFor(table, totalPullsBefore + i);
    results.push(roll(table, level, pityRef, force, random));
    if (results[i] >= HIGH) gotHigh = true;
  }
  return results;
}

function pickItem(table, grade, random) {
  const pool = (table.items && table.items[grade]) || [];
  return pool.length > 0 ? pool[Math.floor(random() * pool.length)] : "";
}

// ---------- 서버 저장 ----------

async function readItems(api, projectId, playerId, keys) {
  const res = await api.getProtectedItems(projectId, playerId, keys);
  const map = {};
  for (const r of (res && res.data && res.data.results) || []) map[r.key] = r;
  return map;
}

function clampInt(v, min, max) {
  const n = Math.floor(Number(v));
  if (!Number.isFinite(n)) return min;
  return Math.max(min, Math.min(max, n));
}

module.exports = async ({ params, context, logger }) => {
  const bannerId = String(params.bannerId || "");
  const table = GACHA_TABLES[bannerId];
  if (!table) return { ok: false, error: "unknown_banner" };
  const count = Number(params.count) >= 10 ? 10 : 1;

  const { projectId, playerId } = context;
  const api = new DataApi(context);
  const items = await readItems(api, projectId, playerId, [STATE_KEY, LOG_KEY]);
  const stateItem = items[STATE_KEY];
  const state = stateItem && stateItem.value && typeof stateItem.value === "object" ? stateItem.value : {};

  let banner = state[bannerId];
  if (!banner) {
    // 서버 소환을 처음 쓰는 계정: 폰에 있던 기록을 한 번만 가져와요 (천장이 사라지지 않게)
    const maxPity = table.mythPity > 0 ? table.mythPity - 1 : 0;
    banner = { pulls: clampInt(params.localPulls, 0, MAX_IMPORTED_PULLS), pity: clampInt(params.localPity, 0, maxPity), imported: true };
  }

  const pullsBefore = banner.pulls;
  const pityRef = { value: banner.pity };
  const grades = rollMany(table, count, pullsBefore, pityRef, Math.random);
  const itemIds = grades.map((g) => pickItem(table, g, Math.random));

  state[bannerId] = { pulls: pullsBefore + count, pity: pityRef.value };
  const log = items[LOG_KEY] && Array.isArray(items[LOG_KEY].value) ? items[LOG_KEY].value : [];
  log.push({ t: Date.now(), banner: bannerId, count, level: levelFor(table, pullsBefore), pityBefore: banner.pity, pityAfter: pityRef.value, grades, itemIds });
  while (log.length > LOG_MAX) log.shift();

  try {
    // writeLock: 소환을 동시에 두 번 보내도 천장 카운트가 꼬이지 않아요 (늦게 온 쪽은 실패)
    await api.setProtectedItem(projectId, playerId, { key: STATE_KEY, value: state, writeLock: stateItem ? stateItem.writeLock : undefined });
  } catch (err) {
    logger.warning("gacha state conflict", { "error.message": err.message });
    return { ok: false, error: "busy" };
  }
  await api.setProtectedItem(projectId, playerId, { key: LOG_KEY, value: log });

  return { ok: true, grades, itemIds, pity: pityRef.value, pulls: pullsBefore + count };
};

module.exports.params = {
  bannerId: { type: "String", required: true },
  count: { type: "Numeric", required: true },
  localPulls: { type: "Numeric", required: false },
  localPity: { type: "Numeric", required: false },
};
