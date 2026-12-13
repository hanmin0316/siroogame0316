# 게임 서버 연결하기 (Unity Gaming Services)

저장, 소환(뽑기), 레이드 랭킹, 닉네임 중복확인, 쿠폰, 공지를 서버로 옮기는 준비가 끝나 있어요.
지금은 `local`(서버 없음) 으로 돌아가고, 아래 순서대로 하면 서버로 바뀌어요. **코드는 고치지 않아도 돼요.**

## 무엇이 서버로 가나요

| 기능 | 지금 (local) | 서버 (ugs) | 서버 스크립트 |
|---|---|---|---|
| 저장 | 폰에만 | 폰 + 서버 백업 (1분마다, 앱을 내릴 때). 구글·애플 계정으로 다른 기기에서 이어 하기 | `save-put`, `save-get` |
| **다이아** | 폰 저장 값 | **서버 지갑이 잔액을 정해요.** 저장 파일을 고치거나 복사해도 다음 확인 때 서버 잔액으로 돌아가요 | `wallet` |
| 소환 | 폰에서 확률 굴림 | **서버가 확률을 굴리고 다이아를 빼요.** 천장·누적 횟수·최근 300번 기록을 서버에 보관 | `gacha-summon` |
| 레이드 랭킹 | 가상 경쟁자 | 진짜 플레이어 주간 순위 (상위 50명 + 내 순위) | `raid-submit`, `raid-board` |
| 닉네임 | 이 폰 안에서만 중복확인 | 게임 전체에서 중복확인, 이름 바꾸면 예전 이름은 풀림 | `nickname-check`, `nickname-register` |
| 쿠폰 | 게임 파일 안 목록 (앱을 뜯으면 보임) | 서버에만 목록, 계정마다 1번, 다이아는 서버 지갑으로 | `coupon-redeem` |
| 공지 | 게임 파일 | 서버에서 받아요 (앱 업데이트 없이 바꿔요) | `notices-get` |
| 서버 시각 | 구글 등 사이트 시각 | 게임 서버 시각 | `server-time` |

서버에 연결이 안 되면: 공지는 게임 파일로 보여 주고, 소환·쿠폰·닉네임·다이아 쓰기는 "인터넷 연결을 확인해 주세요" 같은 안내가 나와요.

### 다이아를 복사하지 못하게 하는 방법
- **잔액은 서버 지갑에만** 있어요 (Cloud Save 보호 데이터라 플레이어가 직접 못 고쳐요). 폰 저장의 다이아는 화면에 보여 주는 값이에요.
- **쓰기** (소환, 다이아 상점, 의상 열기): 서버가 가격·하루 구매 횟수를 서버 표로 확인하고 빼요. 인터넷이 없으면 쓸 수 없어요.
- **받기** (퀘스트, 출석, 주말 던전, 레이드 단계 보상): 화면에는 바로 더하고 서버에 보내요. 서버는 **기간마다 받을 수 있는 최대치**를 넘으면 그만큼은 주지 않아요.
  | 받는 곳 | 서버 한도 (기본값) |
  |---|---|
  | 일일 / 주간 / 월간 퀘스트 | 하루 20 / 주 100 / 달 200 |
  | 출석 | 하루 300 (출석부에서 가장 큰 칸, 28일째) |
  | 주말 던전 | 주 250 |
  | 레이드 단계 보상 | 주 200 (입장 2번 x 최고 단계 100) |
  인터넷이 없을 때 받은 다이아는 저장해 뒀다가 연결되면 보내요. 같은 요청을 두 번 보내도 한 번만 받아요.
- **레이드 순위 보상**: 서버가 리더보드에서 내 순위를 직접 계산해서 주고, 시즌마다 한 번만 받아요.
- **쿠폰**: 서버가 지갑에 바로 넣어요.
- **동시에 두 번 누르기**: 지갑에 잠금(writeLock)이 있어서 동시에 온 요청 중 하나만 성공해요.
- **현금 패키지**: 진짜 결제 확인(영수증 검사)을 붙이기 전이라, 서버 모드에서는 **테스트 환경**(production 이 아닌 환경)에서만 다이아가 들어와요.
- **에디터 테스트 메뉴 (다이아 +1000 등)**: 서버 모드에서는 테스트 환경에서만 들어와요.
- 지갑이 처음 생길 때 폰에 있던 다이아는 **3,000개까지만** 옮겨 와요 (`wallet.js` 의 `IMPORT_MAX`).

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
2. `Assets/CloudCode` 안의 스크립트 12개와 접근 제어 파일 `project-access.ac` 가 보여요. 전부 체크하고 **Deploy Selected** (또는 Deploy All).
   (접근 제어 파일이 목록에 안 보이면 Package Manager 에서 **Services Tooling** 패키지를 설치해요.)
