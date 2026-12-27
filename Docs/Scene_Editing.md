# 씬 작업실 사용법

2026년 12월 27일 데모 · Unity 6000.3.8f1 · [인수인계서](Handover.md) · [빌드에 등록된 씬](../ProjectSettings/EditorBuildSettings.asset)

## 플레이 전에 화면 열기

1. Unity에서 **DongHwa → 씬 작업실**을 열고 작업할 씬을 고른다. 저장되지 않은 작업이 있으면 씬을 바꾸기 전에 저장 여부를 묻는다. 프로젝트를 다시 열 때 Title로 강제 전환하지 않는다.
2. **Scene** 탭에서 배치를 수정하고 **Game** 탭에서 카메라에 보이는 범위를 확인한다. 비교 기준은 16∶9다. 화면을 놓쳤다면 **2D 구도 다시 맞추기**를 누른다. 이 기능은 작업 시점만 바꾸므로 게임 카메라는 그대로다.
3. 아래쪽 버튼으로 대상을 선택한다. 일반 그림은 Transform과 Sprite Renderer로, 화면 UI는 Rect Transform과 Image·Raw Image·Text로 편집한다. 카드처럼 카메라와 별개로 그리는 UI를 선택하면 씬 뷰가 해당 캔버스로 이동한다. 다시 배경을 선택하면 게임 구도로 돌아온다.
4. **Ctrl+S**로 저장하고 다른 씬에 다녀와 수정값을 확인한다. 이미 열려 있던 이전 씬은 디스크에서 다시 불러온다. 따로 작업한 내용이 남았다면 먼저 다른 이름으로 보존한다.

카메라와 배치의 기준값을 씬에 저장했다. 암전은 재생 시 시작한다. 아래 그림은 편집 상태에서 실제 카메라와 UI를 렌더링한 검수 자료다. 게임은 이 그림을 배경으로 사용하지 않는다.

## 씬별 수정 위치

| 씬과 편집 화면 | 계층 창에서 찾을 대상 | 재생 시 반영되는 부분 |
|---|---|---|
| [Title](../Assets/_Project/Scenes/Title.unity) · [화면](Demo/SceneEditing/Title.png) | Frontispiece 아래 Folio의 The keeper, Contents, Candlelight, Embers, End | 배경과 로고, 메뉴 문구와 위치, 선택 장식, 촛불과 불씨의 기준 위치, 종료 창을 저장한다. 카드 해금 뒤의 추가 간격과 선택 색상은 Title Folio에서 바꾼다. |
| [Tutorial](../Assets/_Project/Scenes/Tutorial.unity) · [화면](Demo/SceneEditing/Tutorial.png) | Trail start → Hero → Gate sighting → Gate 순서로 배치한다. Gate 아래 Entrance와 GateLight, Birch canopy 아래 나무 8개와 Moonlight를 확인한다. | Hero는 길에서 멈칫하는 지점이다. 출발점은 Trail start다. 석문과 입구를 함께 움직일 때는 Gate를 옮긴다. |
| [TrialHall](../Assets/_Project/Scenes/TrialHall.unity) · [화면](Demo/SceneEditing/TrialHall.png) | Dealer hall의 조명과 불꽃, Hero와 At the table, UI 아래 Books of trial의 Fan과 Chapter order | Hero는 실신 위치다. Fan의 Card 1~6과 Chapter 1~3을 옮기면 카드 이동과 선택도 따라간다. 방은 Scene 탭에서, 카드 선택은 Game 탭에서 확인한다. |
| [Run](../Assets/_Project/Scenes/Run.unity) · [화면](Demo/SceneEditing/Run.png) | Ground, Player, Cottage altar와 자식 검 3개·촛불 2개, Exit, Main Camera | Player가 눈을 뜨는 위치에서 시작한다. 제단의 이동 범위와 접근 거리는 Cottage Furniture에서 바꾼다. Gizmos를 켜고 제단을 선택하면 이동 범위와 조사 범위가 보인다. Exit는 동화 후 열리는 출구다. |
| [HuntingCamp](../Assets/_Project/Scenes/HuntingCamp.unity) · [화면](Demo/SceneEditing/HuntingCamp.png) | Ground, Player, Camp scenery, Enemy placements | 장애물 14개와 적 6개가 초기 배치다. 장애물을 움직이거나 크기를 바꾸면 발밑 충돌도 바뀐다. Camp Obstacle의 Footprint는 배율 1 기준 크기다. Camp Spawn의 Role과 위치를 지정하면 해당 적이 그 자리에서 전투를 시작한다. |

