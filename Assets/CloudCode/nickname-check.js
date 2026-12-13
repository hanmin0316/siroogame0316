// 닉네임 중복확인 (게임 전체). 금지어는 게임이 먼저 검사하고, 여기서는 형식과 중복을 봐요.
// 등록은 nickname-register 가 해요 (확인과 등록 사이에 다른 사람이 가져갈 수 있어서 등록 때 한 번 더 봐요).
const { DataApi } = require("@unity-services/cloud-save-1.4");

const NAMES_ID = "nicknames"; // 게임 데이터(비공개): 이름 열쇠 → 주인 playerId

function duplicateKey(name) {
  return String(name || "").normalize("NFKC").trim().toLowerCase();
}

function storageKey(dupKey) {
  return "n_" + Buffer.from(dupKey, "utf8").toString("hex");
}

// 게임(NicknameFilter)과 같은 기본 규칙: 한글 2~8글자, 영어·숫자만이면 12글자까지, 한글·영어·숫자만
function formatProblem(name) {
  if (!name) return "empty";
  if (!/^[가-힣a-zA-Z0-9]+$/.test(name)) return "bad_character";
  const hasHangul = /[가-힣]/.test(name);
  if (name.length < 2) return "too_short";
  if (name.length > (hasHangul ? 8 : 12)) return "too_long";
  return null;
}

module.exports = async ({ params, context }) => {
  const name = String(params.name || "").normalize("NFKC").trim();
  const problem = formatProblem(name);
  if (problem) return { ok: false, error: problem };

  const { projectId, playerId } = context;
  const api = new DataApi(context);
  const key = storageKey(duplicateKey(name));
  const res = await api.getPrivateCustomItems(projectId, NAMES_ID, [key]);
  const found = ((res && res.data && res.data.results) || []).find((r) => r.key === key);
  if (found && found.value && found.value !== playerId) return { ok: false, error: "taken" };
  return { ok: true, name };
};

module.exports.params = {
  name: { type: "String", required: true },
  key: { type: "String", required: false },
};
