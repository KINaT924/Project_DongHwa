# 동화 | 카드부터 숲까지의 픽셀아트 제작 기록

[게임 화면 및 검증](Velvet.md)

2026년 12월 27일 작업에서 imagegen으로 제작한 원화다. 생성한 PNG를 프로젝트 [화면 UI 폴더](../Assets/_Project/Art/Interface/Resources)에 복사했다. Unity가 텍스처를 불러오고 게임이 각 그림의 범위를 골라 그린다. 등급, 능력치, 설명, 키 이름은 화면 언어와 실제 도전 상태에 맞춰 별도로 표시한다. 배포 자료를 정리할 때 생성형 AI 사용 내역에 이 목록을 포함한다.

| 파일 | 구성 | 용도 |
|---|---|---|
| VelvetFaces | 3열 2행 | 빨간 망토, 잭과 콩나무, 신데렐라, 앨리스, 헨젤과 그레텔, 피리 부는 사나이 |
| VelvetBack | 한 장 | 공개 전 공통 뒷면 |
| VelvetTable | 한 장 | 카드 선택, 기술, 유물, 상점의 천 |
| VelvetSeals | 2열 2행 | 후드를 쓴 모습, 청록 목도리, 늑대인간 왕, 운영자 |
| VelvetBlades | 3열 1행 | 오두막에서 고르는 대검, 한손검, 쌍검 |
| VelvetArts | 3열 3행 | 강격, 쌍월, 달무리, 쇄도, 패링, 회피, 단검, 붉은 천, 금화 |
| VelvetBinding | 모서리 19%씩 | 장미 장정. 모서리 크기를 유지하고 안쪽만 늘린다. |
| VelvetRelics | 4열 4행 | RelicId 순서대로 유물 16개 |
| VelvetFangs | 3열 1행 | 지휘관 드롭, 소지품, 전투 HUD에 공통인 송곳니 3단계 |
| VelvetGoods | 2열 2행 | 약병, 숲으로 가는 문, 유물 가방, 기술서 |
| VelvetPlaces | 1열 3행 | 할머니의 집, 도축장, 공동묘지 선택 화면 |
| VelvetWilds | 한 장 | 전체 지도 바탕 |
| VelvetPins | 3열 3행 | 오두막, 갈고리, 종루, 모루, 상점, 지휘관, 상자, 정예, 왕 |
| VelvetCrests | 1열 2행 | 시련 완료, 패배 |

## 생성 지시문

### [VelvetFaces.png](../Assets/_Project/Art/Interface/Resources/VelvetFaces.png)

```text
Original video game art asset. A perfectly square, flat, edge-to-edge pixel art sprite atlas of exactly SIX illustrated tarot card faces in an exact 3 columns by 2 rows grid (each cell exactly 1/3 image width and 1/2 image height). Six independent portrait compositions, all the same size, touching edge to edge, no gaps no margin no perspective. Full bleed, no borders, no text, no letters, no logos, no numbers or runes. Rich handcrafted 16-bit pixel art, coarse even pixel clusters as if each card was 88 x 132 pixels. Dramatic chiaroscuro, brooding near-black backgrounds, tiny sparkling stars, dark medieval European folktale, luminous backlight framing each highly legible central subject. Jewel-tone limited palettes with cream highlights. Readable at thumbnail scale.
Top left RED: in profile a small traveler in a huge flowing blood red hood, dark bob and pale face looks left in the foreground under a gigantic black wolf silhouette with a single amber eye and a full ivory moon behind them, thorn forest. Top center GREEN: tiny silhouette of a climbing boy on a massive twisting green beanstalk reaching a golden castle floating atop clouds at dawn. Top right BLUE: beautiful luminous pale blue glass high heel slipper facing left resting on dark steps under a large antique midnight clock with ticks only. Bottom left VIOLET: a white rabbit with red eyes and dark waistcoat clutching a golden pocket watch in a whirlpool of violet mushrooms. Bottom center AMBER: a sinister crooked gingerbread cottage with flaming orange windows and candy cane gate looming over two very small silhouettes of children holding hands. Bottom right TEAL: mysterious piper with feathered pointed hat and green cloak in profile playing a horizontal golden flute with black rats along the bottom in turquoise moonlight. Strong pixel edges, no gradients or painterly strokes. No extra cards.
```

