# 스킬 픽셀 이펙트 (pixelfx)

[pixelfx](https://github.com/patch-gg/pixelfx) (MIT, 커밋 `5294518`)의 픽셀아트 이펙트 48종을 스프라이트 시트로 뽑아
64종 스킬에 덧입혔어요. 원래 코드 이펙트(`SkillEffects64`)는 그대로 있고, 그 위에 한두 개가 더 터져요.
라이선스: `LICENSE-pixelfx.txt`, `NOTICE-pixelfx.md` (폰트는 안 가져왔어요).

## 바꾸는 곳
- **어떤 스킬에 어떤 이펙트**: `Assets/Scripts/Battle/PixelFxSkills.cs` 의 `Table`.
  - `Cast(...)` = 시전하자마자, `Hit(...)` = 맞는 순간. 자리(`At.Caster`, `At.Target`, `At.Party` …), 크기, 지연, 반복 시간을 정해요.
- **이펙트 목록·길이·색**: `effects.json` (`maxTime` 으로 긴 이펙트 자르기, `palette` 로 색 바꾸기, `fps`).
- **재생기**: `Assets/Scripts/Battle/PixelFx.cs` (1픽셀 = 1/24칸, 점 필터, 끝에서 흐려지기).
- **가져오기 설정**: `Assets/Scripts/Editor/PixelFxImportSettings.cs` (크기 그대로, 점 필터, 고화질 압축).

## 시트 다시 뽑기
```
git clone https://github.com/patch-gg/pixelfx ../pixelfx && (cd ../pixelfx && npm i)
node Art_Source/PixelFx/export_pixelfx.mjs ../pixelfx            # 전부
node Art_Source/PixelFx/export_pixelfx.mjs ../pixelfx meteor     # 하나만
```
결과는 `Assets/Resources/Fx/PixelFx/<이름>.png + .json`.

## 뺀 것
pixelfx 기본 캐릭터 몸을 같이 그리는 이펙트(분노·가속·감전·중독·치유·부활·순간이동 사라짐 등)와
영어 글자가 나오는 이펙트(LEVEL UP!, 스캐너 %)는 우리 캐릭터 위에 회색 인형이 겹쳐 보여서 안 썼어요.
