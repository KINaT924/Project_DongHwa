# 황혼 숲 · 1페이즈

**[다음 작업](../Combat_Roadmap.md) · [현재 화면](../RubyReady.png) · [피격과 쿨다운](../RubyCooldown.png)**
[황혼 숲 전체](DuskMap.png) · [잠입과 추격](DuskHunt.mp4) · [원본 맵](../../Assets/_Project/Art/RedHood/Phase1Woods.png) · [640×360 이동 미리보기](ForestWalk.html) · [생성 원본](Source/Phase1Woods.png)

기준 화면 640×360, 맵 2960×1665, 배경 PPU 37, 월드 80×45, 중앙 피벗. 배경 중심이 월드 원점일 때 입구는 약 (-25.36, -20.87), 오두막 문턱은 (25.41, 10.26)이다. HTML은 프로젝트 안에서 열어야 기존 보행 그림을 불러온다. 나무, 연못, 오두막은 배경에 포함돼 있다. HTML은 배경 확인용이다. 실제 판정과 전환은 [Run 씬](../../Assets/_Project/Scenes/Run.unity)에서 실행한다.

## Run 편집과 확인

1. Run을 열고 Game 창을 16∶9로 맞춘다. 최신 검수 화면은 1280×720이다. Scene 창은 시작 카메라 영역에 맞춰진다. 배경과 주인공, 발밑 그림자, HUD는 씬에 저장돼 있다. 순찰과 추격은 재생 중 확인한다.
2. Player를 이동한 뒤 **DongHwa → Run → 시작 위치에 카메라 맞추기**를 실행한다. 이동 불가 위치에서는 기본 입구로 돌아간다. Main Camera의 Orthographic Size가 숲 확대율이다. Run의 Pixel Perfect Camera는 꺼 둔다.
3. Ground의 [RunForest](../../Assets/_Project/Art/RedHood/RunForest.mat)와 [ForestSurface](../../Assets/_Project/Scripts/Zone/ForestSurface.cs)가 편집과 실행에서 같은 지형 마스크를 쓴다. 배경의 원점과 배율을 유지한다. 지형 변경 시 ForestMap, ForestRoutes, WoodlandMask와 실제 순찰 경로를 함께 확인한다.

## 숲 HUD와 조정 위치

| 대상 | 연결 및 시험 기준 |
|---|---|
| HUD → Forest UI | [ForestHud](../../Assets/_Project/Scripts/Zone/ForestHud.cs)의 Whispers에 첫 대사와 세 단서, Distances에 문까지의 거리 46·28·13을 둔다. 단위는 월드 유닛이다. 진입 약 3.1초 뒤부터 표시한다. 대사 간격은 최소 4초다. |
| Chapter · Voice | 장 제목과 자막은 CanvasGroup Alpha로 전환한다. 편집 중 Voice를 보려면 Chapter를 0, Voice를 1로 바꿔 보고 원복한다. [제목](../ForestChapter.png)과 [자막](../ForestVoice.png)은 체력바 교체 전 연출 자료다. |
| Objective · Alert · Door | 경계 게이지는 발각 직전까지만 보인다. 추격 중에는 첫 반응 대사와 도주 목표를 표시한다. 문까지 5유닛 미만이면 입구 안내가 우선하고 0.78유닛 미만이면 자동 진입한다. |
| HUD → HpBar | 붉은 체력과 늦게 줄어드는 금색 피해량, 25% 간격 눈금. 체력이 0일 때와 회복 직후를 확인한다. |
| HUD → Skill R | [참격 데이터](../../Assets/_Project/Data/Skills/Hero_Slash.asset)의 hudIcon과 오른쪽 아래 아이콘을 맞춘다. R 사용 시 방사형 음영과 올림 초 표시가 사라지는지 확인한다. 아이콘이 비어 있는 기술은 하단 텍스트로 돌아간다. |

## Unity 실행 순서

