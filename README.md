# 무기 강화 방치형 RPG (프로토타입)

무기 강화 가챠 + 방치형 수집 RPG의 **기본 사냥(스테이지)** 프로토타입입니다.
그림 에셋 없이 네모(영웅)와 동그라미(몬스터)로 돌아가며, 유료 에셋은 쓰지 않았어요.

## 지금 되는 것

- 주인공(기사) + 동료 3명(궁수, 마법사, 성직자)이 **자동으로 이동하고 공격**해요. 성직자는 다친 아군을 회복해요.
- 스테이지마다 일반 웨이브 3번 → **보스** 1번. 이기면 다음 스테이지(1-1 → 1-2 …), 지면 같은 스테이지를 다시 도전해요.
- 몬스터를 잡으면 **골드**가 쌓여요.
- 골드로 **무기 강화**를 할 수 있어요. 강화할수록 파티 전체 공격력과 체력이 올라가요. 단계가 오를수록 비용이 늘고 성공 확률이 떨어져요(실패하면 골드만 사라짐).
- 게임을 껐다 켜면 **방치 보상**(최대 8시간)을 받아요.
- **요일 던전**(월~금): 요일마다 다른 던전이 열리고 다른 성장 재료를 줘요. 하루 3번 들어갈 수 있고 자정에 초기화돼요.
  - 월 경험치 동굴(영웅 경험치 물약) · 화 강철 광산(무기 강화석) · 수 영혼의 숲(영웅 성급 재료) · 목 대장간 유적(무기 돌파 재료) · 금 지혜의 탑(스킬북)
  - 전투는 사냥과 똑같이 자동이에요. 일반 웨이브 2번 → 보스. 이기면 재료를 받고 입장 횟수 1회 사용, 지면 횟수는 그대로예요.
  - 단계(난이도)는 기본 사냥 최고 스테이지 10개마다 하나씩 열려요. 높은 단계일수록 몬스터가 세고 보상이 많아요.
  - 한 번 깬 단계는 **소탕**으로 전투 없이 바로 보상을 받을 수 있어요 (입장 횟수 1회 사용).
  - 던전 중에 **사냥** 탭을 누르면 포기하고 사냥으로 돌아가요 (횟수 안 씀).
  - 모은 재료는 아직 쓰는 곳이 없어요. 영웅 레벨업·무기 강화 등에 붙일 예정이에요.
- **주말 던전**(토·일): 토요일은 **수정 보물고(다이아)**, 일요일은 **황금 금고(골드)** 가 열려요. 요일 던전과 똑같이 하루 3번(요일 던전과 따로 셈), 단계·소탕이 있어요.
  - 다이아는 유료 다이아 가치를 지키려고 **한 주에 소환 5회분(1,500개)** 까지만 받아요. 창 위쪽에 "이번 주 다이아 n / 1500" 으로 보여 주고, 월요일에 초기화돼요.
  - 골드 보상은 단계가 높을수록, 그 단계의 스테이지 골드 배율만큼 커져요.
- 아래쪽 탭의 레이드는 아직 "준비 중"이에요.
- 진행 상황은 자동 저장돼요.

## 실행 방법 (처음 하시는 분용)

1. **Unity Hub**와 **Unity 6 (LTS)** 를 설치해요. 설치할 때 *Android Build Support* 도 체크해 두면 나중에 폰에 올릴 때 편해요.
2. 이 저장소를 내려받아요. GitHub 페이지에서 초록색 **Code → Download ZIP** 을 누르고 압축을 풀면 돼요.
3. Unity Hub → **Projects** → 오른쪽 위 **Add ▾ → Add project from disk** → 압축 푼 폴더(`Assets`, `Packages` 폴더가 보이는 곳)를 선택해요.
4. 목록에 생긴 프로젝트를 눌러요. 에디터 버전을 물어보면 설치한 **Unity 6** 를 고르면 돼요. 처음 열 때는 몇 분 걸려요.
5. 에디터가 열리면 위쪽 가운데 **▶ (Play)** 버튼을 눌러요. 끝! 씬에 따로 뭘 놓을 필요가 없어요.

### 화면을 폰처럼 보기
**Game** 탭 왼쪽 위의 해상도 메뉴(보통 *Free Aspect*)에서 **+** 를 눌러 `1080 x 1920` 을 추가하고 선택하세요.

