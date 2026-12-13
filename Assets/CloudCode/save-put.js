// 진행 상황 서버 백업. 게임이 1분에 한 번, 앱을 내릴 때 올려요.
// 플레이어 "보호" 데이터라서 플레이어가 직접 고칠 수 없고, 이 스크립트로만 써져요.
const { DataApi } = require("@unity-services/cloud-save-1.4");

const MAX_BYTES = 900 * 1024;

module.exports = async ({ params, context, logger }) => {
  const json = String(params.json || "");
  if (json.length === 0) return { ok: false, error: "empty" };
  if (Buffer.byteLength(json, "utf8") > MAX_BYTES) return { ok: false, error: "too_big" };
  try { JSON.parse(json); } catch (e) { return { ok: false, error: "bad_json" }; }

  const { projectId, playerId } = context;
  const api = new DataApi(context);
  await api.setProtectedItemBatch(projectId, playerId, {
    data: [
      { key: "save", value: json },
      { key: "save_meta", value: { serverSavedAt: Date.now(), clientSavedAtTicks: Number(params.savedAtTicks) || 0 } },
    ],
  });
  return { ok: true, serverSavedAt: Date.now() };
};

module.exports.params = {
  json: { type: "String", required: true },
  savedAtTicks: { type: "Numeric", required: false },
};