- 타이틀은 첫 방문 상태로 저장한다. 해금 메뉴와 종료 확인 창은 비활성 자식을 잠시 켜고 편집할 수 있다. 저장하기 전에 기본 표시 상태로 되돌린다. Fade는 비활성으로 유지한다. 배경과 로고는 별개의 그림이다.
- 오두막에서 검 순서는 대검·한손검·쌍검이다. 각 검의 자식 위치는 따로 조절할 수 있다. 배열은 전투 무기 번호와 연결되므로 유지한다. 출구와 플레이어 시작점은 이동 범위 안에 둔다.
- Run과 HuntingCamp에서 전투 표시를 따로 편집할 때는 HUD 오브젝트의 Canvas만 잠시 켠다. 편집 기본값은 꺼짐이다. 실행하면 게임이 다시 켠다.
- 플레이 중의 애니메이션, 불꽃·입자와 시야 효과, 대화 진행, 전투 수치, 공용 설정 창, 적의 행동과 결말은 진행 상태에 따라 달라진다. 시간에 따른 변화와 입력 판정은 재생해서 확인한다.

## 숲과 왕의 방

Run에서 **숲과 왕의 방 미리보기**를 누르면 ZoneRun의 [Forest Layouts](../Assets/_Project/Scripts/Zone/Map/ForestLayouts.cs)가 선택된다. 인스펙터에서 여정 시드, 방 종류와 번호를 골라 [숲](Demo/SceneEditing/Forest.png)과 [왕의 방](Demo/SceneEditing/Crown.png)을 확인한다. 이 그림은 지형과 출입구를 확인하는 용도다. 적과 전투 UI는 포함하지 않는다.

- 바닥 전체 그림에는 Texture2D를 지정한다. 나무·바위·그루터기·표지·돌무더기에는 원래 위치에서 옮길 X와 Y 거리를 넣는다. 이동 거리는 최대 2유닛이다. 문이나 특수 지점, 통로 등과 겹치면 그 시드에서 원래 위치를 유지하고 경고를 표시한다. 왕의 방은 바닥을 교체할 수 있다.
- 수정값은 **방 종류·지형·특수 장소가 같은 방**에 적용한다. 방 번호와 시드는 미리볼 예시를 고르는 값이다. 다른 시드에서도 확인하고 저장한다. 설정 초기화는 해당 조합만 지우며 실행 취소가 가능하다.
- 게임과 같은 배치 코드를 쓰므로 37개 방을 별도 씬으로 복제할 필요가 없다. 편집 중 만든 미리보기 카메라와 오브젝트는 씬 파일에 남지 않는다.

## 파일 찾기

| 폴더 | 내용 |
|---|---|
| [Scenes](../Assets/_Project/Scenes) · [Editor](../Assets/_Project/Editor) | 게임 씬 5개와 씬 작업실, 숲·사냥터 편집 도구, 그림 가져오기 설정 |
| [Scripts](../Assets/_Project/Scripts) | Common은 입력과 공용 기능, Tutorial은 서장, Hub는 운영자의 방과 카드다. |
| [Scripts/Zone](../Assets/_Project/Scripts/Zone) | Title·Menu·Hud, Flow·Cottage·Map·Scenery, Player·Combat·Blades·Effects, Enemies·Encounters·King, Rewards·Sites·Ending으로 기능을 구분한다. |
| [Art](../Assets/_Project/Art) | Characters·Enemies·Environment·Interface·Common의 Resources에 실행 중 읽을 그림과 프레임을 둔다. 기존 불러오기 이름을 유지한다. TitleDecor·StoryDecor·MapDecor에는 씬에 연결된 작은 그림과 시트에서 잘라낸 스프라이트가 있다. |
| [Resources](../Assets/_Project/Resources) · [Tools](../Tools) | 공용 입력과 소리, 그림과 프레임을 관리하는 도구다. 파일을 옮길 때 같은 이름의 .meta를 함께 옮기고 서로 다른 Resources에 같은 이름과 형식의 자료를 중복하지 않는다. |
| [이전 자료](../Archive/BeforeSceneEditing) | 체스판 실험과 전용 테스트, 복구 씬, 옛 숲·회상 그림과 도구, 사용하지 않는 표시 코드 및 시작 씬 강제 전환 코드를 원래 경로 구조로 보관했다. |

Unity의 새 씬 템플릿은 Settings에 유지했다. 별도 보관 자료는 프로젝트를 열 때 불러오지 않는다. 일부 자료를 복구할 때는 현재 참조와 겹치지 않는지 확인하고 해당 파일과 .meta를 한 쌍으로 복구한다.
