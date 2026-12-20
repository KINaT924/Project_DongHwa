# 동화(同化) 스토리형 로그라이크 액션 게임 인수인계서

**2단계 전 보완 · 방향별 자세, 오두막 회상, 늑대 무리 · 2026-12-20 · Unity 6000.3.8f1 · PC · 3/4 탑뷰 픽셀 아트**

[노을 숲 실행 안내](RedHood/Phase1.md) · [진행 기획](Story_Dungeon.md) · [전투 설계](Combat_Design.md) · [아트 기준](Art_Concept.md) · [작업표](Combat_Roadmap.md)

## 먼저 할 일

**[다음 세션은 2단계 빨간 망토 첫 전투 검수](Combat_Roadmap.md#다음-세션-체크리스트)**다. 기존 R은 바구니 투척이다. 첫 전투에서 대검과 패링을 확인하고, 주력 기술을 정할 때 사용자에게 직접 확인한다.

[정상 재생 21.9초](RedHood/CottageFull.mp4) · [회상 중 스킵 8.9초](RedHood/CottageSkip.mp4) · [은발 빨간 망토](RedHood/CottageResistance.png) · [검을 집어 드는 주인공](RedHood/CottageDraw.png)

- [북쪽 뒷모습](RedHood/DirectionNorth.png) · [두 형태의 32방향 보행](RedHood/DirectionWalk.mp4) · [지휘관 소집과 돌격](RedHood/PackRally.mp4) · [계급별 시트 비교](RedHood/DirectionLineup.png)
- [최신 Run 화면](RubyReady.png) · [피격·쿨다운](RubyCooldown.png) · [숲 잠입과 추격](RedHood/DuskHunt.mp4) · [단검 연계](MotionLab/KnifePower.gif)
- Run을 열면 플레이 전에도 숲과 HUD가 보인다. **HUD → Forest UI**에서 속삭임과 거리, **HpBar**에서 체력바, **Skill R**에서 참격 표시를 편집한다. 숲과 카메라는 [실행 안내](RedHood/Phase1.md)를 따른다.
- 황혼 숲과 HUD가 포함된 `0af4d51` 위에 0단계 안정화, 1단계 연출과 2단계 전 보완을 적용했다. [변경 요약](Change_Summary.md)에 이번 수정과 이전 커밋 내역을 구분했다.

## 1. 이 게임이 주려는 경험

재능을 찾으러 던전에 들어간 모험가는 동화 속 인물의 힘에 ‘동화(同化)’하는 능력을 발견한다. 정해진 순서로 동화의 비극을 마주한다. 기억을 찾는 길과 동화한 뒤 보스에게 가는 길은 판마다 달라질 수 있다.

| 설계 의도 | 제작할 때 지킬 기준 | 플레이 검증 질문 |
|---|---|---|
| 동화마다 다른 공간을 탐험한다 | 발판·문·방·적에게 공통 소재를 쓰되 전투 바닥의 장식은 줄인다. | 이름을 숨겨도 지금 어느 동화인지 알 수 있는가? |
| 공격과 회피 타이밍을 직접 읽는다 | 단검, 적의 준비 동작, 발밑을 동시에 볼 수 있어야 한다. 효과는 접촉 순간을 강조한다. | 소리를 꺼도 공격을 피하고 반격할 수 있는가? |
| 변신으로 전투 선택지가 달라진다 | 의상·소품·동작·스킬이 함께 바뀐다. 체력과 발밑 위치는 유지한다. | 동화 직후 새 능력을 알아볼 수 있는가? |
| 매번 다른 길을 고른다 | 숲의 단서를 읽고 갈림길에서 이동 경로를 정한다. | 짧은 보스 경로와 보상을 찾는 우회로 중 선택할 이유가 있는가? |

### 빨간 망토의 진실

[첫 장 상세 기획](Story_Dungeon.md) — 구조 요청 추적 → 오두막 자동 진입 연출과 마지막 저항 회상 → 동화 → 무언의 문 통과(필수) → 늑대 왕 처치 → 온전한 힘 전수와 의식 속 잠. 오두막 입장부터 문을 향해 걷기 직전까지 스킵할 수 있다.

### 결정된 방향과 열려 있는 결정

- **유지** — 기존 주인공을 기준으로 한 아트, 전원 여성형 동화 캐릭터, 헨젤·그레텔 자매, 공격 때만 보이는 단검, 기존 회피.
- **1주차 확정 기준** — 주인공이 동화의 힘을 빌려 의상을 바꾼다. 얼굴·머리·체형은 유지한다. 기본과 변신 모두 100%, 소형 적 60%, 일반 적 80%, 정예 130%, 보스 200%가 공통 기준이다. 첫 장의 네발 늑대는 기존 그림의 0.5배로 따로 지정했다. 몬스터는 해당 동화에 어울리는 모습으로 등장하며, 숨겨진 진실은 잔혹동화풍으로 드러난다.
- **탐험** — 1페이즈는 [황혼 숲 잠입](RedHood/Phase1.md)이다. 늑대의 시야를 피해 오두막을 찾고, 발각되면 증원을 따돌리며 진입한다. 2페이즈는 화면보다 큰 분기형 방과 플레이어 추적 카메라로 확정했다. 현재 코드는 선형 구조다.
- **결정 대기** — 첫 장 이후 순서, 인물별 무기 수, 교체할 스킬 수, 상점의 이전 장 기술 판매 여부. 사망 시 첫 장부터 다시 시작한다. 동화 한 편의 목표는 20분이다. 초기 방치형 기획의 자동 전투·오프라인 보상·광고는 이번 내부 테스트 범위에서 보류한다.

- **전투 목표** — 컷신 직후부터 습득한 동화 전부를 자유롭게 선택한다. 1·2·3은 퀵 변신이며 전체 선택창에 슬로우와 확대를 적용한다. 공통 체력, 개별 기술 재사용 시간을 유지한다. 빨간 망토는 육중한 양손검으로 기습형 늑대와 맞선다.
- **저장 목표** — 임시 저장으로 이어하기를 지원한다. 사망 시 시련 기록관의 종이 기록을 남긴다.

## 2. 프로젝트를 열고 확인하는 순서

1. Unity Hub에서 저장소 루트를 열고 [에디터 버전](../ProjectSettings/ProjectVersion.txt)을 맞춘다. 씬은 [Scenes](../Assets/_Project/Scenes)에 있다.
2. 처음부터 볼 때는 [Tutorial](../Assets/_Project/Scenes/Tutorial.unity) → [TrialHall](../Assets/_Project/Scenes/TrialHall.unity) → [Run](../Assets/_Project/Scenes/Run.unity) 순서로 진행한다. 시련의 방에서 WASD로 이동하고 F 또는 Enter로 석판을 읽는다.
3. 잠입부터 확인할 때는 Run을 직접 재생한다. 전투방은 오두막 동화 후에 진입한다.
4. [무음 전투 미리보기](FlashCombat.mp4)와 [입력 액션](../Assets/_Project/Resources/DongHwa.inputactions)을 확인한다. 사용자가 삽입 시점을 정하기 전까지 사운드를 추가하지 않는다.

| 현재 구현된 조작 | 키보드 | 게임패드 |
|---|---|---|
| 이동·조준 | WASD 이동, 마우스 시선·조준 | 왼쪽 스틱 이동, 오른쪽 스틱 조준 |
| 기본 공격·회피 | 좌클릭 연타 또는 유지, 우클릭 회피·빨간망토 패링 | X, B |
| 스킬 | R | Y |
| 변신·해제 | 1·2·3, 같은 번호로 해제 | 방향 패드 왼쪽·위·오른쪽 |
| 오두막 연출 스킵 | Space 또는 Esc | Start |

## 3. 어디까지 구현됐는가

| 영역 | 현재 상태 | 다음 작업과 관련 파일 |
|---|---|---|
| 입장·허브 | 숲길, 문, 시련의 방, 석판, 빨간 망토 직행 | [튜토리얼 아트](Tutorial_Art_Brief.md)와 [TrialHall.cs](../Assets/_Project/Scripts/Hub/TrialHall.cs)를 참조한다. |
| 기본 전투 | 32방향 시선과 독립 보행, 5연타, 회피, 피격 정지와 잔상, R 스킬 1개 | [Player](../Assets/_Project/Scripts/Zone/Player.cs)는 입력과 판정, [DaggerCombo](../Assets/_Project/Scripts/Zone/DaggerCombo.cs)는 연타 시점과 범위, [DaggerView](../Assets/_Project/Scripts/Zone/DaggerView.cs)는 그림과 효과를 맡는다. |
| 적·보스 | 네발 늑대는 기존 배율의 절반이다. 숲 추격과 전투방에서는 늑대인간 지휘관이 주변 부하를 소집한다. 왕은 기본형 키의 2배다. | [Enemy](../Assets/_Project/Scripts/Zone/Enemy.cs)의 CallPack, [계급·방향 시트](../Assets/_Project/Scripts/Zone/PackArt.cs), [증원](../Assets/_Project/Scripts/Zone/ForestHunt.cs)을 확인한다. 왕의 전용 전투 패턴은 후속이다. |
| 변신 | 최대 3명 합류. 빨간 망토는 32방향 양손검과 정면 패링을 쓴다. 기본형과 빨간망토는 [보행 애니메이션](RedHood/DirectionWalk.mp4)에서 32방향을 사용한다. 기본 주인공·빨간 망토·잭에 스킬 데이터가 2개씩 있다. R은 첫 슬롯만 사용하며 현재 기본형은 참격, 빨간 망토는 바구니 투척이다. 나머지 4명은 스킬 미연결이다. | [캐릭터 데이터](../Assets/_Project/Data/Characters), [HeroSlots](../Assets/_Project/Scripts/Zone/HeroSlots.cs), [SkillCaster](../Assets/_Project/Scripts/Zone/SkillCaster.cs)를 검토한다. 보유 상한 3명과 재선택 대기 20초를 새 기획에 맞게 바꾸고 변신 무적 반복을 검증한다. |
| 던전 | [노을 숲](RedHood/Phase1.md) 탐색 → 오두막 자동 연출 → 필수 보행 → [일반 전투방 5~7개와 마지막 보스방 1개](../Assets/_Project/Scripts/Zone/ZoneRules.cs). 모든 적이 나온 후 전멸하면 북쪽 문이 열린다. | 2페이즈 분기형 방과 재방문·미니맵은 미구현이다. |
| 저장·복귀 | [SaveSystem](../Assets/_Project/Scripts/Common/SaveSystem.cs)은 보스전 승리 시 누적 클리어 수와 UTC 저장 시각을 기록한다. 승리·사망 모두 시련의 방으로 복귀한다. | 장별 기록과 이어하기는 미구현이다. |

### 2단계 직전 보완

- **시선과 보행** — [공통 의상](../Tools/Costume.cs)에서 어깨와 골반, 주름과 등 망토를 돌린다. [StrideView](../Assets/_Project/Scripts/Common/StrideView.cs)가 걸음에 따라 다리 각도를 조절한다. 튜토리얼·시련의 방·Run에 적용했고 32방향 단검·회피·대검·패링 시트도 갱신했다. [제작 순서](Combat_Design.md#전투-구현-기준)를 지킨다.
- **오두막** — 입장부터 회상 종료까지 방 전체를 보여 준다. 검의 빛이 퍼지면 침대의 할머니와 그 앞을 지키는 은발 소녀가 나타난다. 입구에서 올라온 늑대인간 왕이 창으로 소녀를 들어 올렸다가 내던진다. 실루엣 상태에서 바닥에 닿으면 암전한다. 현재의 검도 바닥에 누워 있으며 주인공이 몸을 숙여 집어 든다.
- **지휘** — 기본 순찰 여섯은 소형 늑대다. 추격 증원 네 자리마다 첫 자리와 일반 전투방 첫 적을 지휘관으로 배정했다. 소집은 기존 적을 이동시킨다. 방의 총 적 수와 체력·공격력 공식은 유지했다. 왕은 회상과 보스전이 같은 시트를 사용한다. 창 연출은 회상에만 적용했다.

### 1단계 오두막 회상과 동화

- **인물 구분** — 사용자 확정 사항이다. 회상 속 빨간 망토는 자신의 양손검으로 끝까지 저항한 은발의 소녀다. 현재의 주인공은 원래 얼굴과 검은 머리를 유지한 채 의상과 능력을 이어받는다. [시트](../Assets/_Project/Resources/CottageMemory.png) 위 12칸은 소녀의 저항 9칸과 할머니·창·검, 아래 12칸은 주인공의 검 획득 동작이다. [제작 스크립트](../Tools/BakeCottage.ps1)와 PNG 및 .meta를 함께 전달한다.
- **재생** — [ZoneRun](../Assets/_Project/Scripts/Zone/ZoneRun.cs)이 숲 정리와 전투방 전환을 맡는다. [CottageCutscene](../Assets/_Project/Scripts/Zone/CottageCutscene.cs)에서 시점·대사·스킵과 문 통과를 조정한다. [CottageMemory](../Assets/_Project/Scripts/Zone/CottageMemory.cs)는 소녀와 늑대 왕을 전투 개체와 분리한다. [CottageEffects](../Assets/_Project/Scripts/Zone/CottageEffects.cs)는 검의 반짝임과 옷감 조각을 그린다.
- **검수 기준** — 회상에는 설명 자막을 넣지 않는다. 습격 직후 떨어진 검을 보고 현재의 주인공이 [기획서](Story_Dungeon.md)의 두 대사를 한다. 스킵하면 검과 의상을 적용한 뒤 가시 문으로 걷는다. 첫발부터 입력을 무시하고 전투방 도착 후 조작을 돌려준다. 보스전 전용 공격 패턴은 6단계에 남아 있다.

### 0단계에서 정리한 동작

- **판 종료** — [ZoneRun](../Assets/_Project/Scripts/Zone/ZoneRun.cs)은 보스 처치 후 해당 프레임의 전투 판정이 끝나는 LateUpdate에서 승리를 확정한다. 플레이어가 같은 프레임에 사망하면 처치 순서에 관계없이 패배로 처리한다. [Player](../Assets/_Project/Scripts/Zone/Player.cs)는 종료 시 공격·예약·투사체·넉백을 정리하며 복귀 전까지 입력과 추가 피격을 막는다.
- **저장** — `Application.persistentDataPath/save.json`을 먼저 읽고, 파일이 없거나 내용이 손상되면 `save.json.tmp`, `save.json.bak` 순서로 확인한다. 정상 임시본을 복구한 경우 새 기록을 쓰기 전에 본 파일로 승격한다. 교체할 때 정상 원본은 `.bak`, 깨진 원본은 `.corrupt`로 분리한다. 기존 무버전 기록은 다음 저장 때 v1로 갱신한다. 더 높은 버전은 덮어쓰지 않는다.
- **실패 처리** — 저장 중 접근 또는 교체 오류가 나면 경고를 남기고 화면에 저장 실패를 표시한 뒤 시련의 방으로 돌아간다. `.tmp`는 파일 교체용이며 중단한 판을 이어가는 기능은 이후 작업이다.
- **입력** — [GameplayInput](../Assets/_Project/Scripts/Common/GameplayInput.cs)이 씬별로 [DongHwa.inputactions](../Assets/_Project/Resources/DongHwa.inputactions)를 복제하고 Gameplay 맵을 활성화한다. 삭제된 전역 액션 참조를 [빌드 설정](../ProjectSettings/EditorBuildSettings.asset)에서 제거했다. 씬별 입력과 별도로 같은 맵을 전역 활성화하지 않는다.

### 전투 작업에서 유지할 동작

- 기본 단검은 [전투 구현 기준](Combat_Design.md#전투-구현-기준)에 따라 1타로만 적을 통과한다. 2~5타는 1타에 맞은 생존자를 자동 조준해 근접 연계한다. 좌클릭 연타 또는 유지로 공격하고 WASD로 직접 위치를 잡는다.
- 다음 한 타만 예약한다. 동작 종료 뒤 0.18초 동안 연계할 수 있다. 회피·변신·방 이동 시 예약을 취소한다. 회피 기본값은 0.2초에 3유닛이다.
- 일반 늑대는 5타 전에 죽을 수 있다. 연타 검증은 체력 100의 별도 고정 표적을 쓰고 실제 넉백 검증은 움직이는 적과 따로 진행한다.

## 4. 단계별 일정과 통과 조건

[작업 순서와 완료 기준](Combat_Roadmap.md)을 기준으로 진행한다. 날짜별 계획을 별도로 복제하지 않는다. 장별 전용 스킬 수와 빨간 망토 주력 기술은 전투 검수 때 결정한다. 보스 패턴과 다음 동화는 아직 미정이다.

## 5. 던전 구조를 바꿀 때 생기는 문제

| 현재 코드에서 확인할 점 | 변경 제안 | 재현·검증 |
|---|---|---|
| 방 번호에 1을 더해 이동한다. | 방마다 고유 ID, 좌표, 종류, 상하좌우 이웃 ID를 둔다. 입장한 문의 반대편에서 시작한다. | A의 동쪽 문으로 B에 들어간 뒤 B의 서쪽 문으로 A에 돌아온다. |
| 방에 들어가면 적 생성 수와 출구가 초기화된다. | 방문·클리어·파괴·보상 수령을 방별로 기록한다. | 보상방을 왕복해도 적과 보상이 다시 생기지 않는다. |
| 기존 난이도는 방 번호에 의존한다. | 생성 순번과 전투 난이도를 분리한다. 입구에서의 거리 또는 최초 전투 순서를 후보로 비교한다. | 우회 후 돌아온 방의 난이도와 클리어 상태가 유지된다. |
| 현재 방은 한 화면 안에 고정돼 있다. 방 경계를 확장하고 추적 카메라를 방 안으로 제한한다. | 장애물 충돌을 추가할 때 걷기·넉백·회피·1타 돌진에 같은 통과 규칙을 적용한다. | 벽 너머에 있는 적과 닫힌 문을 향해 돌진해도 통과하지 않는다. |

## 6. 검증과 전달

Unity 6000.3.8f1의 **Window → General → Test Runner**에서 EditMode와 PlayMode를 각각 Run All로 실행한다. 2026-12-20 별도 프로젝트 복사본에서 그래픽 없이 실행한 결과다.

| 대상 | 수정 전 | 0단계 | 1단계 | 확인 항목 |
|---|---|---|---|---|
| EditMode | 34/34 | 47/47 | 47/47 | [방 구성](../Assets/_Project/Tests/EditMode/ZoneRulesTests.cs), [영구 기록과 복구](../Assets/_Project/Tests/EditMode/SaveStoreTests.cs), 기존 전투·씬·체스판 규칙 |
| PlayMode | 9/9 | 13/13 | 26/26 | [보스전과 시련의 방 복귀](../Assets/_Project/Tests/PlayMode/RunEndTests.cs), 이동·조준·단검·숲, [오두막 회상과 동화](../Assets/_Project/Tests/PlayMode/CottageTests.cs) |

- **최신 보완 77개 통과** — EditMode 48/48, PlayMode 29/29. [원화 높이 검사](../Assets/_Project/Tests/EditMode/PackArtTests.cs)는 북쪽 대기 기준 45px와 90px, 소집·창 동작의 높이를 검사한다. [방향과 소집 테스트](../Assets/_Project/Tests/PlayMode/PackTests.cs)는 두 형태의 32방향 몸과 발, 실제 첫 방의 집결·돌격과 지휘 해제를 확인한다. 로컬 결과는 `Logs/TurnEditMode.xml`과 `Logs/TurnPlayMode.xml`이다.
- **1단계 73개 통과** — 새 PlayMode 13개는 시트 규격, 정상 재생, 스킵 11개 시점이다. 문턱 전환, 발견, 접근, 저항, 습격, 회상 직후, 두 대사 각각, 의상 변화, 검 뽑기, 문 출현을 검사한다. 보행 중 입력 연타, 추격 중 진입, 체력 유지, 검과 변신 상태, HUD·카메라·입력 복귀를 확인한다. 결과는 `Logs/CottageEditMode.xml`, `Logs/CottagePlayMode.xml`이다.
- [영상과 시점별 확인 방법](RedHood/Phase1.md#오두막-회상과-동화)은 테스트 복사본에서 문턱 근처부터 촬영한 1280×720 무음 기록이다. 숲 전체 수동 완주와 Windows 배포 빌드, 다른 해상도 확인은 별도다.
- 0단계 저장 테스트는 별도 임시 저장 경로를 쓴다. 파일 손상·쓰기 실패를 재현하는 사례에서 발생하는 경고는 의도한 것이다. 로컬 결과는 `Logs/Phase0EditMode.xml`, `Logs/Phase0PlayMode.xml`이다. Logs 폴더는 Git에서 제외한다.
- 보스전 테스트는 오두막 문턱으로 이동한 뒤 실제 방 생성과 문 개방을 거치며 적에게 직접 피해를 준다. 다음 검수는 [첫 전투의 대검과 패링](Combat_Roadmap.md#다음-세션-체크리스트)이다.

- [연타 계산과 씬 참조 테스트](../Assets/_Project/Tests/EditMode/DaggerComboTests.cs) · [실제 씬 입력 테스트](../Assets/_Project/Tests/PlayMode/DaggerPlayTests.cs)
- 자동 테스트 외에 무음 1대4, 대각선에서 가려지는 무기, 변신 전후 발 위치, 시련의 방 복귀를 직접 확인한다. 새 탐험 구조는 연결되지 않은 방과 보상 중복도 검사한다.
- 전달 전에 Git 변경 목록을 확인한다. 새 스크립트·전투 시트·HUD와 대응하는 Unity `.meta`, 씬, 테스트, 문서가 모두 포함돼야 다른 PC에서도 같은 참조가 열린다. `Library/`와 `Temp/`의 로컬 파일에 의존하지 않는다.

### 다음 작업자가 남길 기록

| 작업일 | 완료한 화면·기능 | 확인한 씬·테스트와 결과 | 남은 문제·다음 한 가지 | 영상·파일 |
|---|---|---|---|---|
| 2026-12-13 | 단검 5연타 이후 기준 정리 | 기존 테스트 로그 확인 | 숲 방에 3종 비교 시안 배치 | [아트 가이드](Art_Concept.md) |
| 황혼 숲 HUD 반영 | 잠입·추격, 오두막 전환, 32방향 전투와 HUD | Unity 43개 통과, 1280×720 카메라 렌더 확인 | 회상 전용 장면과 동화 전환 보강 | [준비](RubyReady.png) · [피격](RubyCooldown.png) |
| 2026-12-20 | 0단계 종료 판정, 영구 기록 복구, 전역 입력 참조 정리, 방 생성 규칙 통합 | Unity EditMode 47/47, PlayMode 13/13 | 오두막 회상과 검 획득 동작 보강 | [변경 요약](Change_Summary.md) · [실내 배경](../Assets/_Project/Art/RedHood/Cottage.png) |
| 2026-12-20 | 1단계 은발 소녀의 회상, 검 획득, 동화와 문 통과 | Unity EditMode 47/47, PlayMode 26/26, 정상·스킵 녹화 | 첫 전투 대검과 패링 검수, R 결정 | [정상](RedHood/CottageFull.mp4) · [스킵](RedHood/CottageSkip.mp4) |
| 2026-12-20 | 방향별 복장·보행·전투, 오두막 전경과 창 연출, 늑대인간 무리 | Unity EditMode 48/48, PlayMode 29/29 | 2단계 대검·패링 검수와 R 결정 | [회전](RedHood/DirectionWalk.mp4) · [지휘](RedHood/PackRally.mp4) · [전경](RedHood/CottageFull.mp4) |
