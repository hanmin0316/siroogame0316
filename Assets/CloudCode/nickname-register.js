// 닉네임 등록: 다시 한 번 중복을 보고, 비어 있으면 내 것으로 해요.
// 예전 닉네임이 있으면 놓아줘요 (다른 사람이 쓸 수 있게). 레이드 랭킹에 보일 이름도 여기서 저장해요.
const { DataApi } = require("@unity-services/cloud-save-1.4");

const NAMES_ID = "nicknames";              // 게임 데이터(비공개): 이름 열쇠 → 주인 playerId
const PLAYER_NAMES_ID = "player_nicknames"; // 게임 데이터(비공개): p_playerId → 닉네임 (랭킹 표시용)

function duplicateKey(name) {
  return String(name || "").normalize("NFKC").trim().toLowerCase();
}

function storageKey(dupKey) {
  return "n_" + Buffer.from(dupKey, "utf8").toString("hex");
}

function formatProblem(name) {
  if (!name) return "empty";
  if (!/^[가-힣a-zA-Z0-9]+$/.test(name)) return "bad_character";
  const hasHangul = /[가-힣]/.test(name);
  if (name.length < 2) return "too_short";
  if (name.length > (hasHangul ? 8 : 12)) return "too_long";
  return null;
}

async function readCustom(api, projectId, id, key) {
  const res = await api.getPrivateCustomItems(projectId, id, [key]);
  return ((res && res.data && res.data.results) || []).find((r) => r.key === key) || null;
}

module.exports = async ({ params, context, logger }) => {
  const name = String(params.name || "").normalize("NFKC").trim();
  const problem = formatProblem(name);
  if (problem) return { ok: false, error: problem };

  const { projectId, playerId } = context;
  const api = new DataApi(context);
  const key = storageKey(duplicateKey(name));

  const found = await readCustom(api, projectId, NAMES_ID, key);
  if (found && found.value && found.value !== playerId) return { ok: false, error: "taken" };

  try {
    // writeLock: 둘이 동시에 같은 이름을 등록하면 한 명만 성공해요
    await api.setPrivateCustomItem(projectId, NAMES_ID, { key, value: playerId, writeLock: found ? found.writeLock : undefined });
  } catch (err) {
    logger.info("nickname register conflict", { "error.message": err.message });
    return { ok: false, error: "taken" };
  }

  // 예전 닉네임 놓아주기
  const mine = await readCustom(api, projectId, PLAYER_NAMES_ID, "p_" + playerId);
  if (mine && mine.value && duplicateKey(mine.value) !== duplicateKey(name)) {
    const oldKey = storageKey(duplicateKey(mine.value));
    const old = await readCustom(api, projectId, NAMES_ID, oldKey);
    if (old && old.value === playerId) {
      await api.setPrivateCustomItem(projectId, NAMES_ID, { key: oldKey, value: "", writeLock: old.writeLock });
    }
  }
  await api.setPrivateCustomItem(projectId, PLAYER_NAMES_ID, { key: "p_" + playerId, value: name });
  await api.setProtectedItem(projectId, playerId, { key: "nickname", value: name });
  logger.info("nickname registered", { name });
  return { ok: true, name };
};

module.exports.params = {
  name: { type: "String", required: true },
  key: { type: "String", required: false },
};
