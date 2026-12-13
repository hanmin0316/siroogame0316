// 공지사항. 아래 NOTICES 를 고치고 다시 올리면(Deploy) 게임에 바로 보여요. 앱 업데이트가 필요 없어요.
//   id: 공지마다 다른 이름, date: 보여 줄 날짜, important: true 면 맨 위에 [중요] 로 보여요.
//   body 에서 줄을 바꾸려면 \n 을 써요.

// ===== 공지 목록 (여기만 고치면 돼요) =====
const NOTICES = [
  {
    id: "welcome",
    date: "2026-12-12",
    title: "시루게임에 오신 것을 환영해요!",
    body: "영웅들과 함께 몬스터를 물리치고 더 높은 스테이지에 도전해 보세요.\n궁금한 점은 설정 > 도움말, 설정 > 게임 방법에서 볼 수 있어요.",
    important: true,
  },
  {
    id: "settings-update",
    date: "2026-12-12",
    title: "설정 화면이 생겼어요",
    body: "오른쪽 위 [설정] 버튼에서 배경음·효과음 크기, 푸시 알림, 쿠폰 등록 등을 할 수 있어요.",
    important: false,
  },
];
// ===== 공지 목록 끝 =====

module.exports = async () => {
  return {
    notices: NOTICES.map((n) => ({
      id: String(n.id || ""),
      date: String(n.date || ""),
      title: String(n.title || ""),
      body: String(n.body || ""),
      important: !!n.important,
    })),
  };
};