### [VelvetBack.png](../Assets/_Project/Art/Interface/Resources/VelvetBack.png)

```text
Game sprite texture. Full bleed exact 2:3 portrait composition. One antique tarot card BACK design fills the entire image, flat straight-on. No space outside the design. Authentic chunky pixel art with deliberate stair step outlines and compact square pixels, as if created at 72x108 and nearest-neighbor enlarged. Limited antique palette. Near-black deep burgundy embossed leather field with faint harlequin diamond pattern, thin tarnished gold keyline very near the edge and beautiful symmetrical climbing briar and leaf ornaments in four corners. Bold iconic emblem at exact center: a single large ornate ivory-gold skeleton KEY standing vertically, its bow a circular antique gothic rose window with small faceted ruby red inset, flanked by curved crescent-shaped mirrored thorn branches. Tiny champagne stars and red inlaid lozenges. Readable in miniature, purposeful negative space, high contrast, controlled light, vintage gothic dark fairytale. Perfectly rectangular straight edges, no tabletop, no margins, no letters no numbers no writing no shadow, no gradient or airbrush.
```

### [VelvetTable.png](../Assets/_Project/Art/Interface/Resources/VelvetTable.png)

```text
Wide 16:9 landscape full-screen background for a gothic fairytale pixel art card game. Straight top-down overhead view, filling entire image with a beautiful near-black peacock green velvet tabletop playmat, muted subtle woven damask design, slightest pool of teal light in middle. The CENTRAL 75% is utterly EMPTY, very dark, tranquil, matte and evenly shaded for cards added later. No writing, no cards, no hands. Dramatic detail and objects ONLY CROPPED AT THE EXTREME EDGES. Narrow edge band with tarnished gold inlaid corner filigree, very fine parallel gilded lines, a few small ruby studs. TOP LEFT EDGE a small cluster of lit drippy votive candles and wax puddles casting amber light, BOTTOM LEFT cut-off spine of an antique closed book with a red ribbon, TOP RIGHT corner glinting bronze candleholder, BOTTOM RIGHT CORNER cropped dark crimson roses with black thorn branches. A few tiny fallen rose petals at left and right edges. Profound mysterious candlelight and soft shadows. Exquisite handcrafted 16-bit pixel art, crisp clearly visible evenly sized pixel clusters and stair steps, as if created at 512x288. No vectors, no photograph, no blur, no labels, no interface, no text. Leave the entire center empty from top to bottom.
```

### [VelvetSeals.png](../Assets/_Project/Art/Interface/Resources/VelvetSeals.png)

```text
Exactly FOUR small matching character portrait medallion sprites in a 2x2 square atlas on pure transparent background, no text or drop shadows. Each centered in one equal square quadrant, at 25% and 75% x and y. Each ornate round portrait same size, occupies 90% of cell. Clear empty space separating all four. True chunky retro 16-bit JRPG pixel art designed to read at only 48x48 pixels, low resolution stair-stepped pixels, limited palette, black ink outlines, high contrast faces, no antialias. Each cameo has a circular thin tarnished brass rim and a small red lozenge at bottom, black interior, bust head filling circle. 
TOP LEFT: young adult fairytale heroine facing right in 3/4 closeup, short messy dark brown-black bob, pale skin, determined dark eyes, deep crimson RED HOOD framing head with thin gold trim, tiny lock of black hair over forehead.
TOP RIGHT: THE SAME protagonist facing right but this time hood off, windswept short bob of near-black hair, teal blue scarf at neck, dark navy tunic.
BOTTOM LEFT: snarling massive sinister dark grey wolf KING head facing left with a gold crown of tall jagged spikes and burning orange eye, imposing sharp teeth.
BOTTOM RIGHT: the grim mysterious hooded game master wearing a black-purple robe, face in complete black shadow except for two tiny bright amber eyes, ornate gold trim on hood. No other symbols or decorations outside the 4 circular medallions.
```

### [VelvetBlades.png](../Assets/_Project/Art/Interface/Resources/VelvetBlades.png)