3. 대시보드 **Cloud Code > Scripts** 에 12개가 생기고, **Access Control** 에 규칙 2개(`deny-player-cloud-save-write`, `deny-player-leaderboards-access`)가 생겼으면 성공이에요.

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
- **소환 확률·아이템, 다이아 보상·가격을 바꿨을 때**: 유니티 메뉴 **IdleGacha > 서버 > 소환표·경제표를 서버 스크립트에 넣기** → 바뀐 `gacha-summon`, `wallet` 다시 Deploy.
  이걸 안 하면 서버는 예전 숫자를 써요. (게임 화면의 확률 공개표는 게임 설정 기준이라 둘이 꼭 같아야 해요)
- **테스트로 새 계정 만들기**: **IdleGacha > 서버 > 이 기기 서버 계정 잊기 (테스트)**.

## 구글·애플 계정 연동 (설정 > 계정 연동)

처음엔 모두 **게스트(익명) 계정**이에요. 설정 > **계정 연동** 에서 구글(안드로이드)·애플(아이폰) 계정을 붙이면,
앱을 지우거나 기기를 바꿔도 같은 계정으로 들어와 **서버에 백업된 진행과 다이아를 그대로** 이어 해요.
이미 다른 기기에서 그 구글·애플 계정을 쓰고 있었으면 "그 진행을 불러올까요?" 를 물어보고, 불러오면 게임이 다시 시작돼요.

폰의 로그인 창을 띄우려면 무료 플러그인과 스토어 설정이 필요해요. 그 전에는 버튼이 회색 "준비 중" 이고 게임은 정상이에요.

