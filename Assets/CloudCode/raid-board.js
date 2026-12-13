// 레이드 주간 순위표: 상위 50명 + 내 순위, 닉네임을 붙여서 돌려줘요.
// previous = true 면 지난 시즌(리더보드가 초기화될 때 보관된 기록) 최종 순위예요.
const { LeaderboardsApi } = require("@unity-services/leaderboards-1.1");
const { DataApi } = require("@unity-services/cloud-save-1.4");

const LEADERBOARD_ID = "raid_weekly";
const TOP = 50;
const PLAYER_NAMES_ID = "player_nicknames"; // nickname-register 가 저장해요 (p_playerId → 닉네임)
const DELETED_ID = "deleted_players";       // account-delete 가 저장해요 (탈퇴한 플레이어는 순위표에서 숨겨요)

function results(res) {
  return (res && res.data && res.data.results) || [];
}

// customId 목록에서 p_playerId 열쇠들을 20개씩 읽어요 → { playerId: 값 }
async function readByPlayer(dataApi, projectId, customId, playerIds) {
  const found = {};
  const keys = playerIds.map((id) => "p_" + id);
  for (let i = 0; i < keys.length; i += 20) {
    const res = await dataApi.getPrivateCustomItems(projectId, customId, keys.slice(i, i + 20));
    for (const r of results(res)) found[r.key.slice(2)] = r.value;
  }
  return found;
}

async function latestArchivedVersion(api, projectId) {
  const res = await api.getLeaderboardVersions(projectId, LEADERBOARD_ID);
  const versions = results(res).filter((v) => v && v.id);
  if (versions.length === 0) return null;
  versions.sort((a, b) => String(b.end || "").localeCompare(String(a.end || "")));
  return versions[0].id;
}

module.exports = async ({ params, context, logger }) => {
  const { projectId, playerId } = context;
  // 서버 권한(serviceToken)으로 읽어요. 플레이어가 리더보드를 직접 여는 건 접근 제어로 막아서(회원번호가 보이지 않게),
  // 순위표는 이 스크립트가 닉네임·점수만 골라서 돌려줘요.
  const api = new LeaderboardsApi(context);
  const dataApi = new DataApi(context);
  const previous = !!params.previous;

  let page, me = null;
  if (previous) {
    const versionId = await latestArchivedVersion(api, projectId);
    if (!versionId) return { ok: true, total: 0, entries: [] };
    page = await api.getLeaderboardVersionScores(projectId, LEADERBOARD_ID, versionId, 0, TOP);
    try { me = (await api.getLeaderboardVersionPlayerScore(projectId, LEADERBOARD_ID, versionId, playerId)).data; } catch (e) { me = null; }
  } else {
    page = await api.getLeaderboardScores(projectId, LEADERBOARD_ID, 0, TOP);
    try { me = (await api.getLeaderboardPlayerScore(projectId, LEADERBOARD_ID, playerId)).data; } catch (e) { me = null; }
  }

  let rows = results(page).slice();
  if (me && me.playerId && !rows.some((r) => r.playerId === me.playerId)) rows.push(me);
  const deleted = await readByPlayer(dataApi, projectId, DELETED_ID, rows.map((r) => r.playerId));
  rows = rows.filter((r) => !deleted[r.playerId]);
  const names = await readByPlayer(dataApi, projectId, PLAYER_NAMES_ID, rows.map((r) => r.playerId));

  const entries = rows.map((r) => ({
    rank: (Number(r.rank) || 0) + 1, // 리더보드 순위는 0부터, 게임은 1위부터
    name: names[r.playerId] || "모험가",
    score: Math.floor(Number(r.score) || 0),
    isMe: r.playerId === playerId,
  }));
  const total = Number(page && page.data && page.data.total) || entries.length;
  return { ok: true, total, entries };
};

module.exports.params = {
  previous: { type: "Boolean", required: false },
};
