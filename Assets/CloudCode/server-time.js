// 서버 시각 (폰 시계 조작 방지). 게임이 로그인하자마자 불러요.
module.exports = async () => {
  return { utcMs: Date.now() };
};
