# 동화(同化) | 빨간 망토 데모 인수인계서

<<<<<<< Updated upstream
**2단계 전 보완 · 방향별 자세, 오두막 회상, 늑대 무리 · 2026-12-20 · Unity 6000.3.8f1 · PC · 3/4 탑뷰 픽셀 아트**
=======
<<<<<<< HEAD
**Unity 6000.3.8f1 · Windows PC · 3/4 탑뷰 픽셀 액션 로그라이크**
=======
**2단계 전 보완 · 방향별 자세, 오두막 회상, 늑대 무리 · 2026-12-20 · Unity 6000.3.8f1 · PC · 3/4 탑뷰 픽셀 아트**
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
>>>>>>> Stashed changes

[20분 데모 기획](Demo_Design.md) · [결정 기록](Demo_Decisions.md) · [진행과 이야기](Story_Dungeon.md) · [전투](Combat_Design.md) · [아트](Art_Concept.md) · [로드맵](Combat_Roadmap.md) · [상자·추격과 R 성장](CrimsonHunt.md) · [세 검과 숲의 거래](BriarHunt.md) · [세 검 도입 기록](BriarHuntQA.md) · [이전 탐험 기록](Pathfinder.md) · [현행 UI와 검증](Velvet.md) · [커밋 요약](Change_Summary.md#커밋-요약)

**전투만 바로 시험할 때**　[HuntingCamp 씬](../Assets/_Project/Scenes/HuntingCamp.unity)을 열고 Play를 누른다. 단검으로 시작하며 `1`로 형태를 바꾸고 `F5`로 초기화한다. [실행본과 조작법, 전투 기록](HuntingCamp.md)을 참고한다.

## 먼저 할 일

<<<<<<< Updated upstream
**[다음 세션은 2단계 빨간 망토 첫 전투 검수](Combat_Roadmap.md#다음-세션-체크리스트)**다. 기존 R은 바구니 투척이다. 첫 전투에서 대검과 패링을 확인하고, 주력 기술을 정할 때 사용자에게 직접 확인한다.

=======
<<<<<<< HEAD
[다음 세션 체크리스트](Combat_Roadmap.md#다음-세션-체크리스트)와 아래 네 가지 진입 경로를 함께 본다. 공개 설정은 **운영자에게서 카드 세 장을 뽑고, 이미 동화된 빨간 망토로 오두막을 나서서 왕의 방을 찾는 한 편**이다. 왕을 쓰러뜨리면 데모 완료를 알리고 카드 선택으로 돌아간다. 소녀의 전수와 결과 메뉴는 후속 작업이다. 20분은 초회 완주 목표이며 실제 완주 시간은 별도로 측정한다.

[동화 해제](Demo/OffHood.png) · [후방 회피](Demo/Backstep.png) · [단검](Demo/Dagger.png) · [대검](Demo/FieldStrike.png) · [프롤로그 영상](Demo/Prologue.mp4) · [카드 선택](Demo/Velvet/Hand.jpg) · [오두막](Demo/Velvet/Blades.jpg) · [전투방](Demo/Velvet/Hud.jpg) · [8방향 그림](Demo/Directions.png) · [보행](Demo/Steps.gif) · [회전](Demo/Turn.gif)
=======
**[다음 세션은 2단계 빨간 망토 첫 전투 검수](Combat_Roadmap.md#다음-세션-체크리스트)**다. 기존 R은 바구니 투척이다. 첫 전투에서 대검과 패링을 확인하고, 주력 기술을 정할 때 사용자에게 직접 확인한다.

>>>>>>> Stashed changes
[정상 재생 21.9초](RedHood/CottageFull.mp4) · [회상 중 스킵 8.9초](RedHood/CottageSkip.mp4) · [은발 빨간 망토](RedHood/CottageResistance.png) · [검을 집어 드는 주인공](RedHood/CottageDraw.png)

- [북쪽 뒷모습](RedHood/DirectionNorth.png) · [두 형태의 32방향 보행](RedHood/DirectionWalk.mp4) · [지휘관 소집과 돌격](RedHood/PackRally.mp4) · [계급별 시트 비교](RedHood/DirectionLineup.png)
- [최신 Run 화면](RubyReady.png) · [피격·쿨다운](RubyCooldown.png) · [숲 잠입과 추격](RedHood/DuskHunt.mp4) · [단검 연계](MotionLab/KnifePower.gif)
- Run을 열면 플레이 전에도 숲과 HUD가 보인다. **HUD → Forest UI**에서 속삭임과 거리, **HpBar**에서 체력바, **Skill R**에서 참격 표시를 편집한다. 숲과 카메라는 [실행 안내](RedHood/Phase1.md)를 따른다.
- 황혼 숲과 HUD가 포함된 `0af4d51` 위에 0단계 안정화, 1단계 연출과 2단계 전 보완을 적용했다. [변경 요약](Change_Summary.md)에 이번 수정과 이전 커밋 내역을 구분했다.
<<<<<<< Updated upstream
=======
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
>>>>>>> Stashed changes

## 1. 프로젝트를 열고 확인하는 순서

Unity Hub에서 저장소 루트를 열고 [에디터 버전](../ProjectSettings/ProjectVersion.txt)을 맞춘다. 카드가 어느 자리에 있든 첫 공개만 빨간 망토다. 두 번째와 세 번째 이야기는 서로 겹치지 않게 뽑고 공개 순서를 화면 아래에서 확인한다.

| 확인 대상 | 시작할 씬 | 예상 결과 |
|---|---|---|
| 첫 실행 | [Title](../Assets/_Project/Scenes/Title.unity) | 타이틀에는 ‘동화’만 표기한다. 처음에는 서장부터 시작하고 카드 선택에 도달한 뒤에는 도입 건너뛰기도 선택할 수 있다. |
| 서장 | [Tutorial](../Assets/_Project/Scenes/Tutorial.unity) | 이미 추격을 따돌린 주인공이 왼팔을 감싸고 홀로 걷는다. 발견 순간 `!`가 뜬다. 성한 오른손으로 석문을 조금 밀고 틈을 지나 실내에서 쓰러진다. 약 3초간 암전된 뒤 한 번 깜빡이며 눈을 뜬다. 주인공 주변만 밝아져 회복한 팔을 본다. 두 번의 노크에 맞춰 방이 드러나고 운영자와 말풍선으로 대화한다. |
| 카드 조작과 재도전 | [TrialHall](../Assets/_Project/Scenes/TrialHall.unity) | 직접 열거나 전투에서 돌아오면 여섯 장이 모두 뒷면인 테이블부터 보인다. 세 번 골라 공개하고 입장을 따로 확정한다. |
| 오두막과 전투 | [Run](../Assets/_Project/Scenes/Run.unity) | 진행 중인 여정이 없으면 개발용 데모 판을 준비해 오두막에서 시작한다. 후드를 내린 주인공을 곧바로 움직인다. [세 검 중 하나](BriarHunt.md)를 고르고 문을 나서면 장비가 고정된다. 북쪽 가시 문으로 나가면 후드를 올리고 첫 전투방에 진입한다. |

**도입 스킵**　외부 장면이나 실신·각성을 건너뛰면 운영자 설명으로 간다. 설명 중에 건너뛰면 카드 선택으로 간다. 대사 넘김 입력과 건너뛰기 입력을 구별한다. 새 판의 순서를 정하는 세 번의 선택은 생략하지 않는다.

### 공개 설정과 개발용 전체 진행

[TrialHall 컴포넌트](../Assets/_Project/Scripts/Hub/TrialHall.cs)의 두 필드는 서로 독립적이다. 공개할 빌드를 확인하기 전에 **둘 다 켬**으로 맞춘다.

| 필드 | 켬 | 끔 |
|---|---|---|
| `redHoodFirst` | 첫 선택 위치와 무관하게 첫 카드는 빨간 망토다. | 여섯 이야기 모두 첫 카드가 될 수 있다. |
| `endDemoAfterFirst` | 첫 장을 완료하면 데모가 끝난다. | 세 장을 뽑은 차례대로 진행하고 마지막 시련의 주인에게 도전한다. |

[추첨과 여정](../Assets/_Project/Scripts/Common/TrialDeck.cs)의 `TrialDeck`은 공개할 순서를 섞고 이미 사용한 자리를 잠근다. `TrialJourney`는 순서와 진행 중인 장, 결과와 시드를 다음 씬에 넘긴다. 전체 진행에서는 새 Run마다 체력과 슬롯, 기술 대기 시간을 초기화한다. 다른 다섯 주거지와 마지막 시련의 배경이 있어도 전투는 공용 시제품을 쓴다. [설정별 검증](Demo_Decisions.md#공개-데모와-개발용-설정)은 데모 완주와 구분한다.

## 2. 현재 조작

[입력 액션](../Assets/_Project/Resources/DongHwa.inputactions) · [카드 테이블](../Assets/_Project/Scripts/Hub/CardTable.cs) · [주인공](../Assets/_Project/Scripts/Zone/Player.cs)

| 동작 | 키보드·마우스 | 게임패드 |
|---|---|---|
| 도입·설명 건너뛰기 | Space 또는 Esc | Start |
| 대사 넘기기 | 클릭, F 또는 Enter | A |
| 카드 초점 | 마우스, A·D 또는 좌우 방향키 | 왼쪽 스틱 또는 십자키 좌우 |
| 한 장 선택·마지막 입장 확정 | 해당 카드 또는 입장 버튼 클릭, F 또는 Enter | A |
| 카드 선택 중 타이틀 복귀 | Esc 또는 타이틀 문구 클릭 | B |
| 오두막에서 이번 도전의 검 선택 | Z 대검, X 한손검, C 쌍검 또는 그림 클릭 | LB 순환 |
| 이동·조준 | WASD, 마우스 위치 | 왼쪽 스틱, 오른쪽 스틱 |
| 기본 공격 | 좌클릭 연타 또는 유지 | X |
| 망토 정면 패링·기본형 후방 회피 | 우클릭 | B |
| 숲에서 망토 방향 구르기 | 이동 방향 + Space | 왼쪽 스틱 + A |
| 망토 장착 기술·기본형 회수 베기 | R | Y |
| 동화 해제·다시 선택 | 1 | 십자키 왼쪽 |
| 가장 가까운 물건 한 개 줍기 | F | RB |
| 숲의 거래 참여·거절 | F · 우클릭 | RB · B |
| 숲에서 왕의 방 입장·상점 방문 | F 또는 Enter | RB |
| 전투 종료 후 R 기술 교체 | Q | LB |
| 전투 후 유물 확인·페이지 이동 | Tab, 방향키·휠·양옆 화살표 | 보기 버튼, 십자키·스틱 |
| 기술 장착·상점 구매 확정 | 클릭, F 또는 Enter | A |
| 숲 지도 열기·닫기 | M | 오른쪽 스틱 누르기 |
| 지도에서 방 확인 | 마우스 또는 방향키 | 십자키 |
| 숲에서 일시정지 | Esc | Start |

- **빨간 망토**　[강격](../Assets/_Project/Data/Skills/RedHood_Greatsword.asset)은 0·0.55·1.15초에 1·2·3단계가 된다. 누르고 있으면 3단계에서도 기다리고 놓은 단계로 내려찍는다. 재사용 대기는 4초다. 숲에서의 정면 패링은 대검 0.22초, 한손검과 쌍검 0.18초다. 쳐낸 뒤 0.95초 안에 기본 공격을 누르면 반격한다. 기본 공격은 횡베기, 올려베기, 내리찍기로 이어진다. 강격은 사거리와 전체 폭이 함께 커진다. 충전 중 패링으로 취소하면 재사용 대기를 쓰지 않는다. 쌍월도 세 단계로 충전한다. 달무리와 쇄도는 즉시 발동한다.
- **기본형**　회피는 이동 키와 상관없이 조준 반대로 0.2초 동안 최대 3유닛 이동한다. 벽 가까이에서 이동과 시선이 뒤집히지 않는지 본다. [단검 3연타](../Assets/_Project/Scripts/Zone/DaggerCombo.cs)는 최대 2.10유닛 전진해 적 앞에서 찌르고, 올려찬 다음 발을 디디며 짧게 찌른다. 3타 명중 후 0.48초 안에 R로 [강화 회수 베기](../Assets/_Project/Scripts/Zone/PlayerMelee.cs)를 쓸 수 있다.
- **형태 전환**　세 장은 이야기 순서를 정한다. [숲과 왕의 방](WildWoods.md)에서는 1로 첫 슬롯과 기본형 사이를 자유롭게 바꾼다. 체력을 공유하고 방어와 기술의 재사용 대기는 전환해도 유지된다. 오두막에서 같은 형태를 다시 선택할 때는 [기존 20초 규칙](../Assets/_Project/Scripts/Zone/HeroSlots.cs)을 적용한다.

### 빨간 망토의 진실

오두막에는 식은 벽난로와 부서진 식탁, 말라붙은 피가 남았다. 주인공은 소녀의 힘을 빌린 채 집을 나선다. 왕에게 복수하면 소녀가 온전한 힘을 건네고 주인공의 의식 깊은 곳에서 잠든다. 검은 머리와 갈색 눈은 유지하되 소녀의 말투와 몸짓이 남는다. 전수 장면은 제작 목표다. 구체적인 기억의 표현은 [이야기 기획](Story_Dungeon.md)을 따른다.

## 3. 구현 상태와 다음 작업

<<<<<<< HEAD
| 영역 | 현재 동작과 관련 파일 | 다음 작업 |
|---|---|---|
| 외부와 운영자 | [입장](../Assets/_Project/Scripts/Tutorial/TutorialIntro.cs) → [시련의 방](../Assets/_Project/Scripts/Hub/TrialHall.cs) → [세 장 선택](../Assets/_Project/Scripts/Hub/CardTable.cs)과 첫 이야기까지 진행한다는 안내 | 일반 재생과 스킵, 장치 변경, 화면비별 카드 정렬과 선택 영역을 확인한다. 운영자가 설명하는 전체 탈출 조건과 공개 데모 범위를 구분한다. |
| 오두막과 첫 교전 | [진행 제어](../Assets/_Project/Scripts/Zone/ZoneRun.cs)에서 첫 슬롯을 즉시 적용한다. 첫 방에 늑대 한 마리, 두 번째 방에 네 마리, 갈림길에 다섯 마리가 등장한다. 상자 추격까지 합하면 한 번에 최대 열두 마리가 싸운다. | 첫 등장 위치와 형태별 방어 안내를 맞추고 2단계 강격을 골라 쓸 수 있는지 본다. [재생 안내](RedHood/Phase1.md)를 참고한다. |
| 탐험 | [지도 생성](../Assets/_Project/Scripts/Zone/TrialMap.cs)과 [전체 지도](../Assets/_Project/Scripts/Zone/TrailChart.cs)을 사용한다. 빨간 망토에는 왕과 상점을 포함해 37개 방이 생긴다. [문 표식](../Assets/_Project/Scripts/Zone/PassageView.cs)에 발견된 길과 남겨 둔 드롭을 표시한다. 왕관은 왕과 인접한 방에 도착해야 보인다. | 초행자의 경로 선택과 실제 소요 시간을 확인한다. |
| 성장 | [여섯 곳의 바닥 유물과 상자 기술](../Assets/_Project/Scripts/Zone/ZoneLoot.cs), [송곳니](../Assets/_Project/Scripts/Zone/WoodsFang.cs), [보관·승급](../Assets/_Project/Scripts/Zone/SkillGrowth.cs)을 연결했다. | [진행 설계](Demo_Progression.md)에 따라 상자 재방문, 유물 중복과 기술 교체·승급, 승패 후 초기화를 확인한다. |
| 왕 | 빨간 망토의 [왕 프리팹](../Assets/_Project/Prefabs/Boss.prefab)에 [Enemy.SetKing](../Assets/_Project/Scripts/Zone/Enemy.cs)을 적용한다. 왕관·철갑·망토를 갖추고 양손으로 창을 든다. 입장 후 승패까지 문이 닫힌다. | [결전 검수](Demo_Boss.md)에 따라 창끝과 판정, 정면 패링으로 끊긴 자세, 늑대 소집과 결말을 확인한다. |
| 승패·기록 | 승리 시 [저장 파일](../Assets/_Project/Scripts/Common/SaveSystem.cs)에 구역 클리어 수와 저장 시각을 남긴다. [승패 안내](../Assets/_Project/Scripts/Zone/StoryCurtain.cs) 후 데모는 카드 테이블로 돌아간다. | 전수·결과 선택, 기록관, 중단한 판의 임시 저장과 재시작 복구를 구현한다. 현재 실행을 종료하면 진행 중인 여정은 사라진다. |
=======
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
<<<<<<< Updated upstream
=======
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
>>>>>>> Stashed changes

### 지도와 전투를 수정할 때

<<<<<<< HEAD
- 빨간 망토에서는 [방별 편성](../Assets/_Project/Scripts/Zone/WoodsEncounter.cs)으로 적의 조합, 등장 순서와 골드를 정한다. [역할별 동작](../Assets/_Project/Scripts/Zone/EnemyPack.cs)과 왕의 전투를 구분한다. 다른 이야기에는 공용 시제품 지도를 사용한다.
- 첫 세 전투방을 지나 좌우에서 직행 또는 정예 우회를 고른다. 찢긴 군기에서 합류해 야영지를 통과한다. 상점은 선택 경로다. 여울 너머의 여섯 끝자락은 왕의 방 하나, 정예 한 곳, 제단 한 곳, 회복처 세 곳으로 구성한다. 정리한 방을 다시 지나도 적은 부활하지 않는다.
- [전체 지도](../Assets/_Project/Scripts/Zone/TrailChart.cs)는 방문한 방과 바로 이웃한 방만 보여 준다. 청록색 실선은 지나온 길, 금색 점선은 아직 걷지 않은 길이다. 붉은 마름모는 현재 위치, 흰 괄호는 살펴보는 방, 작은 금색 마름모는 남은 전리품이다. 왕관은 인접한 방에 도달해야 보인다. 마우스·방향키·십자키로 살펴봐도 이동하거나 새 방을 발견하지 않는다.
- 왕관 문에 1.36유닛 이내로 접근하면 되돌아올 수 없다는 경고와 현재 체력이 뜬다. **F 또는 패드 RB**를 새로 눌러 들어간다. 확인 전에는 물러나 막다른 방에서 회복할 수 있다. 왕의 방은 아래쪽 중앙에서 시작한다.
- 약초꾼의 은신처는 체력 18, 여울 너머 회복처는 각각 24, 버려진 제단은 25를 처음 한 번 회복한다. 정리한 방에서 Tab 또는 패드 보기 버튼으로 유물을 열람한다. 지휘관 드롭을 포함한 바닥 보상은 가까이 가서 등급·이름·효과를 확인한 후 F 또는 패드 RB를 새로 눌러 하나씩 줍는다. 상점에서는 상인에게 접근해 F 또는 패드 RB를 누른다.
- [상자](../Assets/_Project/Scripts/Zone/WoodProps.cs)는 초입·상점·왕의 방을 제외한 34개 방에 한 개씩 있다. 플레이어가 부수면 R 기술 하나가 떨어지고 40% 확률로 [한 방향에서 15~20마리](../Assets/_Project/Scripts/Zone/WoodsPursuit.cs)가 합류한다. 추격 중에는 이미 정리한 방도 `Open`이 거짓이다. `Cleared`는 첫 정리 보상을 다시 지급하지 않도록 보존한다.
- 최초 세 상자에서 쌍월·달무리·쇄도를 차례가 겹치지 않게 받는다. 같은 종류는 상위 등급으로 갱신하고 나머지는 5골드로 바꾼다. 유물·첫 송곳니로 얻은 R 슬롯 경험치와 등급은 기술을 바꿔도 유지된다.
=======
| 영역 | 현재 상태 | 다음 작업과 관련 파일 |
|---|---|---|
| 입장·허브 | 숲길, 문, 시련의 방, 석판, 빨간 망토 직행 | [튜토리얼 아트](Tutorial_Art_Brief.md)와 [TrialHall.cs](../Assets/_Project/Scripts/Hub/TrialHall.cs)를 참조한다. |
| 기본 전투 | 32방향 시선과 독립 보행, 5연타, 회피, 피격 정지와 잔상, R 스킬 1개 | [Player](../Assets/_Project/Scripts/Zone/Player.cs)는 입력과 판정, [DaggerCombo](../Assets/_Project/Scripts/Zone/DaggerCombo.cs)는 연타 시점과 범위, [DaggerView](../Assets/_Project/Scripts/Zone/DaggerView.cs)는 그림과 효과를 맡는다. |
| 적·보스 | 네발 늑대는 기존 배율의 절반이다. 숲 추격과 전투방에서는 늑대인간 지휘관이 주변 부하를 소집한다. 왕은 기본형 키의 2배다. | [Enemy](../Assets/_Project/Scripts/Zone/Enemy.cs)의 CallPack, [계급·방향 시트](../Assets/_Project/Scripts/Zone/PackArt.cs), [증원](../Assets/_Project/Scripts/Zone/ForestHunt.cs)을 확인한다. 왕의 전용 전투 패턴은 후속이다. |
| 변신 | 최대 3명 합류. 빨간 망토는 32방향 양손검과 정면 패링을 쓴다. 기본형과 빨간망토는 [보행 애니메이션](RedHood/DirectionWalk.mp4)에서 32방향을 사용한다. 기본 주인공·빨간 망토·잭에 스킬 데이터가 2개씩 있다. R은 첫 슬롯만 사용하며 현재 기본형은 참격, 빨간 망토는 바구니 투척이다. 나머지 4명은 스킬 미연결이다. | [캐릭터 데이터](../Assets/_Project/Data/Characters), [HeroSlots](../Assets/_Project/Scripts/Zone/HeroSlots.cs), [SkillCaster](../Assets/_Project/Scripts/Zone/SkillCaster.cs)를 검토한다. 보유 상한 3명과 재선택 대기 20초를 새 기획에 맞게 바꾸고 변신 무적 반복을 검증한다. |
| 던전 | [노을 숲](RedHood/Phase1.md) 탐색 → 오두막 자동 연출 → 필수 보행 → [일반 전투방 5~7개와 마지막 보스방 1개](../Assets/_Project/Scripts/Zone/ZoneRules.cs). 모든 적이 나온 후 전멸하면 북쪽 문이 열린다. | 2페이즈 분기형 방과 재방문·미니맵은 미구현이다. |
| 저장·복귀 | [SaveSystem](../Assets/_Project/Scripts/Common/SaveSystem.cs)은 보스전 승리 시 누적 클리어 수와 UTC 저장 시각을 기록한다. 승리·사망 모두 시련의 방으로 복귀한다. | 장별 기록과 이어하기는 미구현이다. |
<<<<<<< Updated upstream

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
=======
>>>>>>> Stashed changes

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
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36

### 왕의 공격과 마지막 장면

<<<<<<< Updated upstream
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
=======
- [KingBattle](../Assets/_Project/Scripts/Zone/KingBattle.cs)이 체력 2,100과 공격 순서를 관리한다. 찌르기는 준비 1.05초 중 0.55초, 휩쓸기는 준비 0.95초 중 0.50초에 방향을 고정한다. [바닥 표시](../Assets/_Project/Scripts/Zone/KingTell.cs)와 [창끝](../Assets/_Project/Scripts/Zone/KingView.cs)은 같은 기준점과 진행률을 쓴다. 일반 타격으로는 왕을 경직시키지 못한다. 정면 패링 성공 시 1.25초간 무릎을 꿇는다.
- [왕의 단계 전환](../Assets/_Project/Scripts/Zone/KingPhases.cs)은 60%에서 늑대 협공과 지면 파열로 이어진다. 첫 파열 뒤 25% 이하면 왕관이 깨지고 연속 돌진과 지면 파열을 번갈아 쓴다. 첫 돌진을 쳐내면 후속 돌진이 취소된다. 한 번에 두 체력선을 지나도 살아 있으면 협공과 첫 파열을 먼저 처리한다.
- 승리하면 남은 늑대가 물러나고 [주인공이 마지막 일격을 마무리](../Assets/_Project/Scripts/Zone/PlayerFinish.cs)한다. 왕관이 떨어진 뒤 왕과 창이 재로 흩어진다. 패배하면 [현재 복장의 주인공](../Assets/_Project/Scripts/Zone/DefeatView.cs)이 무릎을 꿇고 사라진다. 승리하면 4.5초 뒤, 패배하면 2.7초 뒤에 씬을 전환한다. 주인공도 같은 프레임에 사망하면 패배다.
>>>>>>> Stashed changes

## 4. 아트와 파일 관리

- [원화와 도안 기준](Art_Concept.md)에 맞춰 얼굴·검은 머리·체격과 발 위치를 유지한다. 체형을 비교할 때 주인공과 동화형 100%, 소형 적 60%, 일반 80%, 정예 130%, 보스 200%를 사용한다. 동화 주인공은 모두 여성형이며 헨젤과 그레텔은 자매다.
- [운영자의 방](../Assets/_Project/Art/RedHood/DealerHall.png), [여섯 카드](../Assets/_Project/Resources/VelvetFaces.png), [전투방](../Assets/_Project/Art/RedHood/TrialRooms.png), [다른 주거지와 마지막 시련](../Assets/_Project/Art/RedHood/TrialHomes.png)의 칸 순서를 보존한다. [공통 뒷면](../Assets/_Project/Resources/VelvetBack.png)과 [UI 그림 14종](VelvetArt.md)의 칸 배치도 함께 확인한다.
- [원본](../Assets/_Project/Art/Characters/ScarfHeroine8Way/Pixel152)의 대기와 [Walk](../Assets/_Project/Art/Characters/ScarfHeroine8Way/Pixel152/Walk)의 보행·부상·문 밀기를 [스프라이트 목록](../Assets/_Project/Resources/HeroineSprites.asset)에 연결했다. 새 원본으로 교체할 때는 .meta와 하위 스프라이트 ID를 유지한다. 대기는 8열, 보행은 12열 × 8행이다. 152픽셀 셀에 부츠와 장비가 포함된다. 실제 이동과 조준 입력은 연속 방향이다.
- 원본 도안이 바뀌면 PowerShell 7에서 [실신·기상 제작](../Tools/BakeCollapse152.ps1)과 [전투 제작](../Tools/BakeCombat.ps1)을 실행한다. [부위 분리](../Tools/Pixel152Parts.cs)는 원본의 색상과 좌표를 사용한다. 팔꿈치와 검의 접점, 망토에 가려진 손, 머리카락의 경계를 점검한다.
- [표시 코드](../Assets/_Project/Scripts/Common/StrideView.cs)와 [전투 프레임](../Assets/_Project/Scripts/Zone/DaggerView.cs)은 같은 배율을 쓴다. 전투 시트는 단검 8장, 후드를 올린 Crimson과 내린 CrimsonDown 두 장이다. CombatFrames.bytes를 함께 갱신한다. 종전 76픽셀용 BakeStride는 현행 동작 제작에 사용하지 않는다.
- [왕의 동작 제작](../Tools/BakeKing.ps1)은 PowerShell 7에서 실행한다. `Assets/_Project/Resources/King.png`와 `KingFrames.bytes`를 함께 갱신한다. 64픽셀이 1유닛이며 다섯 방향의 그림과 좌우 반전으로 8방향을 표현한다. 발밑이 기준점이다. 찌르기와 휩쓸기의 실제 창끝은 매 프레임 공격 판정을 따른다.
- 왕이 쓰러지는 기본 동작의 길이는 1.45초다. 진행률 80%부터 몸과 창을 한 장에 합친 소멸 그림을 초당 16장씩 재생한다. 진행률이 1에 도달해도 `Enemy.LateUpdate`가 왕관의 반짝임까지 계속 그린다. 왕을 제거하는 4.48초와 승리 화면이 끝나는 4.5초를 함께 확인한다.

## 5. 검증과 전달

[현행 UI 영상](Demo/Velvet/Interface.mp4) · [조합별 검증](Velvet.md#조합별-표본) · [이전 플레이 기록](Demo_Playtest.md)

로컬 실행 파일은 `Builds/Velvet/DongHwa.exe`, 전달용 압축 파일은 `Builds/VelvetQA/Velvet-Win64.zip`이다. 검사용 제품명 `DongHwaVelvet`은 원본 프로젝트와 저장 경로가 다르다. 빌드 산출물은 Git 추적에서 제외한다.

<<<<<<< HEAD
Unity의 **Window → General → Test Runner**에서 EditMode와 PlayMode를 각각 실행한다. 아래는 검사 대상과 수동 확인 항목이다.
=======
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
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36

| 검증 범위 | 확인할 내용 |
|---|---|
| [단검·씬 참조](../Assets/_Project/Tests/EditMode/DaggerComboTests.cs) · [카드와 지도](../Assets/_Project/Tests/EditMode/ZoneRulesTests.cs) | 연계별 타격 시점, 복장별 얼굴과 보행, 강격 해제 색상, 첫 카드 고정과 중복 방지, 양방향 문과 왕의 방 도달 여부를 살핀다. |
| [프롤로그](../Assets/_Project/Tests/PlayMode/PrologueTests.cs) · [조작과 이동](../Assets/_Project/Tests/PlayMode/DaggerPlayTests.cs) | 암전 중 스킵, 카드 뒤집기 중 초점 전환, 별도 입장 확인, 패배 후 재선택, 조준과 이동 분리, 첫 방과 재방문을 확인한다. |
| [대검과 후방 회피](../Assets/_Project/Tests/PlayMode/GreatswordPlayTests.cs) · [입력 예약](../Assets/_Project/Tests/PlayMode/PlayerBufferTests.cs) | 강격 단계별 피해와 해제, 패링 취소, 방 이동 시 예약 제거, 피격 후 0.45초 보호를 점검한다. 숲 보정이 없는 기존 시험 장면에서 대검을 유지해 앞선 두 타가 모두 명중하면 3타 접촉 기준은 첫 준비부터 1.94초다. 시뮬레이션 간격을 바꿔 한 프레임 이내 오차를 허용한다. |
| [왕의 창](../Assets/_Project/Tests/PlayMode/KingPlayTests.cs) | 오두막에서 왕 프리팹을 별도 생성한다. 직선과 부채꼴 예고, 방향 잠금, 패링과 반격 기회, 사망 시 바닥 표시 제거를 확인한다. 한 프레임에 창이 대상을 지나쳐도 한 번만 피격되어야 한다. 대검 테스트에 남은 도약 검사는 공용 늑대 보스에 해당한다. |

### 직접 플레이할 때

<<<<<<< HEAD
- 첫 카드의 위치를 여섯 곳 모두 바꿔 보고, 세 장 공개 중 연타, 취소와 패드 연결 해제를 시험한다. 일반방·왕의 방 사망과 데모 완료 뒤 모두 새 카드 여섯 장으로 시작해야 한다.
- 왕관 문 앞에서 이동 키와 입장 키를 미리 눌러 본다. 확인 전에는 입장하지 않고, 접근한 뒤 새로 누르면 들어가야 한다. 소집 중 처치, 패링 직후 처치와 동시 사망은 실제 왕의 방에서 확인한다.
- 무음 전투에서 무기와 방향이 읽히는지, 방 이동 중 충전이 풀리는지, 재입장 때 이전 방의 판정이 남지 않는지 확인한다. [공개 전 검수표](Demo_Release_QA.md)의 Windows 독립 실행과 첫 완주 관찰은 자동 검사와 별도로 진행한다.
- 전달 시 새 그림, 스크립트, 데이터, 씬과 대응하는 Unity `.meta`, 테스트와 문서를 함께 확인한다. `Library/`와 `Temp/`의 로컬 파일에 의존하지 않는다. [효과음 15개](../Assets/_Project/Resources/Sounds)와 [효과음 재생](../Assets/_Project/Scripts/Common/GameSound.cs)을 함께 전달한다. 운영자 음성은 사용하지 않는다.

## 과거 자료 · 비교용

- 기존 [프롤로그와 첫 방](Demo/Prologue.mp4)과 [전투 시연](Demo/Combat.mp4)은 녹화용으로 효과음을 다시 배치했다. 전투 시연은 연계를 보여 주기 위해 늑대의 위치와 체력을 조정했다. [8방향 비교](Demo/Combat152/README.md)와 [배경 기록](Demo/ArtSources.md)을 함께 본다.

[이전 HUD](RubyReady.png) · [피격과 쿨다운](RubyCooldown.png) · [황혼 숲 잠입](RedHood/DuskHunt.mp4) · [과거 단검 연계](MotionLab/KnifePower.gif) · [변경 기록](Change_Summary.md)

- `0af4d51`에서 이어진 과거 1라운드의 숲 탐색, 비석과 오두막 자동 회상은 삭제했다. [폐기된 잠입 실험](RedHood/Phase1.md#폐기된-잠입-실험)에 화면과 수치를 보관한다.
- `619de113`의 늑대인간 왕 도안을 참고해 현행 왕을 제작했다. 현재 무리의 도안은 [전용 시트](../Assets/_Project/Resources/PackLeaders.png)와 [제작 도구](../Tools/BakePackLeaders.ps1)를 확인한다. 과거의 검 획득 순서와 32방향 시트를 가져오면 현재 입장 흐름과 프레임 좌표가 어긋난다. 이전 테스트 수와 영상은 현행 빌드의 검증 결과에서 제외한다.
=======
| 작업일 | 완료한 화면·기능 | 확인한 씬·테스트와 결과 | 남은 문제·다음 한 가지 | 영상·파일 |
|---|---|---|---|---|
| 2026-12-13 | 단검 5연타 이후 기준 정리 | 기존 테스트 로그 확인 | 숲 방에 3종 비교 시안 배치 | [아트 가이드](Art_Concept.md) |
| 황혼 숲 HUD 반영 | 잠입·추격, 오두막 전환, 32방향 전투와 HUD | Unity 43개 통과, 1280×720 카메라 렌더 확인 | 회상 전용 장면과 동화 전환 보강 | [준비](RubyReady.png) · [피격](RubyCooldown.png) |
| 2026-12-20 | 0단계 종료 판정, 영구 기록 복구, 전역 입력 참조 정리, 방 생성 규칙 통합 | Unity EditMode 47/47, PlayMode 13/13 | 오두막 회상과 검 획득 동작 보강 | [변경 요약](Change_Summary.md) · [실내 배경](../Assets/_Project/Art/RedHood/Cottage.png) |
| 2026-12-20 | 1단계 은발 소녀의 회상, 검 획득, 동화와 문 통과 | Unity EditMode 47/47, PlayMode 26/26, 정상·스킵 녹화 | 첫 전투 대검과 패링 검수, R 결정 | [정상](RedHood/CottageFull.mp4) · [스킵](RedHood/CottageSkip.mp4) |
| 2026-12-20 | 방향별 복장·보행·전투, 오두막 전경과 창 연출, 늑대인간 무리 | Unity EditMode 48/48, PlayMode 29/29 | 2단계 대검·패링 검수와 R 결정 | [회전](RedHood/DirectionWalk.mp4) · [지휘](RedHood/PackRally.mp4) · [전경](RedHood/CottageFull.mp4) |
<<<<<<< Updated upstream
=======
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
>>>>>>> Stashed changes
