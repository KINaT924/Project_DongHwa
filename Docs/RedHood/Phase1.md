# 빨간 망토 | 오두막과 초반 두 교전

[20분 데모](../Demo_Design.md) · [입장과 카드](../Story_Dungeon.md) · [전투 규칙](../Combat_Design.md) · [탐험과 성장](../Demo_Progression.md) · [검수표](../Demo_Release_QA.md)

**기존 1라운드인 황혼 숲 잠입을 삭제했다.** 카드를 세 장 뽑고 첫 시련에 들어가면 이미 빨간 망토로 동화된 모험가가 오두막 안에 서 있다. 바로 움직일 수 있다. 북쪽 가시 문을 나서면 왕의 방을 찾아가는 탐험이 시작된다. 파일명 `Phase1.md`는 기존 자료와의 연결을 위해 유지한다.

## 현재 플레이 경로

[운영자와 카드](../Demo/Table.png) · [오두막 시작](../Demo/Cottage.png) · [첫 전투](../Demo/Battle.png)

| 초회 목표 | 현재 동작 | 공개 전 확인 |
|---|---|---|
| 0~2분 · 석문과 카드 | [프롤로그](../Tutorial_Art_Brief.md)에서 실내 기상 때 이미 상처가 나았다. 운영자 설명을 듣고 여섯 장 중 세 장을 직접 뽑는다. 데모의 첫 공개 카드는 어느 위치를 골라도 빨간 망토다. | 도입을 건너뛰어도 첫 시련에 들어가기 전에 세 장을 고른다. 세 번째 공개가 끝나고 별도 입력으로 확정한다. |
| 0~2분 · 오두막 | 검은 머리의 주인공이 두건을 내리고 양손검을 든 채 시작한다. 시선을 돌리고 실내를 살핀 뒤 직접 문까지 걷는다. | 문 앞에서 검 줍기, 회상, 자동 보행, 적 처치, 추가 상호작용이 필요 없어야 한다. |
| 2~5분 · 첫 결투 | 늑대 한 마리가 나온다. 방어 안내를 보고 패링과 반격을 시도하거나 기본형으로 바꿔 뒤로 물러난다. 처치하면 북쪽 문이 열린다. | 진입 방향 앞쪽에 첫 늑대가 보이는지, 기본형일 때 후방 회피 안내가 뜨는지 확인한다. 방어 성공을 강제하지 않는다. |
| 2~5분 · 두 번째 교전 | ‘무리의 발자국’에서 추격 늑대 세 마리와 측면 늑대 한 마리가 차례로 나온다. 전부 쓰러뜨리면 첫 골드를 얻고 북쪽으로 나아간다. | 여럿이 겹칠 때 강격을 어느 단계에서 놓을지 고른다. 마지막 적이 나오기 전에 문이 열리거나, 적을 다 잡았는데도 잠겨 있지 않아야 한다. |
| 5~15분 · 탐험과 성장 | ‘찢긴 울타리’에서 추격 늑대 셋과 측면 늑대 둘을 상대한다. 떨어진 첫 유물을 줍고 일반 길과 정예 길 중 하나로 향한다. 두 길은 ‘찢긴 군기’에서 합쳐진다. | 야영지 옆 상점을 들르거나 핏빛 여울로 나아간다. [지휘관의 송곳니와 방별 보상](../Demo_Progression.md)을 챙긴 뒤 왕의 문을 찾는다. |

시간은 구간별 누적 목표다. 오두막을 곧장 나갈 수 있고 전투에 성공하면 바로 다음 방을 살필 수 있다.

## 바로 재생하는 법

