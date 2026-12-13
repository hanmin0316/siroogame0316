# 게임 서버 연결하기 (Unity Gaming Services)

저장, 소환(뽑기), 레이드 랭킹, 닉네임 중복확인, 쿠폰, 공지를 서버로 옮기는 준비가 끝나 있어요.
지금은 `local`(서버 없음) 으로 돌아가고, 아래 순서대로 하면 서버로 바뀌어요. **코드는 고치지 않아도 돼요.**

## 무엇이 서버로 가나요

| 기능 | 지금 (local) | 서버 (ugs) | 서버 스크립트 |
|---|---|---|---|
| 저장 | 폰에만 | 폰 + 서버 백업 (1분마다, 앱을 내릴 때) | `save-put` |
| 소환 | 폰에서 확률 굴림 | **서버가 확률을 굴리고** 천장·누적 횟수·최근 300번 기록을 서버에 보관 | `gacha-summon` |
| 레이드 랭킹 | 가상 경쟁자 | 진짜 플레이어 주간 순위 (상위 50명 + 내 순위) | `raid-submit`, `raid-board` |
| 닉네임 | 이 폰 안에서만 중복확인 | 게임 전체에서 중복확인, 이름 바꾸면 예전 이름은 풀림 | `nickname-check`, `nickname-register` |
| 쿠폰 | 게임 파일 안 목록 (앱을 뜯으면 보임) | 서버에만 목록, 계정마다 1번 | `coupon-redeem` |
| 공지 | 게임 파일 | 서버에서 받아요 (앱 업데이트 없이 바꿔요) | `notices-get` |
| 서버 시각 | 구글 등 사이트 시각 | 게임 서버 시각 | `server-time` |

서버에 연결이 안 되면: 공지는 게임 파일로 보여 주고, 소환·쿠폰·닉네임은 "인터넷 연결을 확인해 주세요" 같은 안내가 나와요.
소환은 서버 결과를 받은 **뒤에** 다이아를 빼서, 연결이 끊겨도 다이아가 사라지지 않아요.

## 처음 한 번 설정하기 (약 20분)

### 1. 유니티 프로젝트를 서버 프로젝트에 연결
1. 유니티 에디터 위 메뉴 **Edit > Project Settings > Services** 를 열어요.
2. 유니티 계정으로 로그인하고 **Create project ID** (또는 이미 있으면 고르기) 를 눌러요.
3. 연결되면 [Unity Cloud 대시보드](https://cloud.unity.com) 에서 이 프로젝트의 **Project ID** 를 복사해 둬요.
   (대시보드 > 프로젝트 > Settings > Project details)

### 2. 패키지 설치 (서버 스크립트를 올릴 때만 필요해요)
1. **Window > Package Manager** → 왼쪽 위 **Unity Registry** → **Cloud Code** 검색 → **Install**.
   (Deployment 패키지도 같이 깔려요)

### 3. 대시보드에서 켜야 할 것
[Unity Cloud 대시보드](https://cloud.unity.com) → 이 프로젝트 → **Products** 에서:
1. **Authentication** → 켜기 → Identity providers 에서 **Anonymous** 가 켜져 있는지 확인.
2. **Cloud Save** 켜기 (설정할 건 없어요).
3. **Cloud Code** 켜기.
4. **Leaderboards** → **Create leaderboard**:
   - ID: `raid_weekly` (꼭 이 이름)
   - Sort order: **High to low** (높은 점수가 1위)
   - Update type: **Keep best score**
   - Reset: **켜기**, 매주 **월요일 0시 (한국 시간)** = UTC 일요일 15:00, cron 으로는 `0 15 * * 0`
   - **Archive (지난 기록 보관)**: 켜기 → 지난 시즌 보상 순위를 여기서 읽어요.

### 4. 서버 스크립트 올리기
1. **Window > Deployment** 를 열어요.
2. `Assets/CloudCode` 안의 스크립트 9개가 보여요. 전부 체크하고 **Deploy Selected** (또는 Deploy All).
3. 대시보드 **Cloud Code > Scripts** 에 9개가 생겼으면 성공이에요.

### 5. 게임을 서버 모드로 바꾸기
`Assets/Resources/Settings/backend.json` 을 열어서:
```json
{
  "mode": "ugs",
  "projectId": "여기에-1번에서-복사한-Project-ID",
  "environment": "production"
}
```
저장하고 Play 를 누르면 콘솔에 `[Backend] Unity Gaming Services 서버를 써요` 가 나와요.
다시 서버 없이 하려면 `mode` 를 `local` 로 바꾸면 돼요.

## 바꾸고 싶을 때

- **공지 고치기**: `Assets/CloudCode/notices-get.js` 의 `NOTICES` 목록을 고치고 Deployment 에서 `notices-get` 만 다시 Deploy.
- **쿠폰 만들기**: `Assets/CloudCode/coupon-redeem.js` 의 `COUPONS` 에 한 줄 추가하고 `coupon-redeem` 다시 Deploy.
  (예: `{ code: "SIROO777", gold: 5000, diamonds: 50, start: "2027-01-01", end: "2027-01-31" },`)
- **소환 확률·아이템을 바꿨을 때**: 유니티 메뉴 **IdleGacha > 서버 > 소환표를 서버 스크립트에 넣기** → `gacha-summon` 다시 Deploy.
  이걸 안 하면 서버는 예전 확률로 뽑아요. (게임 화면의 확률 공개표는 게임 설정 기준이라 둘이 꼭 같아야 해요)
- **테스트로 새 계정 만들기**: **IdleGacha > 서버 > 이 기기 서버 계정 잊기 (테스트)**.

## 서버 스크립트 테스트

컴퓨터에 Node.js 가 있으면 진짜 서버 없이 스크립트 로직을 확인할 수 있어요:
```
node Server/tests/run-tests.js
```
쿠폰 1번만, 닉네임 중복, 소환 천장 300회, 10회 상급 확정, 확률 분포, 랭킹 순위·지난 시즌을 검사해요.

## 아직 안 된 것 (다음 단계)

- **기기를 바꿔도 이어 하기**: 지금은 익명 로그인이라 앱을 지우면 새 계정이 돼요. 구글 플레이 / 애플 로그인을 붙이면 서버 저장에서 불러올 수 있어요.
- **재화(다이아·골드)를 서버가 관리**: 지금은 다이아가 폰 저장 값이라, 폰 저장을 조작하면 다이아를 늘릴 수 있어요.
  소환 확률·천장은 서버가 정하지만 다이아 차감까지 서버로 옮겨야 완전히 막혀요.
- **레이드 점수·랭킹 보상 검증**: 점수는 게임이 보낸 값을 믿고, 보상도 게임이 줘요. 서버가 전투 결과를 검증하는 건 다음 단계예요.
- **닉네임 금지어를 서버에서도 검사**: 지금 서버는 글자 수·글자 종류만 다시 봐요 (금지어는 게임이 검사).
- 결제(상점 유료 상품)는 아직 서버와 연결 안 돼 있어요.

## 비용

Unity Gaming Services 는 작은 게임은 무료 구간 안에서 시작할 수 있어요. 사용량이 늘면 대시보드에서 사용량과 요금을 확인할 수 있어요
([요금 안내](https://unity.com/products/gaming-services/pricing)).
