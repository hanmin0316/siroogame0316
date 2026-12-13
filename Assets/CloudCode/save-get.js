// 서버에 백업된 진행 상황 받기. 구글·애플 계정으로 다른 기기에서 들어왔을 때 이어 하기에 써요.
const { DataApi } = require("@unity-services/cloud-save-1.4");

module.exports = async ({ context }) => {
  const { projectId, playerId } = context;
  const api = new DataApi(context);
  const res = await api.getProtectedItems(projectId, playerId, ["save"]);
  const found = ((res && res.data && res.data.results) || []).find((r) => r.key === "save");
  if (!found || typeof found.value !== "string" || found.value.length === 0) return { exists: false, json: "" };
  return { exists: true, json: found.value };
};