1. **전체 도입**　[Tutorial](../../Assets/_Project/Scenes/Tutorial.unity)에서 시작한다. 오른손으로 석문을 비집어 열고, 실내에서 깨어난 뒤 카드 테이블까지 자동으로 간다. 외부 장면을 건너뛰면 운영자 설명으로, 설명을 건너뛰면 카드 선택으로 간다.
2. **카드 선택**　[TrialHall](../../Assets/_Project/Scenes/TrialHall.unity)을 직접 열면 카드 여섯 장이 뒤집혀 있다. 마우스로 고르거나 A·D, 좌우 방향키, 패드 스틱·십자키로 옮긴다. Enter·F·패드 A로 한 장을 선택한다. 세 장을 모두 공개한 뒤 입장 버튼이나 확인 입력으로 시작한다.
3. **전투**　[Run](../../Assets/_Project/Scenes/Run.unity)을 직접 재생하면 진행 중인 여정이 없을 때 개발용 데모 순서를 만든다. 첫 카드를 빨간 망토로 두고 오두막부터 시작한다. 카드 선택 검수는 TrialHall부터 한다.
4. **재도전**　일반방이나 왕의 방에서 사망하면 새 카드 여섯 장이 놓인 테이블로 돌아간다. 운영자 소개를 반복하지 않는다. 공개 설정에서는 왕 처치 후 데모 완료를 알리고 다시 카드를 고를 수 있다.

### 공격과 방어

- WASD·왼쪽 스틱으로 움직이고 마우스·오른쪽 스틱으로 조준한다. 이동과 조준은 연속 방향이며 보행과 전투 그림은 8방향이다. [얼굴과 보폭](../Art_Concept.md)을 정지·후진·옆걸음에서 비교한다.
- 좌클릭·패드 X는 기본 공격이다. 우클릭·패드 B는 망토의 정면 패링, 기본형의 후방 회피다. 기본형은 조준 방향의 정반대로 물러난다. 1·십자키 왼쪽으로 형태를 바꾼다. 숲에서는 전환 대기 없이 바뀐다. 망토 상태에서 Space·패드 A로 이동 방향을 따라 구른다.
- R·패드 Y는 망토의 [강격](../../Assets/_Project/Data/Skills/RedHood_Greatsword.asset)이다. 기본 충전 속도에서는 0.55초 전까지 1단계, 0.55초부터 2단계, 1.15초부터 3단계다. 놓을 때의 단계로 공격하며 누른 상태로는 최대 단계에서도 기다린다. 기본형 R은 베면서 물러나는 회수 베기다. 단검 3타가 적중한 직후에 쓰면 강화된다.

## 문과 방의 현재 판정

