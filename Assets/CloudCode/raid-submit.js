// 레이드 주간 점수 올리기. 리더보드 "raid_weekly" (높은 점수 순, 최고 점수 유지, 매주 월요일 0시(한국) 초기화).
// 게임은 이번 시즌 누적 피해량을 보내요.
const { LeaderboardsApi } = require("@unity-services/leaderboards-1.1");

const LEADERBOARD_ID = "raid_weekly";
const MAX_SCORE = 1e15; // 말도 안 되게 큰 값은 막아요

module.exports = async ({ params, context, logger }) => {
  const score = Math.floor(Number(params.score));
  if (!Number.isFinite(score) || score <= 0 || score > MAX_SCORE) return { ok: false, error: "bad_score" };

  const { projectId, playerId, accessToken } = context;
  const api = new LeaderboardsApi({ accessToken });
  await api.addLeaderboardPlayerScore(projectId, LEADERBOARD_ID, playerId, { score });
  logger.info("raid score", { score, season: String(params.season || "") });
  return { ok: true };
};

module.exports.params = {
  score: { type: "Numeric", required: true },
  season: { type: "String", required: false },
};