```text
Wide 3:1 game asset sprite sheet of three separate fantasy weapon inventory icons in one horizontal row on transparent background. Three equally sized square cells, centered at x 16.67%, 50%, 83.33%. Clear margins. Only three beautiful groups of weapons, NO frames, NO lettering or UI or shadows, no background. Exquisite hand placed 16-bit pixel art from a gothic fairy tale RPG, each sprite looks created at about 60x60 and scaled up. Chunky pixels, strong clear iconic silhouettes, jet black pixel outlines, silver ivory highlights, dark cold steel, ornate antique gold hilts inlaid with ruby gems, leather wrapped handles. First cell: one broad heavy two-handed silver greatsword, very wide chunky blade, broad center gold engraved blood groove, large winged crossguard with amber center, pointing upper right, two handed long handle bottom left. Second cell: one graceful very slim one-handed longsword with elegant basket guard, small teal inlay, handle at bottom left, thin silver point upper right. Third cell: a symmetrical pair of matching twin shorter blades crossed into X, ornate dark red blades with bright silver edges, crimson leather grips down at bottom with short flowing red tassels. No other items. All three groups fully visible, same scale and evenly spaced with no overlap.
```

### [VelvetArts.png](../Assets/_Project/Art/Interface/Resources/VelvetArts.png)

```text
A game asset sprite atlas containing NINE distinct crisp 16-bit gothic RPG ability icons isolated on transparent background. EXACT 3 columns by 3 rows, each icon centered in one equal square quadrant with generous transparent gaps and margins. No frames, borders, tiles, text, writing, or background. Perfect square sheet. Professional true low-res 24x24 pixel art scaled up, few bold color clusters, dark ink outlines, high contrast and recognizable even at thumbnail size, bright glints, cohesive limited palette of ivory, antique gold, dark steel, deep red, teal blue. Very simple.
ROW 1: left = single broad steel greatsword pointing DOWN impacting golden sparks on cracked rock (slam skill); middle = two parallel pale blue and white diagonal crescent energy slashes; right = one swirling silver-blue circular ring of sharp wind with empty center.
ROW 2: left = red sword blazing horizontally to the right with trailing golden dash speed lines; middle = ornate small upright teal steel kite shield with brilliant shining gold glint at upper edge; right = small brown leather boot with white feather wing on the heel and wind streaks.
ROW 3: left = a single small ornate dagger wrapped in red ribbon; middle = crimson gold-edged flowing red scarf with magical pale glints; right = tiny stack of shiny golden coins with an embossed star. No extra objects. Real transparent alpha outside each sprite.
```

### [VelvetBinding.png](../Assets/_Project/Art/Interface/Resources/VelvetBinding.png)

```text
Original game UI asset. One completely blank square dark panel fills the ENTIRE square image, perfectly straight front view. No text no graphics in center. This will be nine-sliced. Exquisite true chunky pixel art in old gothic fairytale RPG style, strong hand placed pixels, 240x240 resolution appearance. Near-black blue-green ink leather book cover with extremely subtle faded pressed damask motifs, almost solid dark center. Perfect straight thin double aged gold engraved rules parallel to each edge just 2% inset from edge, UNBROKEN straight lines along middle 80% of each edge, no elements at middle of edges. Each of the FOUR CORNERS ONLY has a tiny richly detailed ruby red rose with tarnished brass thorn leaf scrollwork intertwining with gold line within a 12% corner square. Restrained, delicate, all decoration kept tight in corners so it can be cut into nine pieces. Central 80% plain dark velvet with no subject, blank space. Perfect square full bleed, no spine or perspective, NO icons, no light source, no drop shadow, no emboss gradients, no outside margin.
```

### [VelvetRelics.png](../Assets/_Project/Art/Interface/Resources/VelvetRelics.png)

```text
Pixel art RPG inventory atlas. STRICT 4x4 SQUARE GRID, SIXTEEN independent isolated fantasy item icons evenly spaced on TRUE TRANSPARENT BACKGROUND. Exact equal-sized cells with generous padding all sides, icons centered at x and y 12.5%, 37.5%, 62.5%, 87.5%. Never touch cell boundaries. No boxes or tiles, no grids, NO type or text, no environmental shadows. Each figure centered, very legible against dark background. Exquisite dark gothic storybook items, thick dark pixel outlines, super crisp hand placed looking large visible square pixels as if designed at 32x32, low color count with bright jewel accents, clear simple silhouettes.
First row left to right: 1 a small red apple with withered leaf, 2 an oblong blue-gray rectangular whetstone with scrape marks, 3 antique golden hourglass with turquoise sand, 4 silver handbell with small blue ribbon.
Second row: 1 a golden sewing thimble, 2 round black spiky sewing button with ruby center, 3 square brass belt buckle with dark leather strap, 4 a spool of deep red thread.
Third row: 1 a worn brown leather tall boot, 2 thick tan rope tied in a large elaborate knot, 3 a handheld silver mirror with cracked pale blue glass, 4 brown leather hunter's glove.
Fourth row: 1 an anatomical heart shaped ruby red jewel, 2 folded ivory handkerchief with a red stain, 3 a rusty golden royal crown with red jewels, 4 a curled wreath of black thorny briars with a few red leaves. Pixel art, empty padding, exactly 16 items and nothing else.
```