| 항목 | 확인 위치와 수치 |
|---|---|
| 입구와 출구 | [ZoneRun](../../Assets/_Project/Scripts/Zone/ZoneRun.cs)에서 발밑 시작점은 (0, −1.15), 가시 문은 (0, 1.40)이다. 문까지 거리가 0.78유닛보다 짧아지면 지도를 만들고 첫 방으로 넘어간다. |
| 전투방 | [숲의 전투방](../WildWoods.md)은 28 × 15유닛이며 카메라가 주인공을 따라간다. 기존 무리와 [상자 추격자](../CrimsonHunt.md)를 합쳐 최대 열두 마리가 동시에 싸운다. 모두 처치한 뒤 문에서 1.24유닛 이내로 접근하면 이웃 방으로 간다. [왕의 문](../Demo_Boss.md)과 상점 방문은 F·Enter·패드 RB를 쓴다. |
| 지도 | [TrialMap](../../Assets/_Project/Scripts/Zone/TrialMap.cs)이 정예 길과 상점의 방향, 여울 너머 여섯 끝자락 중 어디에 왕의 방이 생기는지 정한다. M 지도와 [미니맵](../../Assets/_Project/Scripts/Zone/TrialMinimap.cs)은 방문한 방과 이웃을 보여 준다. 깃발은 지휘관, 뿔은 정예, 약병은 회복, 동전은 상점, 왕관은 이웃에 도착해야 드러나는 왕의 방이다. |
| 재방문 | 정리한 방의 적과 보상은 다시 생기지 않는다. 약초꾼의 은신처, 여울 너머 회복처와 버려진 제단에서 첫 승리 때 체력을 회복한다. 놓고 온 바닥 유물과 R 기술은 해당 방에 남는다. 송곳니는 지도와 문에 표시되며 돌아가서 주울 수 있다. |
| 승패 | [여정](../../Assets/_Project/Scripts/Common/TrialDeck.cs)이 이번 판의 순서와 결과를 보관한다. 공개 설정은 첫 장에서 끝난다. 본편 설정과의 차이는 [설정 조합](../Demo_Decisions.md#공개-데모와-개발용-설정)을 따른다. |

## 폐기된 잠입 실험

아래는 이전 작업을 재현하거나 그림의 출처를 찾을 때 보는 기록이다. 당시의 오두막 찾기, 속삭임, 발각과 증원, 검 획득·회상과 필수 보행은 데모의 진입 조건과 검수 대상에서 빠졌다. 도입에서 혼자 석문으로 오르는 짧은 숲길은 새 프롤로그에 남아 있다.

<<<<<<< HEAD
<details>
<summary>황혼 숲의 예전 화면, 지형 실험과 이미지 생성 기록</summary>
=======
- 시련의 방과 숲에서 WASD로 걷고 마우스로 시선과 조준을 제어한다. [보행 영상](../Stride360.mp4)처럼 상체가 마우스를 향하는 동안 발은 실제 이동량을 따라간다. 좌클릭은 공격, 우클릭은 회피, R은 메인 스킬이다.
- 목표는 늑대에게 들키지 않고 오두막에 진입하는 것이다. 늑대 6마리가 각자 숲길을 왕복한다. 정면 76도, 거리 5.4유닛 이내에서 약 0.44초간 노출되면 발각된다. 경계색이 빨갛게 변할 때 시야에서 벗어나면 경계가 풀린다. 먼저 피해를 주면 바로 발각된다.
- 추격이 시작되면 길로 연결된 화면 밖에서 최대 4마리씩 2.6초 간격으로 합류한다. 증원 총 12마리, 동시 생존 15마리까지로 시험한다. 발각 후에도 문턱에 도달하면 추격이 끝나고 오두막 연출이 시작된다.
- [ForestRoutes](../../Assets/_Project/Scripts/Zone/ForestRoutes.cs)의 지형 경계와 기존 뿌리·바위 충돌로 이동과 시야를 제한한다. 추격 시 플레이어 위치에서 역방향 너비 우선 탐색을 한 번 수행하고 늑대들이 결과를 공유한다. [ForestHunt](../../Assets/_Project/Scripts/Zone/ForestHunt.cs)에서 배회 지점, 시야와 증원을 조정한다. 테스트의 ForestCanBeCrossedWithoutCombat은 발각 없이 통과하는 한 가지 이동 기록이다.
- 오두막에서는 Space·Esc·패드 Start로 회상을 건너뛴다. 문까지 걷는 구간은 항상 재생한다. 2페이즈는 적을 전부 처치하고 북쪽 문으로 이동한다.
- [ForestMap](../../Assets/_Project/Scripts/Zone/ForestMap.cs)은 1672×941 원화의 좌상단 좌표를 사용한다. 배경을 교체하면 장애물과 문턱, 늑대 위치를 함께 검토한다.
- 추격 증원은 예약한 4마리마다 첫 개체가 지휘관이다. 일반 전투방마다 첫 적도 지휘관이다. [소집 영상](PackRally.mp4)은 실제 첫 방의 적 넷을 정해진 위치에 세우고 AI를 재개한 기록이다. [방향별 보행](DirectionWalk.mp4)은 같은 시선과 걸음 입력을 두 형태에 적용한 테스트 장면이다.
- 전투의 빨간 망토는 32방향 보행·대검 공격·패링, 늑대는 좌우 반전하는 16프레임 시트를 사용한다. 2페이즈는 기존 순차 전투방을 사용한다.
<<<<<<< Updated upstream

## 오두막 회상과 동화

[정상 재생 21.9초](CottageFull.mp4) · [저항 중 스킵 8.9초](CottageSkip.mp4) · [은발 소녀](CottageResistance.png) · [검을 집어 드는 주인공](CottageDraw.png)

| 정상 영상 시점 | 확인할 동작 |
|---|---|
| 0~4.7초 | 문턱에서 추격과 숲 HUD가 사라진다. 느낌표 뒤 침대 옆 바닥에 놓인 검으로 다가간다. |
| 4.7~7.4초 | 화면 전체에 푸른빛이 번진다. 할머니 앞에 선 은발 소녀가 떨리는 손으로 검을 든다. 왕은 입구에서 위를 보며 접근한다. |
| 7.4~10.3초 | 붉은 실루엣으로 전환한다. 왕이 창으로 소녀를 들어 올린 뒤 내던진다. 검은 바닥에 떨어지고 충격과 함께 암전한다. |
| 10.3~15초 | 같은 자리에 낡은 검이 놓여 있다. 검은 머리의 주인공이 [기획서의 두 대사](../Story_Dungeon.md)를 한다. |
| 15~18.5초 | 주인공이 몸을 숙여 검을 집어 들고 붉은 망토를 두른다. 가시 문이 바닥에서 솟는다. |
| 18.5초 이후 | 문까지 걷는 필수 구간이다. 전투방에 도착하면 HUD와 입력이 돌아온다. |

Unity 테스트 복사본에서 문턱 근처로 주인공을 옮긴 뒤 문까지 이동시켰다. HUD를 포함한 게임 카메라를 1280×720, 30fps로 녹화했다. 스킵 영상은 저항 중 Space를 눌렀고 약 5.5초에 필수 보행이 시작된다. 두 영상 모두 무음이며 숲 전체를 통과하는 영상은 위의 잠입과 추격 링크를 사용한다.

[연출 순서·카메라](../../Assets/_Project/Scripts/Zone/CottageCutscene.cs) · [저항과 습격](../../Assets/_Project/Scripts/Zone/CottageMemory.cs) · [빛과 옷감](../../Assets/_Project/Scripts/Zone/CottageEffects.cs) · [시트 생성](../../Tools/BakeCottage.ps1) · [재생·스킵 테스트](../../Assets/_Project/Tests/PlayMode/CottageTests.cs)
=======
>>>>>>> Stashed changes

## 오두막 회상과 동화

[정상 재생 21.9초](CottageFull.mp4) · [저항 중 스킵 8.9초](CottageSkip.mp4) · [은발 소녀](CottageResistance.png) · [검을 집어 드는 주인공](CottageDraw.png)

| 정상 영상 시점 | 확인할 동작 |
|---|---|
| 0~4.7초 | 문턱에서 추격과 숲 HUD가 사라진다. 느낌표 뒤 침대 옆 바닥에 놓인 검으로 다가간다. |
| 4.7~7.4초 | 화면 전체에 푸른빛이 번진다. 할머니 앞에 선 은발 소녀가 떨리는 손으로 검을 든다. 왕은 입구에서 위를 보며 접근한다. |
| 7.4~10.3초 | 붉은 실루엣으로 전환한다. 왕이 창으로 소녀를 들어 올린 뒤 내던진다. 검은 바닥에 떨어지고 충격과 함께 암전한다. |
| 10.3~15초 | 같은 자리에 낡은 검이 놓여 있다. 검은 머리의 주인공이 [기획서의 두 대사](../Story_Dungeon.md)를 한다. |
| 15~18.5초 | 주인공이 몸을 숙여 검을 집어 들고 붉은 망토를 두른다. 가시 문이 바닥에서 솟는다. |
| 18.5초 이후 | 문까지 걷는 필수 구간이다. 전투방에 도착하면 HUD와 입력이 돌아온다. |

Unity 테스트 복사본에서 문턱 근처로 주인공을 옮긴 뒤 문까지 이동시켰다. HUD를 포함한 게임 카메라를 1280×720, 30fps로 녹화했다. 스킵 영상은 저항 중 Space를 눌렀고 약 5.5초에 필수 보행이 시작된다. 두 영상 모두 무음이며 숲 전체를 통과하는 영상은 위의 잠입과 추격 링크를 사용한다.

[연출 순서·카메라](../../Assets/_Project/Scripts/Zone/CottageCutscene.cs) · [저항과 습격](../../Assets/_Project/Scripts/Zone/CottageMemory.cs) · [빛과 옷감](../../Assets/_Project/Scripts/Zone/CottageEffects.cs) · [시트 생성](../../Tools/BakeCottage.ps1) · [재생·스킵 테스트](../../Assets/_Project/Tests/PlayMode/CottageTests.cs)
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36

[옛 HUD](../RubyReady.png) · [피격과 쿨다운](../RubyCooldown.png) · [황혼 숲 전체](DuskMap.png) · [잠입과 추격](DuskHunt.mp4) · [숲 원화](../../Assets/_Project/Art/RedHood/Phase1Woods.png) · [당시 이동 미리보기](ForestWalk.html) · [생성 원본](Source/Phase1Woods.png)

### 당시의 구성

- 2960×1665px의 배경에 PPU 37을 적용해 월드 80×45유닛의 숲을 만들었다. 중앙 기준 입구는 약 (−25.36, −20.87), 오두막은 (25.41, 10.26)이었다. 충돌 지점은 1672×941 원화의 좌상단 기준이었다.
- [장 제목](../ForestChapter.png)이 사라진 뒤 [첫 속삭임](../ForestVoice.png)을 보여 주고 오두막까지 46·28·13유닛에서 늑대, 할머니의 침묵, 문을 열어 달라는 단서를 보였다. 경계·발각·문 근처에서 대사가 가려져 일찍 발각되면 할머니 단서를 놓칠 수 있었다.
- 늑대 여섯 마리가 순찰했다. 정면 76도, 거리 5.4유닛 안에 약 0.44초 노출되거나 선제공격을 하면 추격이 시작됐다. 2.6초 간격으로 화면 밖에서 최대 네 마리씩 합류했다. 총 증원 열두 마리, 동시 생존 열다섯 마리를 상한으로 시험했다.
- [숲 바닥](../../Assets/_Project/Art/RedHood/RunForest.mat)과 지형 마스크, 시야 차단과 경로를 함께 검토했다. 추격 중에는 플레이어 위치에서 역방향으로 길을 계산해 부하들이 공유했다. 늑대를 한 마리도 죽이지 않고 오두막에 들어가는 플레이도 가능했다.
- 문턱에서 추격과 숲 HUD가 사라지고, 검을 찾아 저항의 기억을 본 뒤 동화해 문으로 자동 이동했다. [옛 보행 영상](../Stride360.mp4)과 당시의 자리·무기 배치는 기록용이다.

### 이미지 생성 기록
내장 이미지 생성 도구에 SunsetWoods.png를 참고 이미지로 전달했다. 초기 시안은 2560×1440이었다. 아래의 고해상도 버전으로 교체했다.

Create a vast continuous overhead 16:9 2D RPG pixel art LEVEL MAP, same world as this reference. OUTPAINT conceptually to FOUR TIMES reference width and FOUR TIMES height, with a whole forest and a single small lonely cottage as destination. Camera zoomed FAR OUT to see 16 screens of game. Extremely detailed native pixel art with crisp tiny pixel clusters. Full-bleed borderless rectangular terrain in strict 3/4 top-down orthographic view, trunks vertical, see roofs, NO sky, NO horizon, absolutely no foreshortening. Constant scale everywhere. Use the same rich warm rusty crimson orange and copper tree crowns, pale birches, muted olive ochre autumn woodland ground with scattered golden leaves and pools of peach sunset light and long violet diagonal shadows as supplied reference.
Most important: a SINGLE THIN modest winding foot trail of muted worn light brown dirt, only about 2% of the image width, clearly continuous all the way from bottom edge at x=22% to the doorstep of a cottage in the UPPER RIGHT quadrant at x=80%, y=21%. Let the visible, unbroken little dirt trail wander in graceful irregular S bends among the trees, crossing center of canvas. Do NOT make a road or a fork. Blend the edges into leaf litter, moss and grass. No other paths. Leave ample freely traversable grassy terrain on both sides of this trail for exploration. At destination, ONE small but beautifully readable old fairytale grandmother's half-timbered cream plaster cottage with a weathered burgundy shingle pitched roof, stone chimney, dark windows, clearly seen south-facing wooden door with a doorstep. Cottage about 10% of total image width. Tiny broken picket fence off to ONE side, not blocking access. Surround by trees BEHIND cottage. A gnarled oak with one small strip of red cloth tied to it partway up the route. A small blue shadowed forest pool with rocks well away from trail near middle left edge. Weathered stumps and a few fallen apples. Vary density with dozens of irregular natural little tree stands featuring red oaks, golden pairs of white birches, ferns, little rocks, fallen logs, tiny wildflowers, leaf-covered clearings; keep traversable throughout. Individual tree crowns 4 to 6 percent of total canvas width, distributed over entire area including foreground. Dense outer forest around edges. Absolutely NO characters, animals, text, HUD, markings, map symbols, borders, grid, callouts, or separate panels. This is the actual playable ground background spanning many camera screens.

### 오두막과 소품

내장 이미지 생성 도구를 사용했다. [실내](../../Assets/_Project/Art/RedHood/Cottage.png), [검](../../Assets/_Project/Art/RedHood/OldSword.png), [가시 문](../../Assets/_Project/Art/RedHood/ThornGate.png)을 각각 PPU 32로 내보냈다.

Full bleed landscape 16:9 crisp pixel art actual gameplay background for a dark fairytale RPG. Single interior of a small devastated grandmother's rustic forest cottage, three-quarter top-down fixed orthographic camera from overhead looking down at floor, cozy but tragic, very detailed hand-clustered SNES 16 bit pixel art. NO people or bodies. Entire bottom 75% is warm aged wooden plank floor seen from above. A smashed dining table broken in half, scattered chairs and shattered plates at left, fireplace dark at far left. A torn cream quilt bed along RIGHT WALL, pillow to north, seen from above, broken spindle. Old dried dark brown-red blood spatters scattered on floor and some smeared across planks, long claw marks. A broken small window at upper left admitting subdued peach golden autumn sunset across dark purple warm interior. IMPORTANT: center of image is empty wooden floor, leave walking space from bottom center toward bed. Center back wall plain timber for a magical portal to be added later. No carpet. No weapons or swords, no portals, no text, UI, no black margins, no sky, no perspective horizon, no character.

Create a transparent background pixel art RPG props sprite sheet with exactly two separate isolated props spaced in two equal columns. Wide landscape image ratio 2:1. LEFT HALF centered: a single freestanding upright ancient dark wooden gothic arch doorway portal, entirely open to glowing crimson mist inside, heavy stone arch wrapped in dark thorny vines with a few small red roses, viewed from front, flat base. RIGHT HALF centered: one upright vertical medieval worn heavy two-handed greatsword, straight symmetrical wide grey iron blade pointing down, tarnished brass crossguard, brown leather long handle on top, tip down. No other props, NO person, no ground or shadows. Keep each prop entirely in its own half, use nearly full height, leave transparent margin everywhere. Crisp limited palette chunky 16-bit pixel art dark storybook fantasy game sprites, black outlines. No text.

### 노을 숲 고해상도 버전과 늑대

[Unity 카메라 확인](HD/WoodsCapture.png) · [맵 전체](HD/Overview.png) · [늑대 모션 시안](WolfMotion.gif) · [16프레임](../../Assets/_Project/Art/RedHood/WolfMotion.png)

- 2560×1440 시안에서 1440×810 영역을 가로 320px, 세로 180px 겹쳐 네 장으로 분할했다. 각 장을 내장 이미지 생성 도구로 다시 그린 다음 색 차이가 작은 경계를 찾아 결합했다. 배경 2960×1665, PPU 37. 주인공과 카메라는 기존 월드 크기를 유지한다.
- 늑대 시트는 80×64 크기 4열 4행이며 아래쪽에서 3px가 발 기준이다. 0~3 대기와 웅크림, 4~7 달리기, 8~11 도약 준비·물기·착지, 12~15 피격과 쓰러짐이다. 예고 0.5초, 도약 0.22초, 착지 후 0.38초 정지. 그림은 좌우 반전, 실제 도약은 플레이어 쪽으로 방향을 고정한다.
- GIF는 스프라이트 순서를 확인하는 합성 시안이다. 카메라 확인용 이미지는 Unity 테스트 복사본에서 1280×720 렌더 텍스처에 HUD를 포함해 기록했다. 늑대의 움직임을 멈추고 한 마리를 주인공 근처에 배치한 구도다.

### 이전 버전의 탐색과 전투 연출

[Unity 장면 미리보기](LivingForest.mp4)에서 연못, 붉은 천이 걸린 나무, 늑대와의 교전을 차례로 볼 수 있다. 검증용 복사본에서 카메라 위치를 바꾸고 늑대 한 마리만 남겨 입력을 재생했다. 영상에는 HUD와 소리가 없다.

- 원본 숲 위에 `LivingWoods.shader`를 적용한다. `WoodlandMask`의 좌표는 1184×666 개요도 기준이다. 수관, 샛길, 흙길 위 풀, 수면을 RGBA 채널별로 지정한다. 오두막부터는 원래 재질로 돌아간다.
- 연못 방면, 자작나무 사이, 큰 나무 아래쪽으로 돌아가는 세 구간은 모두 기존 길로 합류한다. `ForestAmbience.Crossings`에서 반딧불이 출발하는 지점과 다음 빈터를 정한다. 새로 길을 옮길 때는 `ClearingsConnectWithoutCrossingTrunks`로 충돌을 확인한다.
- 늑대는 웅크릴 때 정한 방향으로 도약한다. 세 줄의 예고는 방향 표시이며 실제 피해는 도약 중 이동 선분과 플레이어의 거리로 결정한다. 단검은 명중한 공격만 28ms, 마지막 공격은 64ms 추가로 자세를 유지한다. 회피는 기존 거리와 시간을 유지하며 초반에 더 빨리 이동한다.

### 내장 생성 도구 프롬프트

RESTORE and REDRAW the supplied blurry cropped section of an existing autumn forest RPG tilemap as immaculate, razor sharp detailed hand-pixelled bitmap game art. Strict exact registration: all trees roots, paths, trunks, buildings, bushes, logs, cropped objects and shadows stay in EXACT same positions and sizes as original, and preserve exact boundaries and framing right to edges because adjacent crops must match. No zoom, no pan. 16:9 full bleed. Keep the rich russet crimson maple crowns, golden birches and direction of light but improve readability on the ground: simplify muddy noisy orange areas into restful matte mossy muted warm olive umber grass patches with distinct small individual pixel tufts, small isolated fallen leaves, little groups of fern fronds. Lower the contrast and saturation on the grassy floor slightly. Crisp precise contour pixels on bark, individual leaf clusters, sharp rock facets, tiny flowers. Strong clean dark edge definition. Pixel art only, no blur, no airbrushing, no depth of field, no new paths, no added major objects or figures or UI or text. Faithful high definition remaster of same map section.

Draw a production-ready 4 columns by 4 rows animation game sprite atlas, exactly sixteen frames of the SAME dark charcoal wolf enemy from reference. Transparent background. 4:3 canvas. Each cell contains one entire wolf with wide space around it. Keep every cell separate, no overlap, same size same direction facing LEFT in every frame, side view from a slight top-down angle. Pixel art matching supplied reference, bristling mane with warm peach sunset highlights, violet dark grey fur, ivory fangs, tiny bright red eye, fluffy tail. NO ground shadows, borders, text, marks, motion effects. All 4 rows horizontal exactly aligned and equally spaced. Row 1 four poses: wolf standing alert, sniffing lowering head, low threatening snarl, very low deeply coiled crouch ready to launch. Row 2 four consecutive dynamic RUN CYCLE poses: forelegs stretched ahead hind legs extended back, forepaws land hind legs swing forward, paws tucked in below body, hind legs push off with forelegs reaching. Row 3 four dramatic attack poses: crouch snarling jaws open, leaping horizontally baring teeth, snapping jaws lunging with forelegs extended, landing low with paws braking. Row 4: hurt recoiling head up, staggering, collapsing onto front legs, lying dead completely flat. Uniform sprite scale. No sprites touching. Strict 4 x 4 evenly spaced grid.

</details>
