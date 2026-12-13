// 계정 탈퇴: 이 플레이어의 서버 데이터를 모두 지워요. 게임이 이 스크립트를 부른 뒤 로그인 계정(Unity Authentication)도 지워요.
//  · 플레이어 데이터(Cloud Save): 저장, 다이아 지갑, 소환 기록, 닉네임 등 보호 데이터 전부 + 혹시 있을 일반·공개 데이터
//  · 닉네임 목록(게임 데이터): 내 이름 자리를 풀고(다른 사람이 쓸 수 있게), 랭킹 표시용 이름을 지워요
//  · 레이드 랭킹: 리더보드 점수는 스크립트로 지울 수 없어서, "탈퇴한 id" 표시(deleted_players)를 남기고
//    raid-board 가 그 점수를 순위표에서 바로 숨겨요. 점수는 매주 초기화 때 사라지고,
//    지난 시즌 보관본에는 이름 없는 플레이어 id 만 남아요 (누구인지 알 수 있는 정보는 없어요).
// 누가 불러도 "부른 사람 자신"(context.playerId)의 데이터만 지워요. 다른 사람 id 는 받지 않아요.
const { DataApi } = require("@unity-services/cloud-save-1.4");

const NAMES_ID = "nicknames";              // nickname-register 와 같아요: 이름 열쇠 → 주인 playerId
const PLAYER_NAMES_ID = "player_nicknames"; // p_playerId → 닉네임 (랭킹 표시용)
const DELETED_ID = "deleted_players";      // p_playerId → 탈퇴 시각 (랭킹에서 숨기기용, 다른 정보는 없어요)
const CONFIRM = "DELETE";

function duplicateKey(name) {
  return String(name || "").normalize("NFKC").trim().toLowerCase();
}

function storageKey(dupKey) {
  return "n_" + Buffer.from(dupKey, "utf8").toString("hex");
}

async function readCustom(api, projectId, id, key) {
  const res = await api.getPrivateCustomItems(projectId, id, [key]);
  return ((res && res.data && res.data.results) || []).find((r) => r.key === key) || null;
}

async function readProtected(api, projectId, playerId, key) {
  const res = await api.getProtectedItems(projectId, playerId, [key]);
  return ((res && res.data && res.data.results) || []).find((r) => r.key === key) || null;
}

function isNotFound(err) {
  const status = err && (err.status || (err.response && err.response.status));
  return status === 404 || /404|not.?found/i.test(String(err && err.message));
}

// 없는 걸 지우려 하면 404 가 와요. 그건 괜찮고, 다른 오류는 그대로 올려요 (탈퇴가 반만 되지 않게 게임이 다시 시도해요).
async function ignoreMissing(promise) {
  try { await promise; } catch (err) { if (!isNotFound(err)) throw err; }
}

module.exports = async ({ params, context, logger }) => {
  if (String(params.confirm || "") !== CONFIRM) return { ok: false, error: "confirm" };

  const { projectId, playerId } = context;
  const api = new DataApi(context);

  // 1. 닉네임 자리 풀기 (지우기 전에 이름부터 알아야 해요)
  const names = new Set();
  const mine = await readCustom(api, projectId, PLAYER_NAMES_ID, "p_" + playerId);
  if (mine && mine.value) names.add(String(mine.value));
  const saved = await readProtected(api, projectId, playerId, "nickname");
  if (saved && saved.value) names.add(String(saved.value));
  for (const name of names) {
    const key = storageKey(duplicateKey(name));
    const owner = await readCustom(api, projectId, NAMES_ID, key);
    if (owner && owner.value === playerId) await ignoreMissing(api.deletePrivateCustomItem(key, projectId, NAMES_ID));
  }
  if (mine) await ignoreMissing(api.deletePrivateCustomItem("p_" + playerId, projectId, PLAYER_NAMES_ID));

  // 2. 플레이어 데이터 전부
  await ignoreMissing(api.deleteProtectedItems(projectId, playerId));
  await ignoreMissing(api.deleteItems(projectId, playerId));
  await ignoreMissing(api.deletePublicItems(projectId, playerId));

  // 3. 랭킹에서 숨기기
  await api.setPrivateCustomItem(projectId, DELETED_ID, { key: "p_" + playerId, value: Date.now() });

  logger.info("account data deleted");
  return { ok: true };
};

module.exports.params = {
  confirm: { type: "String", required: true },
};