### [VelvetGoods.png](../Assets/_Project/Art/Interface/Resources/VelvetGoods.png)

```text
Four isolated gothic fantasy pixel art inventory item icons for a dark fairy tale action RPG. Square atlas, two equal columns by two equal rows. Each item occupies only 78 percent of an equal cell, center positions x25%,75%, y25%,75%. Real transparent alpha background. No border or labels. Clean, simple readable 32 by 32 sprite aesthetic upscaled nearest neighbour, hand placed chunky pixels, high contrast pixel highlights with black contours. Top left: elegant glowing dark red healing potion in a small round crystal flask with cork stopper and thin gold wire tied at neck. Top right: weathered pointed stone archway with a wooden door cracked open, a distant blue-green forest and thin path visible through doorway. Bottom left: a small ornate closed brown leather satchel with brass buckle and a tiny red scarf tied on strap. Bottom right: one closed deep purple leather spellbook with two ivory page ribbons, crescent moon symbol on front and engraved metal corner pieces. No text, no other objects.
```

### [VelvetPlaces.png](../Assets/_Project/Art/Interface/Resources/VelvetPlaces.png)

```text
Portrait game texture atlas, proportions 3:5. Exactly THREE distinct widescreen 16:9 pixel art menu BACKGROUNDS stacked vertically edge to edge in THREE perfectly equal-height horizontal strips, each filling the full width and precisely one third of the height. No bars, frames, no gaps, no lettering, no UI, no symbols. Dramatic atmospheric 16-bit gothic dark fairy tale pixel art. Clearly defined chunky pixel clusters, rich light and shadow. Top-down flat still life in each. Each background is very dark and almost empty. Intricate recognizable objects hug the very edges ONLY, cropped, to frame the view. Leave center 70% width in ALL three entirely clear and almost black for text. No faces.
TOP THIRD: Grandmother's cottage dining table with very dark walnut planks, antique red checked cloth and warm lit tallow candle cropped at upper left, loaf of bread and dried herbs at far right, distressed white bobbin lace at bottom left, tiny red sewing thread along bottom edge. Cozy amber with sinister detail. 
MIDDLE THIRD: butcher's chopping block of dark blood-red planks with huge stained cleaver cut off at upper LEFT edge, heavy iron meat hook and hanging chain cropped at far RIGHT, a few ominous scratches and tiny rust spots, deep shadows, no meat.
BOTTOM THIRD: graveyard cold moonlit dark slate stone altar, small faded ivory skull cropped on far lower left, white wilted lilies, ivy at top left, melted votive candles at far right edge, tiny moths. Desaturated teal shadows. Restrained details in extreme corners only. Three stacked scenes of EXACT equal height, no frame, no bright center.
```

### [VelvetWilds.png](../Assets/_Project/Art/Interface/Resources/VelvetWilds.png)

```text
Wide landscape 16:9. Full screen menu background ART ONLY of a dark antique hunter's forest map, no actual map diagram, no UI. High quality 16-bit pixel art in manner of an antique print. Almost black desaturated midnight teal ink on textured old paper. Beautiful decorative cutaway copperplate etching silhouettes arranged ONLY along the extreme left and right edges, dark distant evergreen trees, fingerlike crooked bare branches curling in from bottom corners with one or two tiny red berries. Fog among distant mountains in soft desaturated petrol blue. In the extreme TOP LEFT corner ornate old copper compass rose star with no letters and slender needle with ruby tip. TOP RIGHT corner small pale waning crescent moon behind a few tiny stars and a raven perched on a branch silhouetted in front of it. Very subtle fine antique gold hairline border with engraved cornerwork. The middle 75 percent of this image from top to bottom must be visually quiet, near-black faint blue green textured blank paper, almost invisible faded contour lines only, for text and graphics added later. Very dark central background. No roads, no lettering, no numbers no icons, no panels, no writing at all, no figures, no grids, no cards. Evocative melancholy fairytale wilderness, coherent handcrafted sharp pixels.
```