시련의 방 위쪽 계단 → 황혼 숲 → 우측 상단 오두막 문턱 → 자동 회상과 동화 → 가시 문 → 기존 전투방 → 보스. 승리하거나 사망하면 시련의 방으로 돌아간다. 숲부터 확인하려면 Run을 직접 재생한다.

- 시련의 방과 숲에서 WASD로 걷고 마우스로 시선과 조준을 제어한다. [보행 영상](../Stride360.mp4)처럼 상체가 마우스를 향하는 동안 발은 실제 이동량을 따라간다. 좌클릭은 공격, 우클릭은 회피, R은 메인 스킬이다.
- 목표는 늑대에게 들키지 않고 오두막에 진입하는 것이다. 늑대 6마리가 각자 숲길을 왕복한다. 정면 76도, 거리 5.4유닛 이내에서 약 0.44초간 노출되면 발각된다. 경계색이 빨갛게 변할 때 시야에서 벗어나면 경계가 풀린다. 먼저 피해를 주면 바로 발각된다.
- 추격이 시작되면 길로 연결된 화면 밖에서 최대 4마리씩 2.6초 간격으로 합류한다. 증원 총 12마리, 동시 생존 15마리까지로 시험한다. 발각 후에도 문턱에 도달하면 추격이 끝나고 오두막 연출이 시작된다.
- [ForestRoutes](../../Assets/_Project/Scripts/Zone/ForestRoutes.cs)의 지형 경계와 기존 뿌리·바위 충돌로 이동과 시야를 제한한다. 추격 시 플레이어 위치에서 역방향 너비 우선 탐색을 한 번 수행하고 늑대들이 결과를 공유한다. [ForestHunt](../../Assets/_Project/Scripts/Zone/ForestHunt.cs)에서 배회 지점, 시야와 증원을 조정한다. 테스트의 ForestCanBeCrossedWithoutCombat은 발각 없이 통과하는 한 가지 이동 기록이다.
- 오두막에서는 Space·Esc·패드 Start로 회상을 건너뛴다. 문까지 걷는 구간은 항상 재생한다. 2페이즈는 적을 전부 처치하고 북쪽 문으로 이동한다.
- [ForestMap](../../Assets/_Project/Scripts/Zone/ForestMap.cs)은 1672×941 원화의 좌상단 좌표를 사용한다. 배경을 교체하면 장애물과 문턱, 늑대 위치를 함께 검토한다.
- 추격 증원은 예약한 4마리마다 첫 개체가 지휘관이다. 일반 전투방마다 첫 적도 지휘관이다. [소집 영상](PackRally.mp4)은 실제 첫 방의 적 넷을 정해진 위치에 세우고 AI를 재개한 기록이다. [방향별 보행](DirectionWalk.mp4)은 같은 시선과 걸음 입력을 두 형태에 적용한 테스트 장면이다.
- 전투의 빨간 망토는 32방향 보행·대검 공격·패링, 늑대는 좌우 반전하는 16프레임 시트를 사용한다. 2페이즈는 기존 순차 전투방을 사용한다.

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

## 이미지 생성 기록
내장 이미지 생성 도구에 SunsetWoods.png를 참고 이미지로 전달했다. 초기 시안은 2560×1440이었다. 아래의 고해상도 버전으로 교체했다.