### 숫자 바꿔 보기 (밸런스 조절)
1. 위쪽 메뉴 **IdleGacha → 기본 데이터 에셋 만들기** 를 눌러요.
2. `Assets/Resources/GameConfig` 와 `Assets/Resources/Data` 폴더에 데이터 파일이 생겨요.
   요일 던전 데이터는 `Assets/Resources/Data/DailyDungeons` 폴더에 따로 생겨요. `DailyDungeonTable` 에서 하루 입장 횟수, 단계 간격을 바꾸고,
   각 `Dungeon_...` 파일에서 보상 개수와 몬스터 세기를 바꿀 수 있어요. 주말에 시험해 보려면 `DailyDungeonTable` 의 **Open All Days For Testing** 을 켜세요.
   주말 던전 데이터는 `Assets/Resources/Data/WeekendDungeons` 에 생겨요. `WeekendDungeonTable` 에서 하루 입장 횟수, 소환 1회 다이아(Diamonds Per Summon), 주간 한도(Weekly Diamond Cap Summons)를 바꿀 수 있어요.
3. 파일을 클릭하면 오른쪽 **Inspector** 에서 영웅 체력/공격력, 몬스터 능력치, 강화 비용과 확률, 스테이지 성장률을 바꿀 수 있어요. Play 를 다시 누르면 적용돼요.

처음부터 다시 하고 싶으면 **IdleGacha → 저장 데이터 초기화** 를 누르세요.

### 평일에 주말 던전 시험해 보기 (테스트 요일)
1. 위쪽 메뉴 **IdleGacha → 테스트 요일 → 토요일 (다이아 던전)** 또는 **일요일 (골드 던전)** 을 눌러요. Play 중에 눌러도 바로 바뀌어요.
2. ▶ Play → 아래 **주말 던전** 탭을 누르면 그 요일 던전에 들어갈 수 있어요. 창에 "[테스트] 오늘을 토요일로 보고 있어요" 가 보여요.
3. 입장 횟수를 다 썼으면 **IdleGacha → 테스트: 던전 입장 횟수·다이아 한도 되돌리기** 로 다시 채울 수 있어요 (Play 중에만).
4. 다 끝나면 꼭 **IdleGacha → 테스트 요일 → 실제 날짜로** 를 눌러 주세요.
   테스트 요일은 에디터와 개발용 빌드에서만 먹히고, 정식 빌드에서는 무시돼요.

### 한글이 네모(□)로 나올 때
프로토타입은 컴퓨터에 깔린 한글 폰트(맑은 고딕, Apple SD Gothic Neo 등)를 빌려 써요. 깨져 보이면 알려 주세요. 무료 한글 폰트(Noto Sans KR 등)를 넣어서 고칠 수 있어요.

### 폰에서 돌려 보기 (선택)
1. 빈 씬을 **File → Save As** 로 `Assets/Scenes/Main.unity` 에 저장해요.
2. **File → Build Profiles** 에서 Android 를 고르고 *Switch Platform*, **Open Scene List** 에서 *Add Open Scenes* 를 눌러요.
3. *Player Settings → Resolution and Presentation → Default Orientation* 을 **Portrait** 로 바꾸고 **Build** 해요.

## 코드 구조

```
Assets/Scripts
├─ Core      GameManager(재화·강화·스테이지·저장·방치보상), DailyDungeonManager / WeekendDungeonManager(던전 입장 횟수·보상·다이아 한도), GameClock(오늘 요일·테스트 요일), Bootstrap, SaveSystem, 도형/폰트 도우미
├─ Data      ScriptableObject 데이터: HeroData, MonsterData, StageTable, WeaponData, DailyDungeonData/Table, WeekendDungeonData/Table, GameConfig, DefaultData(기본값)
├─ Content   IBattleContent(컨텐츠 규칙 인터페이스), StageContent(기본 사냥), DailyDungeonContent(요일 던전), WeekendDungeonContent(주말 던전)
├─ Battle    BattleManager(웨이브 진행), Unit(자동 이동·공격·회복), Projectile, DamagePopup
├─ UI        UIManager(화면 전체), DailyDungeonPopup(요일 던전 창), WeekendDungeonPopup(주말 던전 창), UIFactory(코드로 UI 만들기)
└─ Editor    IdleGacha 메뉴(기본 데이터 만들기, 저장 초기화, 테스트 요일)
```

### 다음 컨텐츠를 붙이는 방법
레이드는 요일·주말 던전(`DailyDungeonContent`, `WeekendDungeonContent`)처럼 `IBattleContent` 를 구현한 클래스를 하나씩 만들어
`Battle.StartContent(new 요일던전Content(...))` 처럼 넘기면 같은 자동 전투 위에서 돌아가요.
무기/영웅 가챠는 `WeaponData`, `HeroData` 목록에서 뽑는 방식으로 추가할 예정이에요.