### [VelvetPins.png](../Assets/_Project/Art/Interface/Resources/VelvetPins.png)

```text
A game asset sheet with exactly nine beautiful tiny miniature location markers, gothic European folktale pixel art for a dark forest RPG. TRUE transparent background. Nine individual objects centered on an evenly spaced square 3 by 3 invisible grid with generous gaps. Exact cell centers (1/6, 3/6, 5/6 along both axes), each object about 75% of its cell. No squares, NO text, no writing, no frames, no circles or pins. Same size. Clear distinct silhouettes, dark ink outlines, strong cream highlights, gold and ruby, rich dark teal shadows, bold chunky SNES pixel clusters as if each was only 22x22 pixels. Readable at 26x26. 
Top left a tiny crooked cottage with a warm glowing window, red roof and chimney. Top middle one steel butcher's hook dangling from a short rusty chain. Top right an old stone bell tower with a bronze bell. 
Middle left a blacksmith's iron anvil with raised hammer and orange sparks. Middle one quaint market stall with striped ochre awning. Middle right a crimson pennant flag with golden wolf motif.
Bottom left one bronze locked treasure chest. Bottom center an ivory horned animal skull. Bottom right a brilliant golden royal crown set with a red ruby. Confine each to its quadrant.
```

### [VelvetCrests.png](../Assets/_Project/Art/Interface/Resources/VelvetCrests.png)

```text
2D sprite sheet combining TWO separate slender HORIZONTAL symmetrical gothic fantasy pixel art ornamental UI dividers stacked vertically. Landscape 2:1 aspect ratio sheet on truly transparent background. Each one has width about 90% of sheet and height at most 30% of sheet. Center of first design at y=25%, center of second design at y=75%, ample empty gutter between. Luminous highly readable style against a dark background. Victorian storybook brass filigree with delicate thorn branches coming outward to points. Retro 16-bit crisp chunky pixel clusters. No panel, no text, no numbers, no shadows.
TOP divider: a jeweled bright antique gold king's CROWN at center between two open deep red roses. On both sides mirrored delicate flowing gold laurel branches and tiny star sparks extending sideways into thin gold rays with diamond tips. Triumphant, warm, shining golden.
BOTTOM divider: a single HALF BROKEN scarlet rose under a snapped iron key at center, two or three falling petals, shadowy thorny curling silver-grey vines and long narrow faded burgundy rays extending horizontally, somber and wilted. Keep both elements separate and self-contained. No framing borders or lettering.
```

### [VelvetFangs.png](../Assets/_Project/Art/Interface/Resources/VelvetFangs.png)

Production game pixel art transparent sprite atlas on a WIDE landscape 3:1 canvas with exactly THREE SEPARATED, equally spaced small UI collectible relic icons arranged in ONE horizontal row. Absolutely no text, numbers, frames, backgrounds, shadows, particles or lettering. Three equally sized square cells each containing a single aged wolf fang talisman as it evolves. Center the fang in each cell, located at 16.67%, 50%, 83.33% of the image width, centered vertically. Leave some transparent space around each. All three are recognizably the same distinctive ivory curved wolf canine tooth with its point angled toward lower left, wider root at upper right. First icon: single warm aged ivory fang dipped in dark carmine blood at its pointed tip, tied at base with a frayed red string. Second: the same fang with a garnet red fissure in the bone, antique engraved gold cap and red ribbon knot. Third: the same fang with an ornate pointed brass crown cap centered on a faceted ruby jewel, strong carmine glowing fissures on ivory with tiny white highlight and dark red ribbon. Strong design and readable bold silhouette from a distance. Grimm dark fairytale, candlelit gothic jewel tones. Detailed hand placed chunky square pixel clusters like premium 48 x 48 pixel RPG icons. Solid deep warm black pixel outline, no antialiasing, strong clean highlights. The canvas is completely transparent between icons.