Create a vast continuous overhead 16:9 2D RPG pixel art LEVEL MAP, same world as this reference. OUTPAINT conceptually to FOUR TIMES reference width and FOUR TIMES height, with a whole forest and a single small lonely cottage as destination. Camera zoomed FAR OUT to see 16 screens of game. Extremely detailed native pixel art with crisp tiny pixel clusters. Full-bleed borderless rectangular terrain in strict 3/4 top-down orthographic view, trunks vertical, see roofs, NO sky, NO horizon, absolutely no foreshortening. Constant scale everywhere. Use the same rich warm rusty crimson orange and copper tree crowns, pale birches, muted olive ochre autumn woodland ground with scattered golden leaves and pools of peach sunset light and long violet diagonal shadows as supplied reference.
Most important: a SINGLE THIN modest winding foot trail of muted worn light brown dirt, only about 2% of the image width, clearly continuous all the way from bottom edge at x=22% to the doorstep of a cottage in the UPPER RIGHT quadrant at x=80%, y=21%. Let the visible, unbroken little dirt trail wander in graceful irregular S bends among the trees, crossing center of canvas. Do NOT make a road or a fork. Blend the edges into leaf litter, moss and grass. No other paths. Leave ample freely traversable grassy terrain on both sides of this trail for exploration. At destination, ONE small but beautifully readable old fairytale grandmother's half-timbered cream plaster cottage with a weathered burgundy shingle pitched roof, stone chimney, dark windows, clearly seen south-facing wooden door with a doorstep. Cottage about 10% of total image width. Tiny broken picket fence off to ONE side, not blocking access. Surround by trees BEHIND cottage. A gnarled oak with one small strip of red cloth tied to it partway up the route. A small blue shadowed forest pool with rocks well away from trail near middle left edge. Weathered stumps and a few fallen apples. Vary density with dozens of irregular natural little tree stands featuring red oaks, golden pairs of white birches, ferns, little rocks, fallen logs, tiny wildflowers, leaf-covered clearings; keep traversable throughout. Individual tree crowns 4 to 6 percent of total canvas width, distributed over entire area including foreground. Dense outer forest around edges. Absolutely NO characters, animals, text, HUD, markings, map symbols, borders, grid, callouts, or separate panels. This is the actual playable ground background spanning many camera screens.

### 오두막과 소품

내장 이미지 생성 도구를 사용했다. [실내](../../Assets/_Project/Art/RedHood/Cottage.png), [검](../../Assets/_Project/Art/RedHood/OldSword.png), [가시 문](../../Assets/_Project/Art/RedHood/ThornGate.png)을 각각 PPU 32로 내보냈다.

Full bleed landscape 16:9 crisp pixel art actual gameplay background for a dark fairytale RPG. Single interior of a small devastated grandmother's rustic forest cottage, three-quarter top-down fixed orthographic camera from overhead looking down at floor, cozy but tragic, very detailed hand-clustered SNES 16 bit pixel art. NO people or bodies. Entire bottom 75% is warm aged wooden plank floor seen from above. A smashed dining table broken in half, scattered chairs and shattered plates at left, fireplace dark at far left. A torn cream quilt bed along RIGHT WALL, pillow to north, seen from above, broken spindle. Old dried dark brown-red blood spatters scattered on floor and some smeared across planks, long claw marks. A broken small window at upper left admitting subdued peach golden autumn sunset across dark purple warm interior. IMPORTANT: center of image is empty wooden floor, leave walking space from bottom center toward bed. Center back wall plain timber for a magical portal to be added later. No carpet. No weapons or swords, no portals, no text, UI, no black margins, no sky, no perspective horizon, no character.

Create a transparent background pixel art RPG props sprite sheet with exactly two separate isolated props spaced in two equal columns. Wide landscape image ratio 2:1. LEFT HALF centered: a single freestanding upright ancient dark wooden gothic arch doorway portal, entirely open to glowing crimson mist inside, heavy stone arch wrapped in dark thorny vines with a few small red roses, viewed from front, flat base. RIGHT HALF centered: one upright vertical medieval worn heavy two-handed greatsword, straight symmetrical wide grey iron blade pointing down, tarnished brass crossguard, brown leather long handle on top, tip down. No other props, NO person, no ground or shadows. Keep each prop entirely in its own half, use nearly full height, leave transparent margin everywhere. Crisp limited palette chunky 16-bit pixel art dark storybook fantasy game sprites, black outlines. No text.

## 노을 숲 고해상도 버전과 늑대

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