### 구글 (안드로이드)
1. [Google Play Games 플러그인](https://github.com/playgameservices/play-games-plugin-for-unity) 의 `current-build` 에서 `.unitypackage` 를 받아 유니티에 넣어요.
2. Google Play Console → 게임 → **Play 게임즈 서비스 > 설정** 에서 사용자 인증 정보를 만들어요 (Android 용 1개 + **웹 애플리케이션(게임 서버)용 1개**).
3. 유니티 메뉴 **Window > Google Play Games > Setup > Android setup** 에 Play Console 의 리소스(XML)와 **웹 클라이언트 ID** 를 넣어요.
4. Unity Cloud 대시보드 → **Authentication > Identity providers > Add > Google Play Games** 에 웹 클라이언트 ID 와 **클라이언트 보안 비밀번호(secret)** 를 넣어요.
5. 유니티 **Edit > Project Settings > Player > Android > Scripting Define Symbols** 에 `IDLEGACHA_GPGS` 를 추가해요.

### 애플 (아이폰)
1. [Sign in with Apple 플러그인](https://github.com/lupidan/apple-signin-unity) 을 Package Manager 의 **Add package from git URL** 로 넣어요
   (`https://github.com/lupidan/apple-signin-unity.git?path=Source`).
2. 애플 개발자 사이트에서 앱 ID 에 **Sign in with Apple** 기능을 켜요. Xcode 프로젝트에도 같은 기능이 켜져야 해요 (플러그인 안내의 빌드 후 처리 참고).
3. Unity Cloud 대시보드 → **Authentication > Identity providers > Add > Sign in with Apple** 에 앱의 **번들 ID** 를 넣어요.
4. **Player > iOS > Scripting Define Symbols** 에 `IDLEGACHA_APPLE_SIGNIN` 을 추가해요.

## 서버 스크립트 테스트

컴퓨터에 Node.js 가 있으면 진짜 서버 없이 스크립트 로직을 확인할 수 있어요:
```
node Server/tests/run-tests.js
```
쿠폰 1번만, 닉네임 중복, 소환 천장 300회, 10회 상급 확정, 확률 분포, 랭킹 순위·지난 시즌,
다이아 지갑(처음 가져오기 한도, 기간 한도, 같은 요청 두 번, 동시 요청, 상점·의상 가격, 레이드 순위 보상)을 검사해요.

## 아직 안 된 것 (다음 단계)

- **진짜 결제(인앱 결제) + 영수증 검사**: 현금 패키지 다이아는 영수증을 서버가 확인해야 production 에서 줄 수 있어요.
- **골드·재료는 아직 폰 저장 값**이에요 (다이아만 서버). 골드는 방치형이라 계속 생겨서 다음 단계에서 다뤄요.
- **받기 한도는 "기간마다 최대치"** 예요. 저장을 조작해도 정상 플레이로 받을 수 있는 양보다 더 받을 수는 없지만,
  퀘스트를 안 깨고 보상만 받는 것(최대치 안에서)은 서버가 전투·퀘스트 진행까지 검증해야 막혀요.
- **레이드 점수 검증**: 점수는 게임이 보낸 값을 믿어요 (순위 보상은 서버가 리더보드 순위로 계산).
- **닉네임 금지어를 서버에서도 검사**: 지금 서버는 글자 수·글자 종류만 다시 봐요 (금지어는 게임이 검사).
- 결제(상점 유료 상품)는 아직 서버와 연결 안 돼 있어요.
- **계정 삭제 주소 확인**: 서버 로그인 계정 삭제(`DELETE https://player-auth.services.api.unity.com/v1/users/{PID}`)는 진짜 서버에서 한 번 시험해 봐야 해요. 대시보드 Player Management 에서 그 플레이어가 사라졌는지 확인해 주세요.

## 누가 어떤 데이터에 접근할 수 있나요 (회원번호 PID 기준)

모든 서버 데이터는 플레이어마다 **회원번호(PID, UGS 플레이어 id)** 로 나뉘어요. 설정 > 계정에서 이 번호를 보고 복사할 수 있어요.

| 누가 | 할 수 있는 것 | 막는 방법 |
|---|---|---|
| 로그인 안 한 사람 | 아무것도 못 해요 | 모든 서버 주소(Cloud Code, Cloud Save, 리더보드)가 로그인 토큰을 요구해요. 첫 실행 동의 전에는 게임이 계정을 만들지도 않아요 |
| 다른 플레이어 | 내 저장·지갑·소환 기록을 **못 읽고 못 써요** | 서버 스크립트는 다른 사람 id 를 받지 않고, 로그인 토큰의 id(`context.playerId`)만 써요 (`run-tests.js` 가 모든 스크립트를 검사해요). Cloud Save 는 클라이언트에서 본인 데이터만 열어 줘요 |
| 다른 플레이어 | 레이드 순위표의 **닉네임·점수만** 봐요 | 순위표는 `raid-board` 스크립트가 닉네임·점수만 골라 줘요. 리더보드를 직접 열면 회원번호가 보여서, 플레이어의 리더보드 직접 접근은 막았어요 |
| 본인 | 내 저장·지갑을 **읽기만** 해요 | 중요한 데이터는 "보호" 데이터라 서버 스크립트만 써요. 접근 제어(`project-access.ac`)로 Cloud Save 에 플레이어가 직접 쓰는 것과 리더보드 직접 접근도 막아요 (예전엔 리더보드에 직접 점수를 올릴 수 있었어요) |
| 운영자(관리자) | 대시보드에서 모든 데이터 | Unity 대시보드 계정은 2단계 인증을 켜 두세요. 다이아 지급 같은 테스트 기능(`dev`, 결제 다이아)은 **production 환경에서는 0개** 가 들어가요 |

## 계정 탈퇴 (설정 > 계정 > 계정 탈퇴)

1. 게임이 새 서버 요청을 막고, 보내 둔 요청이 끝나길 기다려요 (지운 뒤에 저장이 다시 올라가지 않게).
2. `account-delete` 스크립트: 내 보호 데이터 전부(저장, 지갑, 소환 기록, 닉네임) + 닉네임 자리 + 랭킹 표시 이름을 지우고, 순위표에서 숨겨요.
3. 서버 로그인 계정을 지워요 (`DELETE /v1/users/{PID}`).
4. 기기의 저장·로그인 정보·동의 기록을 지우고 처음(동의 화면)부터 다시 시작해요.

리더보드 점수는 스크립트로 지울 수 없어서 `deleted_players` 표시로 순위표에서 숨기고, 매주 초기화 때 사라져요.
Google Play 는 앱 밖에서도 삭제를 요청할 수 있는 웹 주소를 요구해요 → `docs/legal/account-deletion.html` 을 올린 주소를 Play Console 데이터 보안 양식에 적어요.

## 비용

Unity Gaming Services 는 작은 게임은 무료 구간 안에서 시작할 수 있어요. 사용량이 늘면 대시보드에서 사용량과 요금을 확인할 수 있어요
([요금 안내](https://unity.com/products/gaming-services/pricing)).
