// 레이드 주간 순위표: 상위 50명 + 내 순위, 닉네임을 붙여서 돌려줘요.
// previous = true 면 지난 시즌(리더보드가 초기화될 때 보관된 기록) 최종 순위예요.
const { LeaderboardsApi } = require("@unity-services/leaderboards-1.1");
const { DataApi } = require("@unity-services/cloud-save-1.4");

const LEADERBOARD_ID = "raid_weekly";
const TOP = 50;
const PLAYER_NAMES_ID = "player_nicknames"; // nickname-register 가 저장해요 (p_playerId → 닉네임)

function results(res) {
  return (res && res.data && res.data.results) || [];
}

async function nicknames(dataApi, projectId, playerIds) {
  const names = {};
  const keys = playerIds.map((id) => "p_" + id);
  for (let i = 0; i < keys.length; i += 20) {
    const res = await dataApi.getPrivateCustomItems(projectId, PLAYER_NAMES_ID, keys.slice(i, i + 20));
    for (const r of results(res)) names[r.key.slice(2)] = r.value;
  }
  return names;
}

async function latestArchivedVersion(api, projectId) {
  const res = await api.getLeaderboardVersions(projectId, LEADERBOARD_ID);
  const versions = results(res).filter((v) => v && v.id);
  if (versions.length === 0) return null;
  versions.sort((a, b) => String(b.end || "").localeCompare(String(a.end || "")));
  return versions[0].id;
}

module.exports = async ({ params, context, logger }) => {
  const { projectId, playerId, accessToken } = context;
  const api = new LeaderboardsApi({ accessToken });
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

  const rows = results(page).slice();
  if (me && me.playerId && !rows.some((r) => r.playerId === me.playerId)) rows.push(me);
  const names = await nicknames(dataApi, projectId, rows.map((r) => r.playerId));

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
