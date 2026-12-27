# 동화(同化) | 빨간 망토 데모 인수인계서

**2026-12-27 · 씬 편집과 파일 정리**　[문서 안내와 진행 단계](README.md) · [기획자 확정 사항](Demo_Decisions.md#확정된-방향) · [공개 결말 검증표](Demo_Release_QA.md#공개-필수-결말과-저장)

**Unity 6000.3.8f1 · Windows PC · 3/4 탑뷰 픽셀 액션 로그라이크**

**편집 시작**　Unity에서 **DongHwa → 씬 작업실**을 연다. [다섯 씬의 수정 위치와 폴더 안내](Scene_Editing.md) · [12월 27일 변경 요약](Change_Summary.md#2026-12-27-작업-요약) · [결말 영상](Demo/Farewell/Arena.mp4)

[20분 데모 기획](Demo_Design.md) · [결정 기록](Demo_Decisions.md) · [진행과 이야기](Story_Dungeon.md) · [전투](Combat_Design.md) · [아트](Art_Concept.md) · [로드맵](Combat_Roadmap.md) · [상자·추격과 R 성장](CrimsonHunt.md) · [세 검과 숲의 거래](BriarHunt.md) · [세 검 도입 기록](BriarHuntQA.md) · [이전 탐험 기록](Pathfinder.md) · [현행 UI와 검증](Velvet.md) · [변경 기록](Change_Summary.md)

**전투만 바로 시험할 때**　[HuntingCamp 씬](../Assets/_Project/Scenes/HuntingCamp.unity)을 열고 Play를 누른다. 단검으로 시작하며 `1`로 형태를 바꾸고 `F5`로 초기화한다. [실행본과 조작법, 전투 기록](HuntingCamp.md)을 참고한다.

## 씬 편집과 파일 정리

[씬 작업실 사용법](Scene_Editing.md) · [타이틀](Demo/SceneEditing/Title.png) · [서장](Demo/SceneEditing/Tutorial.png) · [카드](Demo/SceneEditing/TrialHall.png) · [오두막](Demo/SceneEditing/Run.png) · [사냥터](Demo/SceneEditing/HuntingCamp.png) · [숲](Demo/SceneEditing/Forest.png) · [왕의 방](Demo/SceneEditing/Crown.png)

- **편집**　다섯 씬을 직접 열거나 [씬 작업실](../Assets/_Project/Editor/SceneWorkspace.cs)에서 선택한다. 전에 열어 둔 씬에 디스크 변경 안내가 뜨면 저장하지 않은 작업을 별도로 보존한 후 다시 불러온다. 계층 창에서 수정한 위치와 그림은 씬에 저장한다. 오두막의 접근 위치와 사냥터의 충돌 위치도 배치에 따라 달라진다.
- **숲**　Run의 ZoneRun을 선택하면 [숲 편집기](../Assets/_Project/Editor/ForestLayoutEditor.cs)에서 여정 시드로 37개 방을 확인할 수 있다. 방 종류·지형·특수 장소가 같은 방에 바닥 그림과 일반 장애물의 보정값을 공유한다. 입구, 핵심 경로와 전투 목표는 보호한다.
- **폴더**　[Zone](../Assets/_Project/Scripts/Zone) 스크립트 109개를 17개 폴더로 나눴다. [Art](../Assets/_Project/Art)는 캐릭터·적·환경·UI·공용 그림을 구분한다. [사용 중단 자료](../Archive/BeforeSceneEditing)는 Unity가 읽는 Assets 밖으로 옮겼다. 필요할 때 복구할 수 있게 상대 경로와 메타데이터를 보존했다. Unity 기본 템플릿은 유지했다.
- **검증**　[검사 결과와 재현 순서](Demo_Release_QA.md#씬-편집-후-회귀-검사)에 편집 모드 119건, 플레이 모드 188건, Windows 가상 입력 6판을 기록했다. 씬을 넘길 때 카드의 제목과 장 번호가 사라지는 문제를 수정했다. [공용 글꼴](../Assets/_Project/Scripts/Common/KoreanFont.cs)은 글꼴 본체, 재질, 텍스처가 모두 남았을 때만 재사용한다.
- **로컬 실행본**　`Builds/SceneWork/Win64/DongHwa.exe`는 시험 입력 코드를 제외한 확인용 빌드다. 이전 그래픽 검수 ZIP은 이번 씬 편집 변경을 포함하지 않는다. 이 작업에서 스팀 업로드나 외부 배포는 하지 않았다.
- **커밋 범위**　`b3b0b73` 이후 새 경로와 이전 경로의 삭제를 함께 반영한다. Assets의 새 파일·폴더와 `.meta`, Archive의 보존본, Packages·ProjectSettings·Tools·Docs를 함께 확인한다. 수정 전 백업 `Builds/SceneWork/Before.tar`, 검사 로그, 실행 파일은 로컬에만 둔다.

## 2026-12-27 · 0단계 긴급 복구

기준 커밋은 `b3b0b73`이다. 그 커밋 자체에 충돌 표식이 있으므로 그대로 체크아웃하면 복구 전 상태다. [확정 방향](Demo_Decisions.md)에 따라 카드 선택형 데모와 Pixel152 8방향을 유지했다. 당시의 선택형 회상은 2단계에서 삭제했다.

- 원본의 게임 코드 7개, 테스트 2개, 문서 7개, 제작 도구 3개와 빌드 설정 1개의 충돌을 정리했다. 구버전 지휘관 로직과 중복 HUD 선언을 정리하고, 시련 종료 시 저장은 `SaveStore.RecordClear()`를 사용한다.
- 빌드 목록은 Title → Tutorial → TrialHall → Run과 별도 개발용 HuntingCamp를 활성화한다. ChessBoard는 이후 별도 보관하고 목록에서 삭제했다. 글로벌 입력 설정에 남은 누락 참조는 제거했다. [게임 입력](../Assets/_Project/Scripts/Common/GameplayInput.cs)은 Resources의 DongHwa.inputactions를 복제한다.
- 전투 시트와 좌표는 한 묶음이다. [BakeCombat.ps1](../Tools/BakeCombat.ps1)로 기본 대검과 단검을 다시 생성했다. 기본 `Art/Flash/CombatFrames.bytes`는 19,776바이트다. 34,944바이트인 이전 파일로 되돌리면 Player 초기화가 실패한다. 검 끝 좌표와 내려 쓴 두건용 시트는 새 출력과 일치했다. `BakeStride.ps1`은 과거 76px 미리보기용이다.
- 복구 전 로컬 백업은 `Builds/Recovery27/b3b0b73.tar`와 `EditorBuildSettings.before`다. 전자는 충돌을 포함한 원본이며 후자는 씬 목록이 비어 있던 작업 파일이다. 둘 다 참고용이다. Builds 폴더는 Git에 포함되지 않는다.

## 5단계 인계와 다음 작업

| 항목 | 현재 구현 | 공개 전 할 일 |
|---|---|---|
| 결말 · 결정 05·37·42·43 | 왕의 방에서 마지막 무기 → 빨간 망토 유령의 인사 → 본모습의 모험가 몸으로 흡수 → 결과. 패링 전용 결말은 없다. | 재도전은 새 카드 선택, 타이틀은 첫 화면, 종료는 확인 뒤 앱 종료로 연결된다. [검수표](Demo_Release_QA.md#공개-필수-결말과-저장)로 실기에서 재확인한다. |
| Windows 그래픽 · 결정 44 | Direct3D 12 우선. 종료 버퍼 경고 해결. 일반 실행의 진단 정보 조회 경고는 남아 있다. | [동일 조건 재검사](Demo_Release_QA.md#그래픽-로그-재검사)로 다른 GPU와 엔진 패치를 비교한다. |
| 기록 · 결정 38 | 승리 1회당 완료 횟수 +1. 패배·동시 사망·포기에는 증가하지 않음 | 판 진행은 완료 횟수만 보존한다. 결과 조작으로 중복 증가하지 않는지 확인한다. 판별 기록·기록관·이어하기는 후속이다. |
| 상자 · 결정 22 | [도축장 사슬과 상자](Demo_Progression.md#도축장과-상자-추첨)의 보상 순번 분리 완료 | 여정 시드 8에서 사슬·20골드 어느 쪽도 첫 세 상자는 쌍월 → 달무리 → 쇄도, 모두 일반이다. 사슬 기술서는 레어다. |

**3단계 확인 방법**　[8방향 동작 비교](Demo/Carry/Index.html)를 브라우저에서 연다. 옆걸음과 뒷걸음을 재생하고 얼굴과 손을 확대한다. [실제 장면과 검사 기록](#3단계-그래픽-검수)을 함께 본다.

**다음 작업**　[씬 편집 후 회귀 검사](Demo_Release_QA.md#씬-편집-후-회귀-검사)를 확인하고 수정한 배치가 저장·재열기 후 유지되는지 살핀다. Windows 일반 실행에서 해상도와 패드, 음향, 저장과 재실행을 점검한다. 초행자 관찰과 Steam 비공개 설치 검증은 [공개 전 검수표](Demo_Release_QA.md)를 따른다. 외부 배포 전 회사명과 제품명, 데모 App ID, 한글 글꼴과 아트 사용 권한을 확인한다. 회사·제품명은 저장 경로와 설정을 바꾸므로 이전 방침 없이 변경하지 않는다.

[다음 세션 체크리스트](Combat_Roadmap.md#다음-세션-체크리스트)와 아래 네 가지 진입 경로를 함께 본다. 공개 설정은 **운영자에게서 카드 세 장을 뽑고, 제단에서 검을 확정해 빨간 망토로 동화한 뒤 왕의 방을 찾는 한 편**이다. 왕을 쓰러뜨리면 힘 전수 후 결과 화면에서 선택을 기다린다. 재도전하면 카드 선택으로 돌아간다. 패배하면 전수 없이 2.7초 뒤 카드 선택으로 복귀한다. 20분은 초회 완주 목표이며 실제 완주 시간은 별도로 측정한다.

[동화 해제](Demo/OffHood.png) · [후방 회피](Demo/Backstep.png) · [단검](Demo/Dagger.png) · [대검](Demo/FieldStrike.png) · [프롤로그 영상](Demo/Prologue.mp4) · [카드 선택](Demo/Velvet/Hand.jpg) · [눈을 뜨기 전](Demo/Altar/Sleep.png) · [제단 발견](Demo/Altar/Discovery.png) · [흰빛](Demo/Altar/Weave.png) · [동화 직후](Demo/Altar/Reveal.png) · [전투방](Demo/Velvet/Hud.jpg) · [현행 8방향](Demo/Carry/Directions.png) · [보행 재생](Demo/Carry/Index.html)

## 1. 프로젝트를 열고 확인하는 순서

Unity Hub에서 저장소 루트를 열고 [에디터 버전](../ProjectSettings/ProjectVersion.txt)을 맞춘다. 에디터는 마지막 작업 씬을 유지한다. 처음부터 플레이하려면 씬 작업실에서 Title을 연다. 카드가 어느 자리에 있든 첫 공개만 빨간 망토다. 두 번째와 세 번째 이야기는 서로 겹치지 않게 뽑고 공개 순서를 화면 아래에서 확인한다.

| 확인 대상 | 시작할 씬 | 예상 결과 |
|---|---|---|
| 첫 실행 | [Title](../Assets/_Project/Scenes/Title.unity) | 타이틀에는 ‘동화’만 표기한다. 처음에는 서장부터 시작하고 카드 선택에 도달한 뒤에는 도입 건너뛰기도 선택할 수 있다. |
| 서장 | [Tutorial](../Assets/_Project/Scenes/Tutorial.unity) | 이미 추격을 따돌린 주인공이 왼팔을 감싸고 홀로 걷는다. 발견 순간 `!`가 뜬다. 성한 오른손으로 석문을 조금 밀고 틈을 지나 실내에서 쓰러진다. 약 3초간 암전된 뒤 한 번 깜빡이며 눈을 뜬다. 주인공 주변만 밝아져 회복한 팔을 본다. 두 번의 노크에 맞춰 방이 드러나고 운영자와 말풍선으로 대화한다. |
| 카드 조작과 재도전 | [TrialHall](../Assets/_Project/Scenes/TrialHall.unity) | 직접 열거나 전투에서 돌아오면 여섯 장이 모두 뒷면인 테이블부터 보인다. 세 번 골라 공개하고 입장을 따로 확정한다. |
| 오두막과 전투 | [Run](../Assets/_Project/Scenes/Run.unity) | 여정이 없으면 개발용 데모로 시작한다. 기본형의 눈 뜨기와 좌우 탐색, 위쪽 느낌표를 본 뒤 제단에 접근한다. [세 검 중 하나](RedHood/Phase1.md#제단-동화-검수)를 확정하면 즉시 클로즈업과 흰빛 동화가 시작된다. 완료 후 북문이 열린다. |

**도입 스킵**　외부 장면이나 실신·각성을 건너뛰면 운영자 설명으로 간다. 설명 중에 건너뛰면 카드 선택으로 간다. 대사 넘김 입력과 건너뛰기 입력을 구별한다. 새 판의 순서를 정하는 세 번의 선택은 생략하지 않는다.

### 공개 설정과 개발용 전체 진행

[TrialHall 컴포넌트](../Assets/_Project/Scripts/Hub/TrialHall.cs)의 두 필드는 서로 독립적이다. 공개할 빌드를 확인하기 전에 **둘 다 켬**으로 맞춘다.

| 필드 | 켬 | 끔 |
|---|---|---|
| `redHoodFirst` | 첫 선택 위치와 무관하게 첫 카드는 빨간 망토다. | 여섯 이야기 모두 첫 카드가 될 수 있다. |
| `endDemoAfterFirst` | 첫 장을 완료하면 데모가 끝난다. | 세 장을 뽑은 차례대로 진행하고 마지막 시련의 주인에게 도전한다. |

[추첨과 여정](../Assets/_Project/Scripts/Common/TrialDeck.cs)의 `TrialDeck`은 공개할 순서를 섞고 이미 사용한 자리를 잠근다. `TrialJourney`는 순서와 진행 중인 장, 결과와 시드를 다음 씬에 넘긴다. 전체 진행에서는 새 Run마다 체력과 슬롯, 기술 대기 시간을 초기화한다. 다른 다섯 주거지와 마지막 시련의 배경이 있어도 전투는 공용 시제품을 쓴다. [설정별 검증](Demo_Decisions.md#공개-데모와-개발용-설정)은 데모 완주와 구분한다.

## 2. 현재 조작

[입력 액션](../Assets/_Project/Resources/DongHwa.inputactions) · [카드 테이블](../Assets/_Project/Scripts/Hub/CardTable.cs) · [주인공](../Assets/_Project/Scripts/Zone/Player/Player.cs)

| 동작 | 키보드·마우스 | 게임패드 |
|---|---|---|
| 도입·설명 건너뛰기 | Space 또는 Esc | Start |
| 대사 넘기기 | 클릭, F 또는 Enter | A |
| 카드 초점 | 마우스, A·D 또는 좌우 방향키 | 왼쪽 스틱 또는 십자키 좌우 |
| 한 장 선택·마지막 입장 확정 | 해당 카드 또는 입장 버튼 클릭, F 또는 Enter | A |
| 카드 선택 중 타이틀 복귀 | Esc 또는 타이틀 문구 클릭 | B |
| 제단 조사 / 선택 이동 | F·Enter / ← → 또는 A·D | RB / 방향키·왼쪽 스틱 |
| 확정 / 취소 | F·Enter 또는 검 그림 클릭 / Esc | A·RB / B |
| 이동·조준 | WASD, 마우스 위치 | 왼쪽 스틱, 오른쪽 스틱 |
| 기본 공격 | 좌클릭 연타 또는 유지 | X |
| 망토 정면 패링·기본형 후방 회피 | 우클릭 | B |
| 숲에서 망토 방향 구르기 | 이동 방향 + Space | 왼쪽 스틱 + A |
| 망토 장착 기술·기본형 회수 베기 | R | Y |
| 동화 해제·다시 선택 | 1 | 십자키 왼쪽 |
| 가장 가까운 물건 한 개 줍기 · 붉은 천의 유품 조사 | F (Enter 제외) | RB |
| 숲의 거래 참여·거절 | F 또는 Enter · 우클릭 | RB · B |
| 숲에서 왕의 방 입장·상점 방문 | F 또는 Enter | RB |
| 전투 종료 후 R 기술 교체 | Q | LB |
| 전투 후 유물 확인·페이지 이동 | Tab, 방향키·휠·양옆 화살표 | 보기 버튼, 십자키·스틱 |
| 기술 장착·상점 구매 확정 | 클릭, F 또는 Enter | A |
| 숲 지도 열기·닫기 | M | 오른쪽 스틱 누르기 |
| 지도에서 방 확인 | 마우스 또는 방향키 | 십자키 |
| 오두막·숲 일시정지 | Esc | Start |

- **빨간 망토**　[강격](../Assets/_Project/Data/Skills/RedHood_Greatsword.asset)은 0·0.55·1.15초에 1·2·3단계가 된다. 누르고 있으면 3단계에서도 기다리고 놓은 단계로 내려찍는다. 재사용 대기는 4초다. 숲과 왕의 방에서 패링 유효 시간은 대검 0.22초, 한손검 0.255초, 쌍검 0.18초다. 반격 입력은 한손검 1.35초, 나머지 두 검 0.95초다. [전투 수치](Combat_Design.md#검별-패링과-반격)를 따른다. 기본 공격은 횡베기, 올려베기, 내리찍기로 이어진다. 강격은 사거리와 전체 폭이 함께 커진다. 충전 중 패링으로 취소하면 재사용 대기를 쓰지 않는다. 쌍월도 세 단계로 충전한다. 달무리와 쇄도는 즉시 발동한다.
- **기본형**　회피는 이동 키와 상관없이 조준 반대로 0.2초 동안 최대 3유닛 이동한다. 벽 가까이에서 이동과 시선이 뒤집히지 않는지 본다. [단검 3연타](../Assets/_Project/Scripts/Zone/Combat/DaggerCombo.cs)는 최대 2.10유닛 전진해 적 앞에서 찌르고, 올려찬 다음 발을 디디며 짧게 찌른다. 3타 명중 후 0.48초 안에 R로 [강화 회수 베기](../Assets/_Project/Scripts/Zone/Player/PlayerMelee.cs)를 쓸 수 있다.
- **형태 전환**　세 장은 이야기 순서를 정한다. [숲과 왕의 방](WildWoods.md)에서는 1로 첫 슬롯과 기본형 사이를 자유롭게 바꾼다. 체력을 공유하고 방어와 기술의 재사용 대기는 전환해도 유지된다. 제단에서 확정한 검은 단검을 쓴 뒤에도 유지된다. 동화 후 오두막에서 같은 형태를 다시 선택할 때는 [기존 20초 규칙](../Assets/_Project/Scripts/Zone/Player/HeroSlots.cs)을 적용한다.

### 빨간 망토의 진실

오두막에는 식은 벽난로와 부서진 식탁, 말라붙은 피가 남았다. 주인공은 소녀의 힘을 빌린 채 집을 나선다. 왕에게 복수하면 소녀가 온전한 힘을 건네고 주인공의 의식 깊은 곳에서 잠든다. 대사는 없다. 마지막 무기에서 빨간 망토의 유령이 나와 한 번 끄덕인 뒤 본래 모험가의 몸으로 흡수된다. 구체적인 기억의 표현은 [이야기 기획](Story_Dungeon.md)을 따른다.

## 3. 구현 상태와 다음 작업

| 영역 | 현재 동작과 관련 파일 | 다음 작업 |
|---|---|---|
| 외부와 운영자 | [입장](../Assets/_Project/Scripts/Tutorial/TutorialIntro.cs) → [시련의 방](../Assets/_Project/Scripts/Hub/TrialHall.cs) → [세 장 선택](../Assets/_Project/Scripts/Hub/CardTable.cs)과 첫 이야기까지 진행한다는 안내 | 일반 재생과 스킵, 장치 변경, 화면비별 카드 정렬과 선택 영역을 확인한다. 운영자가 설명하는 전체 탈출 조건과 공개 데모 범위를 구분한다. |
| 오두막과 첫 교전 | [진행 제어](../Assets/_Project/Scripts/Zone/Flow/ZoneRun.cs)에서 [제단](../Assets/_Project/Scripts/Zone/Cottage/CottageCutscene.cs)을 시작한다. 흰빛이 가득 찰 때 첫 슬롯과 검을 적용한다. 첫 방에 늑대 한 마리, 두 번째 방에 네 마리, 갈림길에 다섯 마리가 등장한다. 상자 추격까지 합하면 한 번에 최대 열두 마리가 싸운다. | 첫 등장 위치와 형태별 방어 안내를 맞추고 2단계 강격을 골라 쓸 수 있는지 본다. [재생 안내](RedHood/Phase1.md)를 참고한다. |
| 탐험 | [지도 생성](../Assets/_Project/Scripts/Zone/Map/TrialMap.cs)과 [전체 지도](../Assets/_Project/Scripts/Zone/Map/TrailChart.cs)를 사용한다. 빨간 망토에는 교전 34곳, 우물가 빈터·상점·왕의 방 각 1곳을 합한 37개 방이 생긴다. [문 표식](../Assets/_Project/Scripts/Zone/Map/PassageView.cs)에 발견된 길과 남겨 둔 드롭을 표시한다. 왕관은 왕과 인접한 방에 도착해야 보인다. | 초행자의 경로 선택과 실제 소요 시간을 확인한다. |
| 성장 | [여섯 곳의 바닥 유물과 상자 기술](../Assets/_Project/Scripts/Zone/Rewards/ZoneLoot.cs), [송곳니](../Assets/_Project/Scripts/Zone/Encounters/WoodsFang.cs), [보관·승급](../Assets/_Project/Scripts/Zone/Combat/SkillGrowth.cs)을 연결했다. | [진행 설계](Demo_Progression.md)에 따라 상자 재방문, 유물 중복과 기술 교체·승급, 승패 후 초기화를 확인한다. |
| 왕 | 빨간 망토의 [왕 프리팹](../Assets/_Project/Prefabs/Boss.prefab)에 [Enemy.SetKing](../Assets/_Project/Scripts/Zone/Enemies/Enemy.cs)을 적용한다. 왕관·철갑·망토를 갖추고 양손으로 창을 든다. 입장 후 승패까지 문이 닫힌다. | [결전 검수](Demo_Boss.md)에 따라 창끝과 판정, 정면 패링으로 끊긴 자세, 늑대 소집과 결말을 확인한다. |
| 승패·기록 | 승리 시 [저장 파일](../Assets/_Project/Scripts/Common/SaveSystem.cs)에 누적 완료 횟수를 한 번 기록한다. 버전과 저장 시각은 파일 관리용이다. [결과 메뉴](../Assets/_Project/Scripts/Zone/Ending/DemoEnding.cs)에서만 재도전·타이틀·종료를 선택한다. | 저장 실패가 나도 선택할 수 있다. 앱 종료 후 진행 중인 판은 이어지지 않는다. |

### 지도와 전투를 수정할 때

- 빨간 망토에서는 [방별 편성](../Assets/_Project/Scripts/Zone/Encounters/WoodsEncounter.cs)으로 적의 조합, 등장 순서와 골드를 정한다. [역할별 동작](../Assets/_Project/Scripts/Zone/Enemies/EnemyPack.cs)과 왕의 전투를 구분한다. 다른 이야기에는 공용 시제품 지도를 사용한다.
- 첫 세 전투방을 지나 좌우에서 직행 또는 정예 우회를 고른다. 핏빛 도축장에서 합류해 야영지를 통과한다. 상점은 선택 경로다. 잊힌 공동묘지 너머의 여섯 끝자락은 왕의 방 하나, 정예 한 곳, 제단 한 곳, 약초 회복처 두 곳, 우물가 빈터 한 곳으로 구성한다. 정리한 방을 다시 지나도 적은 부활하지 않는다.
- [전체 지도](../Assets/_Project/Scripts/Zone/Map/TrailChart.cs)는 방문한 방과 바로 이웃한 방만 보여 준다. 청록색 실선은 지나온 길, 금색 점선은 아직 걷지 않은 길이다. 붉은 마름모는 현재 위치, 흰 괄호는 살펴보는 방, 작은 금색 마름모는 남은 전리품이다. 왕관은 인접한 방에 도달해야 보인다. 마우스·방향키·십자키로 살펴봐도 이동하거나 새 방을 발견하지 않는다.
- 왕관 문에 1.36유닛 이내로 접근하면 되돌아올 수 없다는 경고와 현재 체력이 뜬다. **F·Enter 또는 패드 RB**를 새로 눌러 들어간다. 확인 전에는 물러나 막다른 방에서 회복할 수 있다. 왕의 방은 아래쪽 중앙에서 시작한다.
- 할머니의 집은 체력 18, 심층 약초 회복처는 각각 24, 버려진 제단은 25를 처음 한 번 회복한다. 정리한 방에서 Tab 또는 패드 보기 버튼으로 유물을 열람한다. 지휘관 드롭을 포함한 바닥 보상은 가까이 가서 등급·이름·효과를 확인한 후 F 또는 패드 RB를 새로 눌러 하나씩 줍는다. 상점에서는 상인에게 접근해 F·Enter 또는 패드 RB를 누른다.
- [상자](../Assets/_Project/Scripts/Zone/Scenery/WoodProps.cs)는 초입·상점·왕의 방을 제외한 34개 방에 한 개씩 있다. 플레이어가 부수면 R 기술 하나가 떨어지고 40% 확률로 [한 방향에서 15~20마리](../Assets/_Project/Scripts/Zone/Encounters/WoodsPursuit.cs)가 합류한다. 추격 중에는 이미 정리한 방도 `Open`이 거짓이다. `Cleared`는 첫 정리 보상을 다시 지급하지 않도록 보존한다.
- 기획상 첫 세 상자에서 쌍월·달무리·쇄도를 한 번씩 받는다. 같은 종류는 상위 등급으로 갱신하고 나머지는 5골드로 바꾼다. 유물·첫 송곳니로 얻은 R 슬롯 경험치와 등급은 기술을 바꿔도 유지된다.
- [도축장 사슬](../Assets/_Project/Scripts/Zone/Sites/SiteVisit.cs)은 `ChainSkill`로 레어 기술서를 고른다. [상자](../Assets/_Project/Scripts/Zone/Rewards/ZoneLoot.cs)만 `DrawSkill`로 후보와 순번을 소비한다. 두 경로를 합치면 첫 세 기술과 레어 등장 시점이 바뀐다.
- [대장간과 이야기 장소](Demo_Progression.md#오두막-밖의-장소와-각성)를 구분한다. 시작 오두막은 필수 무기 선택, 숲속 할머니의 집은 식사·골드 선택이다. 숲의 사냥꾼의 야영지와 개발 전용 HuntingCamp도 별개다.

### 왕의 공격과 마지막 장면

- [KingBattle](../Assets/_Project/Scripts/Zone/King/KingBattle.cs)이 체력 2,100과 공격 순서를 관리한다. 찌르기는 준비 1.05초 중 0.55초, 휩쓸기는 준비 0.95초 중 0.50초에 방향을 고정한다. [바닥 표시](../Assets/_Project/Scripts/Zone/King/KingTell.cs)와 [창끝](../Assets/_Project/Scripts/Zone/King/KingView.cs)은 같은 기준점과 진행률을 쓴다. 일반 타격으로는 왕을 경직시키지 못한다. 정면 패링 성공 시 1.25초간 무릎을 꿇는다.
- [왕의 단계 전환](../Assets/_Project/Scripts/Zone/King/KingPhases.cs)은 60%에서 늑대 협공과 지면 파열로 이어진다. 첫 파열 뒤 25% 이하면 왕관이 깨지고 연속 돌진과 지면 파열을 번갈아 쓴다. 첫 돌진을 쳐내면 후속 돌진이 취소된다. 한 번에 두 체력선을 지나도 살아 있으면 협공과 첫 파열을 먼저 처리한다.
- 승리하면 남은 늑대가 물러나고 [주인공이 마지막 일격을 마무리](../Assets/_Project/Scripts/Zone/Player/PlayerFinish.cs)한다. 왕관이 떨어진 뒤 왕과 창이 재로 흩어진다. 패배하면 [현재 복장의 주인공](../Assets/_Project/Scripts/Zone/Ending/DefeatView.cs)이 무릎을 꿇고 사라진다. 승리하면 전수 후 결과에서 기다린다. 패배하면 2.7초 뒤에 카드로 복귀한다. 주인공도 같은 프레임에 사망하면 패배다.

## 4. 아트와 파일 관리

- [원화와 도안 기준](Art_Concept.md)에 맞춰 얼굴·검은 머리·체격과 발 위치를 유지한다. 체형을 비교할 때 주인공과 동화형 100%, 소형 적 60%, 일반 80%, 정예 130%, 보스 200%를 사용한다. 동화 주인공은 모두 여성형이며 헨젤과 그레텔은 자매다.
- [운영자의 방](../Assets/_Project/Art/RedHood/DealerHall.png), [여섯 카드](../Assets/_Project/Art/Interface/Resources/VelvetFaces.png), [전투방](../Assets/_Project/Art/RedHood/TrialRooms.png), [다른 주거지와 마지막 시련](../Assets/_Project/Art/RedHood/TrialHomes.png)의 칸 순서를 보존한다. [공통 뒷면](../Assets/_Project/Art/Interface/Resources/VelvetBack.png)과 [UI 그림 14종](VelvetArt.md)의 칸 배치도 함께 확인한다.
- [원본](../Assets/_Project/Art/Characters/ScarfHeroine8Way/Pixel152)의 대기와 [Walk](../Assets/_Project/Art/Characters/ScarfHeroine8Way/Pixel152/Walk)의 보행·부상·문 밀기를 [스프라이트 목록](../Assets/_Project/Art/Characters/Resources/HeroineSprites.asset)에 연결했다. 새 원본으로 교체할 때는 .meta와 하위 스프라이트 ID를 유지한다. 대기는 8열, 보행은 12열 × 8행이다. 152픽셀 셀에 부츠와 장비가 포함된다. 프롤로그와 부상, 문 밀기는 이 원본을 유지한다. Run과 HuntingCamp의 일반 대기·보행은 별도 [장비별 시트](../Assets/_Project/Art/Characters/Resources/Carry)를 쓴다. 실제 이동과 조준 입력은 연속 방향이다.
- 원본 도안이 바뀌면 PowerShell 7에서 [실신·기상 제작](../Tools/BakeCollapse152.ps1)과 [전투 제작](../Tools/BakeCombat.ps1)을 실행한다. [부위 분리](../Tools/Pixel152Parts.cs)는 원본의 색상과 좌표를 사용한다. 팔꿈치와 검의 접점, 망토에 가려진 손, 머리카락의 경계를 점검한다.
- PowerShell 7에서 `./Tools/BakeCombat.ps1 -Carry`로 19장과 같은 이름의 위치표를 함께 만들고 [비교 화면 생성](../Tools/PreviewCarry.ps1)을 실행한다. 비교 화면은 저장소의 그림을 직접 읽으므로 HTML만 옮기면 안 된다. 정지 비교표는 `./Tools/BakeCombat.ps1 -Carry -Proof -OutputDirectory Builds/Phase3`로 만든 Proof.png를 확인하고 교체한다.
- Gait 뒤 첫 숫자는 0 기본형, 1~3 후드 착용 대검·한손검·쌍검, 4~6 후드 내림의 같은 순서다. 끝 숫자는 0 기본, 1 첫 각성, 2 공명다. 기본형은 00만 쓴다. 각 시트의 0~7번은 대기, 8~199번은 보행, 200~223번은 방향별 머리·상체와 검·하체다.
- [표시 코드](../Assets/_Project/Scripts/Common/StrideView.cs)와 [전투 프레임](../Assets/_Project/Scripts/Zone/Combat/DaggerView.cs)은 같은 배율을 쓴다. 전투 시트는 단검 8장, 후드를 올린 Crimson과 내린 CrimsonDown 두 장이다. CombatFrames.bytes를 함께 갱신한다. 종전 76픽셀용 BakeStride는 현행 동작 제작에 사용하지 않는다.
- [왕의 동작 제작](../Tools/BakeKing.ps1)은 PowerShell 7에서 실행한다. `Assets/_Project/Art/Enemies/Resources/King.png`와 `KingFrames.bytes`를 함께 갱신한다. 64픽셀이 1유닛이며 다섯 방향의 그림과 좌우 반전으로 8방향을 표현한다. 발밑이 기준점이다. 찌르기와 휩쓸기의 실제 창끝은 매 프레임 공격 판정을 따른다.
- 왕이 쓰러지는 기본 동작의 길이는 1.45초다. 진행률 80%부터 몸과 창을 한 장에 합친 소멸 그림을 초당 16장씩 재생한다. 진행률이 1에 도달해도 `Enemy.LateUpdate`가 왕관의 반짝임까지 계속 그린다. 승리 후에도 방과 시점을 유지한다. 약 4.48초에 왕관이 사라질 때는 검에서 나온 유령이 인사하는 중이다.

## 5. 검증과 전달

**최종 확인본**　[씬 정리 후 검사](Demo_Release_QA.md#씬-편집-후-회귀-검사)에서 편집 119건과 플레이 188건이 모두 통과했다. Windows 시험판에서 가상 입력 6판을 완료했고 시험 코드를 뺀 확인본의 빌드도 성공했다. 아래 단계별 실행 파일과 검사 건수는 각 시점의 기록이다.

### 그래픽 경고 후속 검수

**씬 정리 전 그래픽 검수본**　`Builds/GraphicsQA/Unpacked/DongHwa/DongHwa.exe`를 실행한다. 이 시점의 전달 후보는 `Builds/GraphicsQA/DongHwa-Demo-Win64.zip`이다. 압축을 전부 풀고 실행한다. 기존 `Builds/Phase5`는 수정 전 비교용이다. 빌드와 로그는 로컬에만 남으며 검증용 복사본과 진단 라이브러리는 배포하지 않는다.

**2026-12-27 결과**　[결정 44](Demo_Decisions.md#확정된-방향)를 적용했다. 엔진은 6000.3.8f1, Windows 그래픽은 자동 선택을 유지한다. 일반 실행에서 RTX 5070 Ti가 Direct3D 12, 기능 수준 12.2로 초기화됐다. 진단용 배치 실행은 강제 옵션 없이 11을 선택했으므로 12 경로는 `-force-d3d12`로 별도 확인했다.

| 현상 | 원인과 검증 | 현재 상태 |
|---|---|---|
| 종료 시 `GarbageCollector disposing of ComputeBuffer` | 2D Animation 13.0.4가 첫 씬에서 만든 뼈대 변형용 예비 버퍼가 종료까지 남음 | 해결. 두 그래픽 방식과 배포 후보의 정상 종료에서 0건 |
| 시작 시 `d3d12: failed to query info queue interface (0x80004002)` | Unity가 게임 어셈블리를 불러오기 전에 추가 진단용 인터페이스를 조회함 | 일반 빌드에서 1건 유지. 검증 레이어가 켜진 별도 복사본에서는 0건 |

**버퍼 원인 분리**　수정 전 Windows 빌드의 `RuntimeInitializeOnLoads.json`에 `GpuDeformationSystem.CreateFallbackBuffer`가 등록돼 있었다. 패키지의 `Runtime/BatchedDeformation/GpuDeformationSystem.cs`가 첫 씬 로드 뒤 `s_FallbackBuffer`를 만든다. 이 프로젝트에는 SpriteSkin이 없어 변형 관리자의 정리 경로를 타지 않았다. 타이틀 종료 직전 유효한 버퍼 한 개를 관측했다. 원소 64개, 원소당 64바이트다. 같은 진단 실행 파일에서 이 버퍼만 종료 직전에 해제하자 11과 12 모두 경고가 없어졌다. `D11.log`·`D11Released.log`, `D12.log`·`D12Released.log`가 비교 기록이다.

**수정 범위**　스크립트·에셋·다른 패키지에서 의존하지 않는 `com.unity.2d.animation`만 [패키지 목록](../Packages/manifest.json)에서 제거하고 [잠금 파일](../Packages/packages-lock.json)을 갱신했다. 기본 애니메이션 모듈과 픽셀 캐릭터, URP 설정은 그대로다. 출시 후보에서 예비 버퍼 초기화 등록과 `Unity.2D.Animation.Runtime.dll`·`Unity.2D.IK.Runtime.dll`이 빠졌다. 내부 함수 호출은 원인 분리용 복사본에만 사용했다. 추후 SpriteSkin을 도입할 때는 패키지를 다시 설치한 뒤 종료 로그를 재검사한다.

**Direct3D 12 조사**　[Microsoft의 ID3D12InfoQueue 문서](https://learn.microsoft.com/en-us/windows/win32/api/d3d12sdklayers/nn-d3d12sdklayers-id3d12infoqueue)는 조회 성공에 디버그 레이어가 필요하다고 설명한다. [Unity의 Windows 진단 절차](https://docs.unity.com/en-us/engine/6000.3/manual/platform-specific/windows/develop/troubleshoot-gpu-crash)와 [동일 메시지에 대한 Unity 기술 답변](https://discussions.unity.com/t/unity-6-3-windows-player-crashes-on-alt-tab-when-discord-is-running-d3d12-case-in-129682/1702606?page=2)을 대조했다. 일반 실행에서는 조회 직후 Direct3D 12 초기화와 타이틀 표시가 성공했다. 로그를 숨기거나 검증 레이어를 배포본에 켜지 않았다.

| 실행 조건 | 정보 대기열 경고 | `Builds/GraphicsQA` 아래 근거 |
|---|---|---|
| Unity 6000.3.8f1 및 별도 6000.3.13f1 일반 창 | 각각 1건 | `Normal8.log`, `Normal13.log` |
| 검증 DLL만 추가 | 1건 | `WithLayer.log` |
| DLL 없이 디버그 옵션만 추가 | 1건과 활성화 실패 | `NoLayer.log` |
| 같은 버전의 DLL과 디버그 옵션 함께 사용 | 0건 | `WithDebug.log`, `DebugWindow.log` |
| 최종 압축 해제본을 마우스로 실행해 타이틀에서 종료 | 1건 | `FinalPlayerGraphics.log`에 초기화·경고·종료 부분 보존 |

엔진 6000.3.13f1은 복사본만 업그레이드했다. 동일 증상이 남아 원본 엔진과 입력 패키지 등의 버전을 유지했다. 확인한 6000.3 계열의 공개 변경 내역에서 이 메시지의 수정 버전을 특정하지 못했다. 다음 패치 검토 때는 일반 실행 로그를 먼저 대조한다.

**검사 결과**　Unity 편집 127개와 Direct3D 12 플레이 186개를 통과했다. 실패·건너뜀 0개다. `Edit.xml`, `PlayDX12.xml`을 참조한다. 에디터의 `PlayDX12.log`에 업로드 버퍼 크기 안내가 두 번 있었다. 아래 두 Windows 플레이 로그와 최종 타이틀에서는 재현되지 않았다.

- `PlayerDX12.log`와 `PlayerDebug.log`는 각각 가상 입력으로 첫 교전에서 패배한 뒤 5회 완주했다. 단검과 세 검, 재도전, 타이틀 복귀, 누적 5회 저장 및 종료 코드 0을 확인했다. 두 실행 모두 종료 버퍼 경고와 장치 오류는 없었다. 디버그 레이어를 켠 실행에서 그래픽 검증 오류도 없었다.
- 검증용 프로젝트의 Assets·Packages·ProjectSettings 1,678개를 원본과 비교했다. 한 파일의 줄바꿈 외에 차이가 없었다. [배포 도구](../Tools/PackageDemo.ps1)는 시험 입력·그래픽 진단 코드와 디버그 DLL을 거절한다. 최종 ZIP 193개 항목이 빌드 파일과 일치한다. 크기는 359,419,110바이트, SHA-256은 `CEAB103C3B60841A32C1FD515A19E8985EDCC651E0705DF0715AAF9A87A4D7C0`이다.
- 최종본도 이 PC에서 음향 출력 장치 초기화에 실패했다. 실제 음량·효과음 검수와 다른 GPU에서의 동작은 [공개 전 검수표](Demo_Release_QA.md)에 남겼다.

### 5단계 플레이테스트

**이전 실행본**　아래는 그래픽 경고 수정 전의 5단계 기록이다. 이후 [그래픽 검수본](#그래픽-경고-후속-검수)을 거쳐 [씬 편집 반영본](#씬-편집과-파일-정리)을 만들었다.

**결말**　[왕의 방](Demo_Boss.md)과 전투 카메라를 유지한다. 승리 약 2초 뒤 마지막 일격을 마무리한 주인공이 [본모습](../Assets/_Project/Scripts/Zone/Player/PlayerFinish.cs)으로 돌아온다. [마지막 무기](Demo/Farewell/World03_Sword.png)가 떠오르면 은발에 붉은 두건을 쓴 유령이 나타난다. [감사 인사](Demo/Farewell/World04_Bow.png) → [접근](Demo/Farewell/World05_Flight.png) → [가슴으로 흡수](Demo/Farewell/World06_Transfer.png) → [남은 모험가](Demo/Farewell/World07_Hero.png) 순이다. 대사와 별도 회상은 없다. [연출 코드](../Assets/_Project/Scripts/Zone/Ending/SwordFarewell.cs) · [원화 재제작](Demo/ArtSources.md#왕의-방과-빨간-망토의-유령)

[전수 영상 · 무음 9.8초](Demo/Farewell/Arena.mp4)는 별도의 Unity 장면 검사로 촬영했다. 1280×720, 초당 30장이다. 이 촬영에서만 왕의 방으로 바로 이동하고 위치와 왕의 남은 체력을 조정해 마지막 대검 공격부터 재현했다. 그래서 영상의 클리어한 방 수는 1개다.

**판정과 조작**　제단에서 정한 검은 이번 판에 고정된다. [지연 공격](../Assets/_Project/Scripts/Zone/Blades/BriarArts.cs)은 공격 당시 형태를 보존한다. 단검으로 바꾼 뒤 대검의 추가타로 승리하면 대검에서 유령이 나온다. [결과 화면](../Assets/_Project/Scripts/Zone/Ending/DemoEnding.cs)은 승리 약 7.65초 뒤 나타나며 약 8.7초 뒤부터 새 입력을 받는다. 누르고 있던 확인 입력은 한 번 놓아야 한다. 방향키·WASD·패드 방향키·왼쪽 스틱으로 고르고 Enter·Space·패드 A·클릭으로 확정한다. 재도전은 새 카드 여섯 장, 타이틀은 첫 메뉴로 간다. [종료 확인](Demo/Farewell/Exit.png)의 기본 선택은 돌아가기다. Esc·패드 B로 취소할 수 있다.

**직접 확인한 구간**　제품 이름과 설정을 분리한 1280×720 Windows 창에서 타이틀, 서장과 운영자, 오른쪽 끝부터 카드 세 장을 마우스로 선택해 첫 시련에 들어가는 과정을 확인했다. 첫 장은 빨간 망토, 이후 피리 부는 사나이와 잭과 콩나무였다. 이동 키를 길게 누르는 조작을 안정적으로 재현할 수 없어 직접 플레이는 오두막까지 진행했다.

**수정 후 재검사**　첫 [이동 안내](Demo/Farewell/FirstControls.png)에 이동 키나 왼쪽 스틱을 표시하고 발에서 떨어뜨렸다. [무기 선택](Demo/Farewell/Altar.png) 제목과 금색 장식의 간격을 넓혔다. 동화 후 북쪽 가시 문 안내를 남기고 일시정지에 맞춰 숨기고 복원한다. 보상·거래 안내는 재지정한 좌우 키를 따른다. 타이틀 종료 확인에서 왼쪽 스틱을 지원하고, 패드 조준 후 재지정한 마우스 버튼을 누르면 포인터로 조준한다. Alt+Enter로 화면 모드를 바꾸면서 선택·구매·입장까지 실행되는 문제를 막았다.

**Windows 가상 입력**　`Builds/Phase5/Path5.log`의 5승, 장식 간격 보정 후 `PathB.log`의 1패와 5승을 별도 임시 저장소에서 확인했다. 시험용 프로그램은 지도·적 상태를 읽어 가상 키보드와 패드로 실제 전투를 진행했다. 직접 체력이나 좌표를 변경하지 않았다. 아래는 두 번째 실행 기록이다.

| 시드 | 제단 선택 | 마지막 무기 | 방 | 누적 | 다음 화면 |
|---|---|---|---|---|---|
| 549004893 | 한손검 | [첫 전투 패배](Demo/Farewell/OpeningLoss.png) | 0 | 기록 없음 | [새 카드 여섯 장](Demo/Farewell/AfterLoss.png) |
| 1015394230 | 한손검 | [단검](Demo/Farewell/Blade1.png) | 13 | 1 | [키보드 재도전](Demo/Farewell/Results1.png) |
| 1799020554 | 대검 | [대검](Demo/Farewell/Blade2.png) | 14 | 2 | [패드 재도전](Demo/Farewell/Results2.png) |
| 1569697047 | 쌍검 | [쌍검](Demo/Farewell/Blade3.png) | 14 | 3 | 키보드 재도전 |
| 179063172 | 한손검 | [한손검](Demo/Farewell/Blade4.png) | 16 | 4 | 타이틀 → 서장 건너뛰기 |
| 1819635195 | 쌍검 | 쌍검 | 14 | 5 | 확인 후 앱 종료 |

각 승리에서 3.2초 무렵 보이는 검의 이름과 그림 열을 확인했다. 4.75초 무렵에는 검이 사라지고 유령이 끄덕인다. 결과 네 항목을 대조하고 저장 파일을 다시 열어 5회를 확인했다. 두 실행 모두 종료 코드 0이었다. 1280×720 UI 캡처는 화면 표시용 캔버스를 카메라에 연결했다. 종료창에서 탐지된 글자 겹침 후보 3건은 불투명한 확인창 뒤에 가려지는 결과 글자였다. 두 실행의 프로세스 종료 시점에 Unity의 `ComputeBuffer` 정리 경고가 1건씩 남았다. 이후 [패키지 원인 분리와 수정](#그래픽-경고-후속-검수)을 마쳤다.

**전체 자동 검사**　Unity 6000.3.8f1, Direct3D 11. `Builds/Phase5/FinalEdit.xml` 편집 127개와 `FinalPlay.xml` 플레이 186개, 총 313개가 통과했다. 실패와 건너뜀은 0개다. [결말 검사](../Assets/_Project/Tests/PlayMode/RunEndTests.cs)는 왕전으로 경로를 단축해 유령의 위치·자세, 시점 유지, 지연 타격, 동시 사망, 저장 실패, 결과 조작과 정리를 확인한다.

**배포 후보 검사**　시험 입력과 촬영용 코드를 빼고 Assets·Packages·ProjectSettings 1,678개를 원본과 대조했다. 한 파일에서 줄바꿈만 달랐다. `Builds/Phase5/Win64.log`에서 빌드 성공을 확인했다. [압축 도구](../Tools/PackageDemo.ps1)로 195개 항목 전부 SHA-256을 원본과 대조했다. ZIP 크기는 359,531,805바이트이며 SHA-256은 `985AE3DF49B5B0CE7E3E513C85D802FC6656E24C5A7C1BBE46A582D7E2EEE55C`이다. 압축 해제 후 11.5초 동안 무음으로 실행해 입력·그래픽 초기화와 시작 로그 `Boot.log`를 확인했다.

**수정 전 일반 실행**　압축 해제본을 마우스로 직접 실행했다. 1280×720에서 조작 설정 → 뒤로 → 게임 종료 → 돌아가기 → 다시 종료 및 확인 후 창이 닫혔다. 설정과 저장 데이터는 편집하지 않았다. 일반 실행에서도 종료 직후 `ComputeBuffer` 경고가 한 번 남았다. Direct3D 12 정보 대기열 조회 실패도 기록됐다. 검수한 화면에서 렌더링 중단은 보이지 않았다. 음향 출력 장치를 초기화하지 못해 FMOD가 무음으로 실행됐다. `Builds/Phase5/Sounds.csv`에서 효과음 18종의 파일과 PCM 데이터를 확인했다. 모두 신호가 있었고 16비트 최대치에 도달한 샘플은 0개였다. 실제 재생과 효과음 간 음량 균형은 출력 장치가 있는 PC에서 확인해야 한다.

**남은 출시 검수**　자동 입력은 적 상태와 길을 읽어 움직이므로 승률·재미·초회 시간의 근거로 쓰지 않는다. [실제 관찰 계획](Demo_Release_QA.md#5-사람에게-확인할-질문)에 따라 초행자 5명의 첫 판과 두 번째 판을 관찰한다. 실물 패드, 음향, 창·전체 화면 전환, 다른 PC와 화면비, 재실행 후 설정 및 서장 해금, Steam 설치와 업데이트를 확인한다. 외부 배포는 진행하지 않았다.

### 4단계 배포 안정화

> 아래는 4단계의 시험 기록이다. 실행본과 결말은 위 5단계를 따른다.

**당시 산출물**　`Builds/Phase4/Unpacked/DongHwa/DongHwa.exe`와 `Builds/Phase4/DongHwa-Demo-Win64.zip`을 검증했다. 이 버전은 교체 전 결말을 포함한다.

**결말**　[왕 처치 처리](../Assets/_Project/Scripts/Zone/Flow/ZoneRun.cs)는 마지막 타격 당시의 형태를 받아 두고 프레임이 끝날 때 승패를 구분한다. 동시 사망은 패배다. 승리하면 완료 횟수를 한 번만 기록한다. 약 2.4초 뒤 [호수](Demo/Ending/Meeting.png)로 넘어가 [은발 소녀가 고개를 숙이고](Demo/Ending/Bow.png) [붉은 빛](Demo/Ending/Transfer.png)이 [모험가의 스카프](Demo/Ending/Scarf.png)에 스며든다. 대사와 패링 전용 분기는 없다.

**결과와 조작**　승리 약 12.3초 뒤부터 [결과 화면](Demo/Ending/Results1.png)에서 새 입력을 받는다. 방향키·WASD 또는 패드 방향키·왼쪽 스틱으로 고르고 Enter·Space·패드 A 또는 마우스 클릭으로 확정한다. 기존 확인 입력은 한 번 놓아야 한다. 재도전은 카드 여섯 장을 다시 펼치고 타이틀은 첫 메뉴를 연다. [종료 확인](Demo/Ending/Exit.png)의 기본값은 돌아가기다. Esc·패드 B로 취소하거나 종료를 다시 선택하고 확인한다. 결과에서 기다려도 자동 이동하지 않는다. 패배는 2.7초 후 카드로 돌아간다. 기존 개발용 다른 이야기 진행은 유지했다.

**기록**　선택한 검과 마지막 일격의 형태는 별개다. [새 판의 전투방](Demo_Progression.md)마다 첫 정리만 세며 왕의 방을 포함한다. 누적 완료 횟수만 보존한다. 쓰기 실패 시 ‘저장 실패’를 표시하고 같은 승리를 재저장하지 않는다. [저장 구현](../Assets/_Project/Scripts/Common/SaveSystem.cs)은 상위 버전의 원본·임시본·백업을 덮어쓰지 않는다. 설정이나 카드 테이블 해금이 디스크에 기록되지 않아도 현재 세션에서는 계속 진행한다. 동시 저장 충돌을 줄이기 위해 Windows 단일 실행을 켰다.

**자동 검사**　Unity 6000.3.8f1, Direct3D 11. `Builds/Phase4/ReleaseEdit.xml` 편집 127개, `ReleasePlay.xml` 플레이 178개로 305개 전부 통과했다. 실패와 건너뜀은 0개다. [결말 검사](../Assets/_Project/Tests/PlayMode/RunEndTests.cs)는 임시 저장소에서 경로를 단축해 입력 유지, 마지막 일격 직후 형태 교체, 종료 취소, 화면비별 버튼 경계, 사망과 저장 오류를 검사한다. [공개 전 확인 목록](Demo_Release_QA.md#공개-필수-결말과-저장)은 별도로 유지한다.

**Windows에서 가상 입력으로 진행한 최종 5판**　`Builds/Phase4/PathF.log`와 임시 저장소를 사용했다. 타이틀에서 서장과 카드 선택을 거쳐 제단에서 무기를 확정했다. 지도와 적의 상태를 읽어 입력 시점을 고르며 직접 피해·무적·순간이동·적 정지를 사용하지 않았다. 첫 선택 좌우와 직행·회복 우회를 조합했다. 아래는 화면에 표시된 기록이다.

| 시드 | 경로 | 제단의 검 | 마지막 형태 | 방 | 누적 | 결과 선택 |
|---|---|---|---|---:|---:|---|
| 408043681 | 직행 | 한손검 | 단검 | 14 | 1 | 키보드 재도전 |
| 232773402 | 할머니의 집 | 대검 | 빨간 망토 | 15 | 2 | 가상 패드 재도전 |
| 115226673 | 직행 | 쌍검 | 빨간 망토 | 13 | 3 | 키보드 재도전 |
| 1749280498 | 할머니의 집 | 한손검 | 빨간 망토 | 15 | 4 | 타이틀 → 서장 건너뛰기 |
| 301451621 | 직행 | 쌍검 | 빨간 망토 | 13 | 5 | 종료 확인 → 앱 종료 |

각 판의 결과 수치와 재도전 시 카드 초기화를 대조했다. 새 저장 객체로 누적 5회를 읽었고 게임의 종료 선택으로 프로세스가 종료 코드 0을 반환했다. 장면은 1280×720에서 캔버스를 카메라에 연결해 캡처했다. 시드와 입력 시점에 따라 방 수와 시계는 달라진다. 초행자의 완주 시간과 실제 난이도를 평가하는 자료로 쓰지 않는다.

**배포 후보 검사**　입력 도구를 뺀 검증 복사본에서 빌드 직전 Assets·Packages·ProjectSettings 1,678개를 원본과 대조했다. 줄바꿈만 다른 한 파일을 포함해 내용이 일치했다. `Win64.log`에서 빌드 성공을 확인했다. [압축 도구](../Tools/PackageDemo.ps1)는 지정된 실행 파일과 데이터만 포함하고 입력 도구가 있는 빌드를 거절한다. 압축 파일 359,726,074바이트, 195개 항목 전부 원본과 SHA-256 일치. 압축 파일 자체의 SHA-256은 `0BF22B39CBABB91EAE53F8D84B5A1284249A3665FAEBF4AFE97673A6B934B1A4`이다. 압축 해제 후 무음으로 11.5초간 실행하고 입력과 그래픽 초기화, 예외가 없는 시작 로그 `Boot.log`를 확인했다.

**공개 전 남은 검수**　5판은 자동 입력 전용 빌드에서 진행했다. 배포 후보의 일반 실행, 실제 키보드·패드, 음향, 다른 화면비와 PC, 재실행 후 설정·서장 해금 유지, 저장 공간 부족, 초회 플레이, 한글 글꼴과 Steam 설치·업데이트 검증은 남아 있다. Steam 업로드와 외부 배포는 진행하지 않았다.

### 3단계 그래픽 검수

**세 검의 자세**　[대검](Demo/Carry/Reveal0.png)은 양손으로 낮게 기울이고, [한손검](Demo/Carry/Reveal1.png)은 한 손으로 앞을 겨누며, [쌍검](Demo/Carry/Reveal2.png)은 양옆으로 벌린다. 제단 동화 직후와 조작 복귀 후에 같은 자세를 쓴다. 공격 속도나 공격 판정은 변경하지 않았다.

**수정한 장면**　[8방향 비교표](Demo/Carry/Directions.png)에서 남서쪽 눈과 앞머리, 후드 안쪽 얼굴, 어깨와 발 정렬을 비교한다. [북쪽](Demo/Carry/North2.png)은 망토와 등 뒤로 팔이 가려지며 [옆걸음](Demo/Carry/Side2.png)은 조준을 유지한다. [구르기](Demo/Carry/Roll1.png)와 [패배](Demo/Carry/Fall0.png)에도 선택한 무기와 복장을 사용한다. 왕을 만들 때 즉시 그려 첫 화면에 임시 사각형이 나타나는 문제를 고쳤다.

**Unity 자동 검사 297개 통과**　Unity 6000.3.8f1과 Direct3D 11로 검증용 복사본을 실행했다. 편집 122개와 플레이 175개 모두 실패·건너뜀 0개다. [얼굴과 발 기준점 검사](../Assets/_Project/Tests/EditMode/DaggerComboTests.cs)는 19장에 있는 대기·보행 3,800칸과 구르기용 부위 456칸을 읽는다. 보행 중 얼굴이 몸에서 벗어나는지, 세 부위를 다시 합쳤을 때 허리 등이 빠지는지 확인했다. 실제 화면의 인상과 조작감은 [실기 검수](Demo_Release_QA.md#방향과-얼굴-픽셀)에서 확인한다.

**로컬 결과**　`Builds/Phase3/` 아래 `FinalArtEdit.xml`, `FinalArtPlay.xml`을 확인한다. `Assets`·`Packages`·`ProjectSettings`의 1,670개 파일을 검증 복사본과 대조했다. 줄바꿈만 다른 1개를 포함해 내용이 일치했다.

**가상 입력 3판**　최종 수정 후 `FinalJourney.log`에서 세 판 모두 왕을 처치하고 카드로 복귀했다. 한손검(시드 1795801270)과 대검(1849452549)은 왕전에서 단검으로 전환했고 쌍검(1956615630)은 그대로 승리했다. [한손검으로 입장한 첫 화면](Demo/Carry/King.png)에서 왕과 창을 확인했다. 경로와 공격 시점을 자동으로 정한 결과이므로 초회 플레이 시간이나 난이도 평가에는 쓰지 않는다.

**Windows 검증용 빌드**　`Builds/Phase3/Win64/DongHwa.exe`와 옆의 데이터 폴더 및 라이브러리를 함께 사용한다. `Win64.log`에서 빌드 성공을 확인했다. 1280×720으로 지정해 백그라운드에서 11.5초간 실행하고 입력과 Direct3D 11 초기화를 확인했다. `Boot.log`에 예외가 없었다. 무음으로 실행했다. 실물 패드, 음향, 다른 화면비와 기기, 초회 플레이 및 실제 종료 메뉴는 별도 검증이 필요하다. 로컬 빌드와 로그는 Git에 포함되지 않는다.

### 2단계 동작 검증

**2단계 Unity 테스트 295개 통과**　편집 120개와 플레이 175개에서 실패·건너뜀 0개. 결과는 `AltarEdit.xml`과 `AltarPlay.xml`이다. Assets·Packages·ProjectSettings의 파일 1,593개를 검증 복사본과 대조했다. 검사 당시 줄바꿈만 다른 파일 1개를 포함해 내용이 일치했다.

Unity 6000.3.8f1과 Direct3D 11로 `Builds/Phase2/Verify`에서 검사했다. 기존 0단계 복사본과 플레이어의 저장 파일은 변경하지 않았다. 아래 기록은 이 PC의 `Builds/Phase2/` 안에 있으며 Git에 포함되지 않는다.

**3단계 당시 Windows 검증용 빌드**　`Builds/Phase2/AltarWin64/DongHwa.exe`와 같은 폴더의 데이터 및 라이브러리를 함께 사용한다. `AltarWin64.log`에서 빌드 성공과 활성 씬 5개의 출력을 확인했다. 백그라운드로 11.5초간 구동해 입력 및 Direct3D 11 초기화와 시작 로그를 확인한 뒤 검증 프로세스를 종료했다. `AltarBoot.log`에는 예외가 없었다. 무음으로 실행했으므로 음향·메뉴 종료·실물 패드·다른 PC와 해상도별 화면은 후속 검수 대상이다. 아직 전수와 결과 메뉴가 없어 공개 배포 대상에서 제외한다.

| 구분 | 결과 | 재검사 방법 |
|---|---|---|
| 기술 추첨 | 시드 0~999에서 사슬 선행 후 첫 세 종류 오류 793건과 두 번째 상자 레어 221건이 모두 0건으로 줄었다. | [기술 검사](../Assets/_Project/Tests/EditMode/SkillGrowthTests.cs)와 [실제 방의 사슬·20골드 비교](../Assets/_Project/Tests/PlayMode/WoodsEconomyPlayTests.cs). `Before.xml`은 수정 전 실패 기록이다. |
| 카드와 여정 | 여섯 위치의 첫 카드 고정, 세 장 중복 방지, 마지막 패드 A 유지 시 자동 입장 방지, 개발 설정 네 조합의 진행 규칙을 확인했다. | [카드 입력](../Assets/_Project/Tests/PlayMode/PrologueTests.cs)과 [여정 규칙](../Assets/_Project/Tests/EditMode/ZoneRulesTests.cs)을 실행한다. |
| 오두막 | 회상과 바닥의 검, Z·X·C와 LB 순환, 임시 대체 키를 삭제했다. 확정 시 검을 고정한다. | [제단 검사](../Assets/_Project/Tests/PlayMode/CottageTests.cs)로 기상·발견, 확정 전 취소와 출구 차단, 마우스·키보드·패드 확정, 클로즈업과 복귀를 확인한다. |
| 숲 | 직행·정예 샛길·전체 우회 기본 수입은 50·60·75골드다. 우물가 빈터에 초기 적이 없고 성장 상자가 있다. 왕의 문에 닿기 전부터 누른 F로는 입장하지 않는다. | [탐험과 보상](../Assets/_Project/Tests/PlayMode/WoodsEconomyPlayTests.cs)에서 방 단위로 검사한다. 이 검사는 이동과 처치를 단축한다. |
| 종료 | 일반방·왕전 패배, 동시 사망, 포기 확인과 취소, 승리 1회 기록 및 쓰기 실패 복귀를 확인했다. | [포기](../Assets/_Project/Tests/PlayMode/TitleFlowTests.cs)와 [승패](../Assets/_Project/Tests/PlayMode/RunEndTests.cs). 2단계 당시 4.5초 뒤 카드 자동 복귀를 검사했다. 현행 검사는 결과 선택을 기다린다. |

**[제단 도입 후 가상 입력 4판](Demo_Release_QA.md#2단계-가상-입력-기록)**　`AltarProbe.log`에서 세 검을 모두 선택했고 한손검·대검에서 단검으로 전환한 두 판과 쌍검·한손검을 끝까지 쓴 두 판 모두 승리했다. 임시 완료 횟수는 4다. 2단계 당시 대기·보행은 망토 시트를 공유했다. 3단계에서 무기별로 분리했다.

**[제단 도입 전 입력으로 진행한 8판](Demo_Release_QA.md#2단계-가상-입력-기록)**　검증 복사본에서 임시 입력 도구로 Title → Tutorial → TrialHall → Run을 세 번 시작하고 나머지 다섯 판은 카드 선택부터 재도전했다. 가상 키보드와 패드로 입력했고 방 이동·체력·피해를 직접 조작하지 않았다. 도구가 지도에서 왕까지 갈 경로를 계산하고 적의 공격 상태를 읽었으므로 초회 시간과 난이도 평가는 별도로 해야 한다.

| 로컬 로그 | 승리 | 패배 | 저장된 완료 횟수 |
|---|---|---|---:|
| `Probe4.log` | 대검 | 한손검으로 왕전 패배 | 1 |
| `Probe5.log` | 쌍검·한손검·대검 | 오두막에서 단검으로 전환 후 왕의 근위대에서 패배 | 3 |
| `Probe6.log` | 한손검·대검으로 각각 왕과 싸우다가 단검으로 전환해 승리 | 없음 | 2 |

각 실행에서 임시 저장 경로를 분리했다. 단검만으로 처음부터 끝까지 완주한 판은 없다. 앞선 `Probe1~3`은 검사용 타이틀 대기 시간이 짧아 제외했다. 위 표의 8판은 제단 도입 전의 기본 조작으로 진행했다. 입력 도구를 제거하고 원본 테스트를 복원한 뒤 전체 검사를 진행했다.

### 1단계 문서 검증

1단계에서는 문서만 변경했다. 0단계 검증 복사본과 비교한 Assets·Packages·ProjectSettings의 관리 파일 1,593개는 줄바꿈을 제외하면 내용이 일치했다. 아래 286개는 기존 XML을 확인한 수치이며 1단계에서 Unity 전체 테스트를 다시 실행하지 않았다.

- [결정 22 확인](Demo_Progression.md#도축장과-상자-추첨)에서 기존 검증용 게임 코드의 추첨 함수를 시드 1,000개로 비교했다. 사슬을 먼저 사용한 경우 첫 세 상자의 기술 구성 위반 793건, 두 번째 상자 레어 221건이었다. 두 집계는 겹칠 수 있다.
- 1단계 종료 시 문서 36개의 내부 링크 1,143개(제목 지정 64개 포함), 표 126개와 결정 번호 01~38을 확인했다. 누락된 대상, 표 열 수 불일치와 결정 번호 누락은 없었다. 복구본에 없는 이전 실행본·로그 등의 링크 72개는 당시 경로만 남겼다. 실제 화면·패드·Windows 실행과 완주 시간은 다음 검증 범위다.

### 0단계 회귀 검사

**0단계 복구 직후 결과 · 286개 모두 통과**

EditMode 115/115, PlayMode 171/171. 실패와 건너뜀은 모두 0개이며 두 실행의 종료 코드는 0이다. 초기 검사에서 발견한 전투 좌표 불일치, 지휘관 집결 중단, 일시정지 중 무기 선택창 테두리 잔류를 수정하고 전체 검사를 다시 실행했다.

Unity 6000.3.8f1에서 원본을 열어 둔 채 `Builds/Recovery27/Verify` 복사본으로 두 모드를 순서대로 실행했다. Direct3D 11을 사용했다. 원본과 대조한 Assets, Packages, ProjectSettings의 Git 관리 파일 1,593개는 내용이 일치했다. 테스트 기록은 이 PC의 `Builds/Recovery27/VerifyEditMode.xml`과 `VerifyPlayMode.xml`에 있다. 초기 실패 결과와 이전 Velvet 검사 보고서는 구분한다.

| 검사 | 확인 범위 |
|---|---|
| [당시 회상 · 현재 제단 검사](../Assets/_Project/Tests/PlayMode/CottageTests.cs) | 먼 곳에서 조사 무시, 쌍검 선택, 근접 조사, 회상 중 무기 선택 차단, 스킵, 반복 재생과 자연 종료, 위치 보존, 퇴장 후 정리 |
| [방향](../Assets/_Project/Tests/PlayMode/PackTests.cs) | 기본형과 망토의 8방향 정지 및 방향별 보행 12프레임, 한 프레임 152×152. 얼굴 인상과 팔다리의 자연스러움은 수동 검수한다. |
| [지휘관](../Assets/_Project/Tests/PlayMode/PackRolePlayTests.cs) | 피격 시 집결 중단, 무리가 가득 찼을 때 협공과 증원 제한, 방해받지 않은 소집의 1회 증원 |
| [시련 종료](../Assets/_Project/Tests/PlayMode/RunEndTests.cs) | 실제 오두막을 나간 뒤 중간 탐험을 생략하고 왕의 방으로 이동한다. 승리 1회 기록, 동시 사망, 패배 후 늦은 처치, 저장 실패 시 복귀를 임시 저장소로 검사한다. |

실물 장치로는 [출시 검증표](Demo_Release_QA.md)에 따라 처음부터 왕까지 직접 플레이한다. 패드 RB 조사, 제단의 검 대비와 선택창 배치, 8방향 얼굴·후진·공격, 음향과 완주 시간을 확인한다. 0단계 회귀 검사에는 Windows 실행본 제작과 스팀 배포 검증이 포함되지 않는다.

[현행 UI 영상](Demo/Velvet/Interface.mp4) · [조합별 검증](Velvet.md#조합별-표본) · [이전 플레이 기록](Demo_Playtest.md)

이전 Velvet 기록의 `Builds/Velvet/DongHwa.exe`와 `Builds/VelvetQA/Velvet-Win64.zip`은 이 작업 폴더에 없다. 검사용 제품명 `DongHwaVelvet`은 원본 프로젝트와 저장 경로가 다르다. 이전 실행본과 테스트 수치는 이번 복구의 검증 범위에서 제외한다.

Unity의 **Window → General → Test Runner**에서 EditMode와 PlayMode를 각각 실행한다. 아래는 검사 대상과 수동 확인 항목이다.

| 검증 범위 | 확인할 내용 |
|---|---|
| [단검·씬 참조](../Assets/_Project/Tests/EditMode/DaggerComboTests.cs) · [카드와 지도](../Assets/_Project/Tests/EditMode/ZoneRulesTests.cs) | 연계별 타격 시점, 복장별 얼굴과 보행, 강격 해제 색상, 첫 카드 고정과 중복 방지, 양방향 문과 왕의 방 도달 여부를 살핀다. |
| [프롤로그](../Assets/_Project/Tests/PlayMode/PrologueTests.cs) · [조작과 이동](../Assets/_Project/Tests/PlayMode/DaggerPlayTests.cs) | 암전 중 스킵, 카드 뒤집기 중 초점 전환, 별도 입장 확인, 패배 후 재선택, 조준과 이동 분리, 첫 방과 재방문을 확인한다. |
| [대검과 후방 회피](../Assets/_Project/Tests/PlayMode/GreatswordPlayTests.cs) · [입력 예약](../Assets/_Project/Tests/PlayMode/PlayerBufferTests.cs) | 강격 단계별 피해와 해제, 패링 취소, 방 이동 시 예약 제거, 피격 후 0.45초 보호를 점검한다. 숲 보정이 없는 기존 시험 장면에서 대검을 유지해 앞선 두 타가 모두 명중하면 3타 접촉 기준은 첫 준비부터 1.94초다. 시뮬레이션 간격을 바꿔 한 프레임 이내 오차를 허용한다. |
| [왕의 창](../Assets/_Project/Tests/PlayMode/KingPlayTests.cs) | 오두막에서 왕 프리팹을 별도 생성한다. 직선과 부채꼴 예고, 방향 잠금, 패링과 반격 기회, 사망 시 바닥 표시 제거를 확인한다. 한 프레임에 창이 대상을 지나쳐도 한 번만 피격되어야 한다. 대검 테스트에 남은 도약 검사는 공용 늑대 보스에 해당한다. |

### 직접 플레이할 때

- 첫 카드의 위치를 여섯 곳 모두 바꿔 보고, 세 장 공개 중 연타, 취소와 패드 연결 해제를 시험한다. 일반방·왕의 방에서 사망하면 새 카드 여섯 장으로 돌아간다. 승리 결과에서 재도전을 골랐을 때만 새 카드를 펼친다.
- 왕관 문 앞에서 이동 키와 입장 키를 미리 눌러 본다. 확인 전에는 입장하지 않고, 접근한 뒤 새로 누르면 들어가야 한다. 소집 중 처치, 패링 직후 처치와 동시 사망은 실제 왕의 방에서 확인한다.
- 무음 전투에서 무기와 방향이 읽히는지, 방 이동 중 충전이 풀리는지, 재입장 때 이전 방의 판정이 남지 않는지 확인한다. [공개 전 검수표](Demo_Release_QA.md)의 Windows 독립 실행과 첫 완주 관찰은 자동 검사와 별도로 진행한다.
- 전달 시 새 그림, 스크립트, 데이터, 씬과 대응하는 Unity `.meta`, 테스트와 문서를 함께 확인한다. `Library/`와 `Temp/`의 로컬 파일에 의존하지 않는다. [효과음 15개](../Assets/_Project/Resources/Sounds)와 [효과음 재생](../Assets/_Project/Scripts/Common/GameSound.cs)을 함께 전달한다. 운영자 음성은 사용하지 않는다.

## 과거 자료 · 비교용

- 기존 [프롤로그와 첫 방](Demo/Prologue.mp4)과 [전투 시연](Demo/Combat.mp4)은 녹화용으로 효과음을 다시 배치했다. 전투 시연은 연계를 보여 주기 위해 늑대의 위치와 체력을 조정했다. [8방향 비교](Demo/Combat152/README.md)와 [배경 기록](Demo/ArtSources.md)을 함께 본다.

[이전 HUD](RubyReady.png) · [피격과 쿨다운](RubyCooldown.png) · [황혼 숲 잠입](RedHood/DuskHunt.mp4) · [과거 단검 연계](MotionLab/KnifePower.gif) · [변경 기록](Change_Summary.md)

- `0af4d51`에서 이어진 과거 1라운드의 숲 탐색, 비석과 오두막 자동 회상은 삭제했다. [폐기된 잠입 실험](RedHood/Phase1.md#폐기된-잠입-실험)에 화면과 수치를 보관한다.
- `619de113`의 늑대인간 왕 도안을 참고해 현행 왕을 제작했다. 현재 무리의 도안은 [전용 시트](../Assets/_Project/Art/Enemies/Resources/PackLeaders.png)와 [제작 도구](../Tools/BakePackLeaders.ps1)를 확인한다. 과거의 검 획득 순서와 32방향 시트를 가져오면 현재 입장 흐름과 프레임 좌표가 어긋난다. 이전 테스트 수와 영상은 현행 빌드의 검증 결과에서 제외한다.
