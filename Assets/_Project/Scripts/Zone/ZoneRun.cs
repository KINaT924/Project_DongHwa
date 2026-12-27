using System.Collections;
using System.Collections.Generic;
using DongHwa.Common;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DongHwa.Zone
{
    // A fresh Run scene is one story, or the single final trial.
    public partial class ZoneRun : MonoBehaviour
    {
        public static readonly Rect Room = new(-8.55f,-4.68f,17.1f,7.94f);
        public static readonly Vector2 CottageExit = new(0,1.40f);
        public static readonly Vector2[] Thresholds = {
            new(0,6.55f), new(13,0), new(0,-6.55f), new(-13,0)
        };
        public Vector2[] Openings => Camp?.Exits ?? Thresholds;
        Vector2[] Gates => Rewards==null ? SmallGates : Openings;
        static readonly Vector2[] SmallGates = {
            new(0,3.75f), new(8.36f,0), new(0,-4.42f), new(-8.36f,0)
        };
        [SerializeField] Player player;
        [SerializeField] RunHud hud;
<<<<<<< HEAD
        [SerializeField] Enemy enemyPrefab, bossPrefab;
        [SerializeField] SpriteRenderer exit,ground;
        [SerializeField] Material normalMaterial;
=======
        [SerializeField] ForestHud forestHud;
        [SerializeField] Enemy enemyPrefab;
        [SerializeField] Enemy bossPrefab;
        [SerializeField] SpriteRenderer exit;
        [Tooltip("오두막에서 동화하는 이 장의 주인공.")]
<<<<<<< Updated upstream
=======
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
>>>>>>> Stashed changes
        [SerializeField] CharacterData zoneHero;
        [SerializeField] Sprite cottage,gate,footShadow,rooms,homes;
        [SerializeField] Texture2D wolfAtlas;
        [SerializeField] float spawnInterval=.8f;
        [SerializeField] string hubScene="TrialHall";

<<<<<<< HEAD
        readonly Sprite[][] beasts=new Sprite[6][];
        Sprite[] BeastFrames(PackRole role)
        {
            int row=role switch { PackRole.Flanker=>1, PackRole.Brute=>2, PackRole.Elite=>3, PackRole.Commander=>4, PackRole.Archer=>5, _=>0 };
            if(beasts[row]!=null) return beasts[row];
            return beasts[row]=HuntAtlas.Create(row,owned);
        }
        readonly Sprite[] wolfFrames=new Sprite[16];
        readonly SpriteRenderer[] doors=new SpriteRenderer[4];
        readonly List<Sprite> owned=new();
        readonly List<Enemy> fallen=new();
        readonly Sprite[] landscapes=new Sprite[4];
        TrialJourney journey;
        GameplayInput controls;
        Camera follow;
        StoryViewport viewport;
        CharacterData form;
        TrialMinimap minimap;
        StoryCurtain curtain;
        RoomAtmosphere atmosphere;
        PassageView passages;
        bool atCrown;
        Vector2 fallenAt;
        float bookUntil, guardHintUntil, remedyUntil, slotHintUntil;
        bool RedKing => InBossRoom && !journey.Final && journey.Story == StoryId.RedHood;
        System.Random rng;
        int spawned,toSpawn;
        float nextSpawn,travelAfter,nextStatus;
        const float ArrivalLead = .34f;
        Vector2? wolfArrival;
        bool ending,bossDown;
        string title;
        public bool InCottage { get; private set; }
        public TrialMap Map { get; private set; }
        public int RoomIndex { get; private set; }=-1;
        public bool InBossRoom => !huntingCamp && !InCottage && (journey.Final || RoomIndex==Map.Boss);
        public bool Open => !huntingCamp && !InCottage && !InBossRoom && !PursuitActive && Map.Rooms[RoomIndex].Cleared;
        int RemainingHostiles => toSpawn-spawned+Enemy.Alive.Count+PackTotal-(pursuit?.Entered ?? 0);
        public static Vector2 ClampToRoom(Vector2 p,Rect? bounds=null)
        {
            var r=bounds??Room;
            return new Vector2(Mathf.Clamp(p.x,r.xMin,r.xMax),Mathf.Clamp(p.y,r.yMin,r.yMax));
=======
        RoomType[] plan;       // 이번 구역의 방 순서
        int room;              // 지금 방 번호(0부터)
        int spawned, toSpawn;  // 이 방에서 지금까지 나온 몬스터 수 / 나와야 할 전체 수
        float nextSpawn;       // 다음 몬스터가 나올 시각
        bool exitOpen;         // 출구가 열렸는지
        bool ending;
        bool bossDefeated;
        public SaveStore Saves { get; set; }
        GameplayInput controls;
        InputAction skip;
        readonly InputAction[] slotKeys = new InputAction[HeroSlots.Max];
        readonly System.Random rng = new();

        RoomType Type => plan[room]; // 지금 방의 종류

        // 위치 p를 방 영역 안으로 자른다. Unit.Move가 모든 이동에 쓴다.
        public static Vector2 ClampToRoom(Vector2 p) =>
            new(Mathf.Clamp(p.x, Room.xMin, Room.xMax), Mathf.Clamp(p.y, Room.yMin, Room.yMax));

        // 시작 준비: 인스펙터 연결을 확인하고(빠졌으면 오류 후 꺼짐), 입력을 만들어 Player에 넘기고, 사망 처리를 연결한다.
        void Awake()
        {
            if (!player || !hud || !hud.IsComplete || !forestHud || !enemyPrefab || !bossPrefab || !exit || !zoneHero || !ground || !woods || !cottage || !gate || !wolf || !hood || !sword || !clearing || !discovery || !wolfAtlas || !footShadow)
            {
                Debug.LogError("[DongHwa] ZoneRun 참조가 비어 있습니다. Run 씬의 ZoneRun 인스펙터에서 연결하세요.", this);
                enabled = false;
                return;
            }

            controls = new GameplayInput();
            skip = controls["Skip"];
            for (int i=0;i<slotKeys.Length;i++) slotKeys[i]=controls[$"Slot{i+1}"];
            player.BindInput(controls,zoneHero);
            Saves = SaveSystem.Default;
            player.Died += OnPlayerDied;
<<<<<<< Updated upstream
=======
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
>>>>>>> Stashed changes
        }

        void Awake()
        {
<<<<<<< Updated upstream
=======
<<<<<<< HEAD
            if (!player || !hud || !hud.IsComplete || !enemyPrefab || !bossPrefab || !exit || !zoneHero ||
                !ground || !cottage || !gate || !rooms || !homes || !wolfAtlas || !footShadow || !normalMaterial)
            {
                Debug.LogError("[DongHwa] Run 씬의 동화·방·HUD 참조를 확인하세요.",this);
                enabled=false;
                return;
            }
            if (huntingCamp)
            {
                controls=new GameplayInput(false,true);
                form=zoneHero;
                return;
            }
            journey=TrialJourney.ForRun();
            rng=new System.Random(unchecked(journey.Seed+journey.Chapter*7919));
            title=TrialDeck.Title(journey.Story);
            form=zoneHero;
            // Only the original Red Hood asset unlocks swords and parries.
            if(journey.Story!=StoryId.RedHood)
            {
                form=Instantiate(zoneHero);
                form.displayName=title;
            }
            controls=new GameplayInput(journey.Gamepad,!journey.Final && journey.Story==StoryId.RedHood);
=======
>>>>>>> Stashed changes
            if (player) player.Died -= OnPlayerDied;
            sequence?.Dispose();
            pack?.Dispose();
            hunt?.Dispose();
            ambience?.Dispose();
            if (forestMaterial) Destroy(forestMaterial);
            foreach (var frame in wolfFrames) if (frame) Destroy(frame);
            controls?.Dispose();
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
        }

        void Start()
        {
            follow=Camera.main;
            player.BindInput(controls,zoneHero);
            player.UsingGamepad = !huntingCamp && journey.Gamepad;
            if(!huntingCamp) player.Died+=Lost;
            player.SetShadow(footShadow,.8f);
            player.ResetRun();
            if(form!=zoneHero)
            {
                form.skill1=player.Skill(1); // Shared shockwave for the other prototype stories.
                form.skill2=null;
            }
<<<<<<< Updated upstream
=======
<<<<<<< HEAD
            player.InForest=false;
            player.InStory=false;
            player.HoodDown=!huntingCamp && !journey.Final;
            player.Slots.Join(form);
            if(!huntingCamp) player.SelectSlot(0,true);
            player.StoryPose(Vector2.down,false);
            for(int i=0;i<wolfFrames.Length;i++)
            {
                var rect=new Rect(i%4*80,(3-i/4)*64,80,64);
                var f=Sprite.Create(wolfAtlas,rect,new Vector2(.5f,3f/64),32,0,SpriteMeshType.FullRect);
                f.name=$"Wolf_{i:00}";
                owned.Add(f);
                wolfFrames[i]=f;
            }
            if(huntingCamp) { StartCamp(); return; }
            for(int i=0;i<4;i++)
            {
                var d=doors[i]=i==0?exit:Instantiate(exit,transform);
                d.name="Passage "+i;
                d.sprite=gate;
                d.enabled=false;
                d.sortingOrder=-7400;
            }
            passages=new PassageView(doors);
            var canvas=hud.GetComponentInParent<Canvas>();
            viewport=new StoryViewport(canvas);
            minimap=new TrialMinimap(canvas.transform);
            curtain=new StoryCurtain(canvas,player.transform);
            ground.sharedMaterial=normalMaterial;
            ground.transform.position=Vector3.zero;
            ground.color=Color.white;
            if(journey.Final)
            {
                EnterRoom(0,-1);
                return;
            }
            InCottage=true;
            bool red=journey.Story==StoryId.RedHood;
            if(red)
            {
                BeginWoods(canvas);
                atmosphere=new RoomAtmosphere();
                atmosphere.Set(-1);
            }
            SetGround(red?cottage:Tile(homes,2,3,(int)journey.Story-1),!red);
            player.WalkBounds=red ? new Rect(-4.45f,-4.9f,10.45f,6.45f) : new Rect(-3.05f,-4.9f,6.1f,6.45f);
            player.transform.position=new Vector2(0,-1.15f);
            exit.transform.position=CottageExit;
            exit.transform.localScale=Vector3.one*.94f;
            exit.color=Color.white;
            exit.enabled=true;
            passages.Set(0,PassageView.Mark.Home);
            hud.SetRoom("");
            bookUntil=Time.time+1.10f;
            curtain.OpenBook($"제{journey.Chapter+1}장    {title}");
            hud.ShowMessage("",0);
            UpdateStatus();
        }

        Sprite Tile(Sprite sheet,int columns,int rows,int index)
        {
            var tex=sheet.texture;
            int w=tex.width/columns,h=tex.height/rows;
            var rect=new Rect((index%columns)*w+2,tex.height-(index/columns+1)*h+2,w-4,h-4);
            var tile=Sprite.Create(tex,rect,Vector2.one*.5f,32,0,SpriteMeshType.FullRect);
            tile.name=sheet.name+"_"+index;
            owned.Add(tile);
            return tile;
        }
=======
>>>>>>> Stashed changes
            pack = new PackArt(wolfFrames);
            player.SetShadow(footShadow, .8f);
            ambience = new ForestAmbience(transform);
            // Keep sight cones and alert state local to this run.
            if (ground.sharedMaterial && ground.sharedMaterial.shader.isSupported)
                forestMaterial = new Material(ground.sharedMaterial);
            forestStart = player.transform.position;
            if (!ForestMap.CanStand(forestStart)) forestStart = ForestMap.Start;
            forestZoom = Camera.main ? Camera.main.orthographicSize : 5.625f;
            NewRun();
        }

        [SerializeField] SpriteRenderer ground;
        [SerializeField] Material normalMaterial;
        Material forestMaterial;
        Vector2 forestStart;
        float forestZoom;
        ForestHunt hunt;
        public bool Detected => hunt!=null && hunt.Alert;
        public int Reinforcements => hunt?.Deployed ?? 0;
        public float Suspicion => hunt?.Suspicion ?? 0;
        [SerializeField] Sprite woods, cottage, sword, gate, wolf, hood, clearing;
        [SerializeField] Texture2D wolfAtlas;
        [SerializeField] Sprite footShadow;
        PackArt pack;
        readonly Sprite[] wolfFrames = new Sprite[16];
        ForestAmbience ambience;
        Camera follow;
        UnityEngine.UI.Image veil;
        Coroutine openingFade;
        CottageCutscene sequence;
        bool skipStory;
        public bool InCottage { get; private set; }
        public bool WalkingToGate => CottagePhase == CottageBeat.Walk;
        public CottageBeat CottagePhase => sequence?.Beat ?? (InCottage ? CottageBeat.Transition : CottageBeat.None);
<<<<<<< Updated upstream

        void SetGround(Sprite art)
        {
            ground.sharedMaterial = art == woods && forestMaterial ? forestMaterial : normalMaterial;
            ground.sprite = art;
            ground.transform.position = Vector3.zero;
            ground.transform.localScale = Vector3.one;
            ground.color = Color.white;
            Follow();
=======
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36

        void SetGround(Sprite sprite,bool square=false)
        {
            ground.sprite=sprite;
            ground.transform.localScale=new Vector3((square?11.25f:20f)/sprite.bounds.size.x,11.25f/sprite.bounds.size.y,1);
            if(!follow)return;
            follow.orthographicSize=5.625f;
            follow.clearFlags=CameraClearFlags.SolidColor;
            follow.backgroundColor=new Color32(14,11,20,255);
>>>>>>> Stashed changes
        }

        void LateUpdate()
        {
<<<<<<< Updated upstream
=======
<<<<<<< HEAD
            if(huntingCamp) { DrawCamp(); return; }
            if(Camp!=null) { DrawWoods(); return; }
            if(cottageUI)
            {
                var area=((RectTransform)cottageUI.parent).rect;
                cottageUI.localScale=Vector3.one*Mathf.Min(area.width/1280,area.height/720);
            }
            atmosphere?.Draw();
            DrawFang();
            merchant?.Draw(NearTrader,Rewards.TonicSold,Rewards.RelicSold);
            passages?.Draw();
            curtain?.Draw();
            if(!follow)return;
            viewport.Apply(follow);
            follow.transform.position=new Vector3(0,0,-10)+player.CameraOffset;
            if(bossDown&&!ending)StartCoroutine(End(!player.Dead));
=======
>>>>>>> Stashed changes
            // 모든 Update의 피격·투사체 처리가 끝난 뒤 승리를 확정한다. 동시 사망은 패배다.
            if (bossDefeated && !ending) FinishRun(!player.Dead);
            Follow();
            if (hunt != null && !ending && !player.Dead && player.InForest && !InCottage)
                forestHud.Draw(follow,player.transform.position,Suspicion,Detected);
            if (follow && ambience != null) ambience.Draw(follow.transform.position, !InCottage, player.InForest);
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
        }

        void EnterRoom(int index,int fromDoor)
        {
<<<<<<< HEAD
            if(armory) armory.parent.gameObject.SetActive(false);
            player.ArmoryPointer=null;
            InCottage=false;
            player.HoodDown=false;
            RoomIndex=index;
            SetEncounter();
            atCrown=false;
            slotHintUntil=remedyUntil=0;
            nextStatus=0;
            guardHintUntil=Time.time+(InBossRoom ? 5f : 8.5f);
            hud.SetStatus("");
            curtain.Cross(fromDoor,InBossRoom);
            hud.ShowMessage("",0);
=======
            if (!follow) return;
            const float aspect = 16f / 9f;
            float window = (float)Screen.width / Mathf.Max(1, Screen.height);
            float w = Mathf.Min(1, aspect / window), h = Mathf.Min(1, window / aspect);
            follow.rect = new Rect((1 - w) / 2, (1 - h) / 2, w, h);
            if (sequence != null)
            {
                sequence.FrameCamera(follow);
                return;
            }
            follow.orthographicSize = player.InForest ? Mathf.Clamp(forestZoom, .1f, 22.5f) : 5.625f;
            var p = player.transform.position;
            if (!player.InForest) p += player.CameraOffset;
            follow.transform.position = CameraPosition(p, ground.sprite.pixelsPerUnit,
                player.InForest ? follow.orthographicSize : 22.5f);
        }

        public static Vector3 CameraPosition(Vector2 p, float pixels, float zoom)
        {
            Vector2 limit = new Vector2(16f/9, 1) * (22.5f - Mathf.Clamp(zoom, .1f, 22.5f));
            return new Vector3(
                Mathf.Clamp(Mathf.Round(p.x * pixels) / pixels, -limit.x, limit.x),
                Mathf.Clamp(Mathf.Round(p.y * pixels) / pixels, -limit.y, limit.y), -10);
        }

        void NewRun()
        {
            ending = bossDefeated = false;
            hunt?.Dispose();
            ClearEnemies();
            if (forestMaterial) forestMaterial.SetFloat("_Hunt", 0);
            follow = Camera.main;
            player.ResetRun();
            player.HoodSprite = hood;
            player.InForest = true;
            player.transform.position = forestStart;
            player.StoryPose(Vector2.up);
            SetGround(woods);
            exit.enabled = false;
            hud.SetRoom("");
            forestHud.Begin();

            Enemy CreateWolf(PackRank rank)
            {
                var wolf=Instantiate(enemyPrefab,transform);
                wolf.InForest=true;
                wolf.SetPack(pack,rank,player,footShadow);
                return wolf;
            }
            hunt=new ForestHunt(player,follow,forestMaterial,CreateWolf);
            if (!veil)
            {
                var obj = new GameObject("Transition", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                veil = obj.GetComponent<UnityEngine.UI.Image>();
                veil.rectTransform.SetParent(hud.GetComponentInParent<Canvas>().transform, false);
                veil.rectTransform.anchorMin = Vector2.zero;
                veil.rectTransform.anchorMax = Vector2.one;
                veil.rectTransform.offsetMin = veil.rectTransform.offsetMax = Vector2.zero;
                veil.raycastTarget = false;
                veil.color = Color.clear;
            }
            veil.color = Color.black;
            openingFade = StartCoroutine(Fade(0,.55f));
        }

        IEnumerator Fade(float to, float duration)
        {
            float from = veil.color.a;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                veil.color = new Color(0,0,0,Mathf.Lerp(from,to,t/duration));
                yield return null;
            }
            veil.color = new Color(0,0,0,to);
        }

        void ClearEnemies()
        {
            foreach (var e in Enemy.Alive.ToArray())
            {
                e.gameObject.SetActive(false);
                Destroy(e.gameObject);
            }
            Enemy.Alive.Clear();
        }

        IEnumerator CottageSequence()
        {
            InCottage = player.InStory = true;
            skipStory = skip.WasPressedThisFrame();
            if (openingFade != null) StopCoroutine(openingFade);
            forestHud.gameObject.SetActive(false);
            hunt?.Dispose();
            hunt = null;
            player.CancelActions();
            player.ClearRoomEffects();
            player.StopKnockback();
            ClearEnemies();
            hud.SetRoom("");
            hud.ShowMessage("", 0);
            hud.Cinematic(true);
            yield return Fade(1, .25f);

            player.InForest = false;
            SetGround(cottage);
            sequence = new CottageCutscene(transform, player, hud, ground, sword, gate,
                discovery, pack, footShadow);
            yield return Fade(0, .35f);
            while (!sequence.Tick(Time.deltaTime, skipStory)) yield return null;

            yield return Fade(1, .35f);
            sequence.Dispose();
            sequence = null;
            SetGround(clearing);
            ground.color = new Color(.65f,.61f,.79f);
            plan = ZoneRules.Plan(rng);
            exit.enabled = true;
            exit.sprite = gate;
            exit.transform.position = new Vector2(0,3.4f);
            exit.transform.localScale = Vector3.one * .6f;
            EnterRoom(0);
            yield return Fade(0,.35f);
            InCottage = player.InStory = false;
            hud.Cinematic(false);
            nextStatus = 0;
            UpdateStatus();
            hud.ShowMessage("늑대 왕을 찾아라",1.4f);
        }

        // index번 방에 들어간다: 남은 몬스터를 지우고, 플레이어를 입구에 세우고, 출구를 닫은 뒤 방 종류별로 준비한다.
        // 2페이즈는 전투방과 마지막 보스방만 사용한다.
        void EnterRoom(int index)
        {
            room = index;
            spawned = toSpawn = 0;
            nextSpawn = Time.time + 0.8f;
            ClearEnemies();
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
            player.CancelActions();
            player.StopKnockback();
            player.ClearRoomEffects();
            foreach(var corpse in fallen)if(corpse)Destroy(corpse.gameObject);
            fallen.Clear();
            player.WalkBounds=null;
            player.transform.position=InBossRoom || fromDoor<0 ? new Vector2(0,-3.36f) :
                Gates[fromDoor]-(Vector2)TrialMap.Axis[fromDoor]*1.62f;
            wolfArrival=null;
            spawned=0;
            nextSpawn=Time.time+.6f;
            travelAfter=Time.time+.26f;
            for(int i=0;i<doors.Length;i++)
            {
                doors[i].enabled=false;
                // Disabling the gate's SpriteRenderer does not hide its children.
                passages.Set(i,PassageView.Mark.Shut);
            }
<<<<<<< HEAD
            if(journey.Final)
            {
                SetGround(Tile(homes,2,3,5),true);
                player.WalkBounds=new Rect(-4.7f,-4.9f,9.4f,6.65f);
                toSpawn=1;
                hud.BeginBoss("시련의 주인");
                return;
            }
            var node=Map.Rooms[index];
            node.Seen=true;
            if (Rewards!=null) EnterWoods(node,fromDoor);
            else
            {
                int art=InBossRoom?3:node.Landscape;
                if(!landscapes[art])landscapes[art]=Tile(rooms,2,2,art);
                SetGround(landscapes[art]);
                minimap.Draw(Map,index);
            }
            toSpawn=InBossRoom ? 1 : node.Cleared ? 0 : encounter?.Count ?? (index==0 ? 1 : ZoneRules.MonsterCount(node.Depth));

            ShowDoors();
            // The throne is occupied when the door opens. The king takes the old
            // spawn delay to raise the spear, without taking control from the player.
            if (RedKing) Spawn();
            else StationResidents();
        }

        readonly Sprite[] woodsGates=new Sprite[6];
        Sprite WoodGate(TrialMap.Node next,bool royal,int edge)
        {
            bool stone=next.Kind is RoomKind.Armor or RoomKind.Elite or RoomKind.Vanguard or RoomKind.Rally;
            bool water=CampField.CrossesStream(next);
            int id=royal?4:next.Kind==RoomKind.Shop?5:next.FinalApproach?(edge%2==1?3:0):
                stone ? 1 : edge%2==1 ? (water || Camp.Terrain==Reach.Ford?2:3) : 0;
            if(woodsGates[id])return woodsGates[id];
            var atlas=Resources.Load<Texture2D>(id<4?"GloamWays":"WildGates");
            int w=atlas.width/2,h=atlas.height/2;
            var rect=id<4 ? new Rect(id%2*w,id<2?atlas.height-680:0,w,id<2?680:495) :
                new Rect(id%2*w,0,w,h);
            float pivot=id>=4?.12f:id<2?.21f:.55f;
            var art=Sprite.Create(atlas,rect,new Vector2(.5f,pivot),w/(id<4?7.2f:5.55f),0,SpriteMeshType.FullRect);
            owned.Add(art);
            return woodsGates[id]=art;
        }

        const float ForestGateRadius=1.24f;
        int occupiedGate=-1;
        void ShowDoors()
        {
            occupiedGate=-1;
            Camp?.SetSafe(Open);
            var node=Map.Rooms[RoomIndex];
            if(InBossRoom)
            {
                hud.BeginBoss(RedKing?"늑대인간 왕":"이야기의 주인");
                return;
            }
            for(int i=0;i<doors.Length;i++)
            {
                var d=doors[i];
                int neighbor=node.Doors[i];
                d.enabled=neighbor>=0;
                if(!d.enabled) continue;
                bool royal=neighbor==Map.Boss;
                // Knockback can leave the player inside a closed exit. Opening
                // it must not carry a stationary player away from their loot.
                if(!royal && Camp!=null && Open &&
                    Vector2.Distance(player.transform.position,Gates[i])<=ForestGateRadius)
                    occupiedGate=i;
                if(Camp!=null)d.sprite=WoodGate(Map.Rooms[neighbor],royal,i);
                // Keep the whole arched doorway in frame even at the north edge.
                d.transform.position=Gates[i]-Vector2.up*(i==0 ? (royal?.58f:.22f) : 0);
                d.transform.localScale=Vector3.one*(royal?.65f:.56f);
                d.color=!Open?new Color(.43f,.4f,.47f,.82f):royal?Color.white:
                    Map.Rooms[neighbor].Cleared?new Color(.72f,.83f,.93f):Color.white;
                passages.Set(i,!Open ? PassageView.Mark.Shut : royal ? PassageView.Mark.Crown :
                    PassageView.Symbol(Map.Rooms[neighbor]));
            }
            if(!Open)
            {
                hud.BeginEncounter(encounter!=null ? node.RegionName+"  ·  "+encounter.Title : title,RoomIndex==0,RemainingHostiles);
                return;
            }
            ShowGoal();
=======
        }

        // 출구를 열거나 닫는다. 열리면 노란색, 닫히면 어두운 갈색.
        void SetExit(bool open)
        {
            exitOpen = open;
            exit.color = open ? Color.white : new Color(.36f, .32f, .42f);
        }

        void OnKilled(Enemy _)
        {
            if (ending || player.Dead || spawned < toSpawn || Enemy.Alive.Count > 0) return;
            if (Type == RoomType.Boss) bossDefeated = true;
            else SetExit(true);
        }

        void OnPlayerDied() => FinishRun(false);

        void FinishRun(bool victory)
        {
            if (ending) return;
            ending = true;
            player.FinishRun();
            forestHud.gameObject.SetActive(false);
            string message = "RUN OVER";
            if (victory)
                message = Saves.RecordClear() ? "ZONE CLEAR!" : "클리어 성공 · 기록 저장 실패";
            float delay = victory ? 3f : 2f;
            hud.ShowMessage(message, delay);
            StartCoroutine(ReturnToHub(delay));
        }

        IEnumerator ReturnToHub(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (Application.CanStreamedLevelBeLoaded(hubScene))
                UnityEngine.SceneManagement.SceneManager.LoadScene(hubScene);
            else NewRun();
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
        }

        void Update()
        {
<<<<<<< HEAD
            if(huntingCamp || WoodsModal) return;
            hud.SetHp(player.Hp/player.MaxHp);
            if(ending || player.Dead || bossDown)return;
            if(InCottage && Rewards!=null) TickArmory();
            if (Rewards!=null && HandleRewards()) return;
            var slot=controls["Slot1"];
            if(Camp==null && slot.WasPressedThisFrame())
            {
                player.UsingGamepad=slot.activeControl?.device is UnityEngine.InputSystem.Gamepad;
                bool changed=player.SelectSlot(0);
                slotHintUntil=!changed && !player.Transformed && player.Slots.Remaining(form,Time.time)>0 ?
                    Time.time+1.25f : 0;
                nextStatus=0;
            }
=======
            hud.SetHp(player.Hp / player.MaxHp);
            if (ending || bossDefeated || player.Dead) return;
            if (InCottage)
            {
                if (!WalkingToGate && skip.WasPressedThisFrame()) skipStory = true; // 문까지 걷기 시작한 뒤에는 무시한다.
                return;
            }
            if (player.InForest)
            {
                float distance=Vector2.Distance(player.transform.position,ForestMap.Door);
                if(distance<.78f) { StartCoroutine(CottageSequence()); return; }
                hunt.Tick();
                UpdateStatus();
                return;
            }
            for (int i = 0; i < slotKeys.Length; i++)
                if (slotKeys[i].WasPressedThisFrame()) player.SelectSlot(i);

            if (spawned < toSpawn && Enemy.Alive.Count < ZoneRules.MaxAlive && Time.time >= nextSpawn)
            {
                Spawn();
                nextSpawn = Time.time + spawnInterval;
            }

            if (exitOpen && Vector2.Distance(player.transform.position, ExitPos) < ExitReach && room + 1 < plan.Length)
                EnterRoom(room + 1);

            hud.SetRoom($"늑대의 숲    {room + 1} / {plan.Length}    {(exitOpen ? "북쪽 문으로" : Type == RoomType.Boss ? "늑대 왕" : "늑대 처치")}");
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
            UpdateStatus();
            Vector2 feet=player.transform.position;
            if(InCottage)
            {
                if(bookUntil>0&&Time.time>=bookUntil)
                {
                    bookUntil=0;
                    hud.SetRoom("북쪽 가시 문으로 나가기");
                }
                if(Vector2.Distance(feet,CottageExit)<.78f)
                {
                    Map=new TrialMap(rng.Next(),Rewards!=null);
                    EnterRoom(0,-1);
                }
                return;
            }
            if(encounter!=null)
            {
                TickHunt();
                TickPack();
                TickPursuit();
            }
            else if(spawned<toSpawn && Enemy.Alive.Count<4 && !WaitingForWave)
            {
                if(!InBossRoom && !wolfArrival.HasValue && Time.time>=nextSpawn-ArrivalLead)
                {
                    wolfArrival=ApproachPoint();
                    // If the pack was full, still give the next arrival a readable lead-in.
                    nextSpawn=Mathf.Max(nextSpawn,Time.time+.28f);
                    player.Fx.Rustle(wolfArrival.Value,nextSpawn-Time.time);
                }
                if(Time.time>=nextSpawn)
                {
                    Spawn();
                    nextSpawn=Time.time+spawnInterval;
                }
            }
            if(!InBossRoom&&!Open)hud.SetRemaining(RemainingHostiles);
            if(remedyUntil>0 && Time.time>=remedyUntil)
            {
                remedyUntil=0;
                ShowGoal();
            }
            if(occupiedGate>=0 && Vector2.Distance(feet,Gates[occupiedGate])>ForestGateRadius)
                occupiedGate=-1;
            if(!Open||Time.time<travelAfter)return;
            var node=Map.Rooms[RoomIndex];
            for(int i=0;i<4;i++)
            {
                if(node.Doors[i]<0)continue;
                float range=Vector2.Distance(feet,Gates[i]);
                if(node.Doors[i]==Map.Boss)
                {
                    if(range>1.36f)continue;
                    if(!atCrown)
                    {
                        atCrown=true;
                        nextStatus=0;
                        hud.SetRoom($"왕의 문    ·    [{VisitKey(player.UsingGamepad)}] 입장하면 돌아올 수 없습니다");
                    }
                    if(!controls[Camp!=null?"Visit":"Interact"].WasPressedThisFrame())return;
                }
                else if(range>(Camp!=null ? ForestGateRadius : .84f))continue;
                else if(i==occupiedGate && Vector2.Dot(controls.Movement,TrialMap.Axis[i])<.25f)continue;
                Map.Cross(RoomIndex,i);
                EnterRoom(node.Doors[i],(i+2)%4);
                return;
            }
            if(atCrown){atCrown=false;nextStatus=0;hud.SetRoom($"{title}    ·    왕의 문을 발견했다");}
        }

        string VisitKey(bool pad) => pad ? (Camp!=null ? "RB" : "A") : "F";

        void UpdateStatus()
        {
            var skill=player.Skill(0);
            string label=skill?skill.displayName:"";
            hud.SetSkill(skill,label,skill?player.SkillCooldown01(0):0,player);
            if(Time.time<nextStatus)return;
            nextStatus=Time.time+.1f;
            bool pad=player.UsingGamepad;
            journey.Gamepad=pad;
            if(atCrown)
            {
                hud.SetStatus($"[{VisitKey(pad)}]   왕의 방에 들어가기     ·     체력 {Mathf.CeilToInt(player.Hp)}");
                return;
            }
            if (encounter!=null && RoomHint(pad)) return;
            if(Camp!=null){hud.SetStatus("");return;}
            if(Time.time<slotHintUntil && !player.Transformed && !player.CanLinkReap)
            {
                float delay=player.Slots.Remaining(form,Time.time);
                string action=delay>0 ? $"다시 동화하기까지 {Mathf.CeilToInt(delay)}초" : "다시 동화할 수 있다";
                hud.SetStatus($"[{(pad?"십자키 ←":"1")}]  {title}    ·    {action}");
                return;
            }
            if((RoomIndex==0 && !InBossRoom && !Open || RedKing) && !player.CounterReady &&
                !player.CanLinkReap && Time.time<guardHintUntil)
            {
                string guard = pad ? "B" : "우클릭";
                string cue = RedKing ? "창끝" : "늑대의 눈";
                string response = !player.Transformed ? "후방 회피" : form==zoneHero ? "정면 패링" : "회피";
                hud.SetStatus($"{cue}이 빛날 때   [{guard}]  {response}");
                return;
            }
            if(player.Transformed && form!=zoneHero)
            {
                hud.SetStatus(pad ? "[X] 파동    [B] 회피    [Y] 충격파    [십자키 ←] 동화 해제" :
                    "[좌클릭] 파동    [우클릭] 회피    [R] 충격파    [1] 동화 해제");
                return;
            }
            if(InCottage)
            {
                if(!player.CounterReady)
                {
                    string attack=pad?"X":"좌클릭", guard=pad?"B":"우클릭";
                    hud.SetStatus($"[{attack}] 공격    [{guard}] {(player.Transformed?"정면 패링":"후방 회피")}    [{(pad?"Y":"R")}] {(player.Transformed?"모아 베기":"회수 베기")}");
                    return;
                }
            }
            string key=pad?"십자키 ←":"1";
            if(player.Transformed)
            {
                if(player.CounterReady) hud.SetStatus($"{(player.UsingGamepad?"X":"좌클릭")}   반격");
                else hud.SetStatus($"[{key}] 동화 해제     ·     {(player.UsingGamepad?"Y":"R")}  누르고 떼기  ·  3단 강격");
            }
            else
            {
                float wait=player.Slots.Remaining(form,Time.time);
                string cooldown=wait>0?$"  {Mathf.CeilToInt(wait)}초":"";
                if(player.CanLinkReap) hud.SetStatus($"[{(player.UsingGamepad?"Y":"R")}]   강화 회수 베기");
                else hud.SetStatus($"[{key}] {title}{cooldown}     ·     {(player.UsingGamepad?"B":"우클릭")}  후방 회피   ·   3타 후 {(player.UsingGamepad?"Y":"R")}");
            }
        }

        Vector2 ApproachPoint()
        {
            Vector2 feet=player.transform.position;
            Vector2 fallback=new(feet.x>0 ? -6 : 6,feet.y>0 ? -2 : 2);
            for(int n=0;n<12;n++)
            {
                var pos=new Vector2((float)rng.NextDouble()*13-6.5f,(float)rng.NextDouble()*5.5f-2.5f);
                if(Vector2.Distance(feet,pos)<=4)continue;
                bool clear=true;
                foreach(var wolf in Enemy.Alive)
                    if(wolf && Vector2.Distance(wolf.transform.position,pos)<1.6f){clear=false;break;}
                if(clear)return pos;
            }
            return fallback;
        }

        void Spawn()
        {
<<<<<<< HEAD
            bool boss=InBossRoom;
            int depth=journey.Final?6:Map.Rooms[RoomIndex].Depth;
            var pos=wolfArrival ?? new Vector2(0,RedKing?2.25f:journey.Final?.7f:1.05f);
            wolfArrival=null;
            if (encounter!=null)
            {
                SpawnPack(pos,encounter.Pack[spawned],depth);
                spawned++;
                return;
            }
            var enemy=Instantiate(boss?bossPrefab:enemyPrefab,pos,Quaternion.identity);
            if(boss)enemy.Init(player,RedKing?KingBattle.Health:ZoneRules.BossHp(depth),ZoneRules.BossDamage(depth));
            else enemy.Init(player,ZoneRules.MonsterHp(depth),ZoneRules.MonsterDamage(depth));
            enemy.WalkBounds=player.WalkBounds;
            if(RedKing)
            {
                enemy.Field=Camp;
                wildKing=enemy;
                enemy.SetKing(Summon, true);
            }
            else enemy.SetWolf(wolfFrames,boss);
            if(boss)hud.TrackBoss(enemy);
            enemy.SetShadow(footShadow,RedKing?1.85f:boss?3.2f:1.35f);
            enemy.Killed+=OnKilled;
=======
            bool boss = Type == RoomType.Boss;
            // 보스는 위쪽 가운데, 일반 몬스터는 위쪽 절반의 임의 지점
            var pos = boss ? new Vector2(0, Room.yMax - 2f)
                : new Vector2(Random.Range(Room.xMin + 1, Room.xMax - 1), Random.Range(Room.center.y, Room.yMax - 0.5f));
            var enemy = Instantiate(boss ? bossPrefab : enemyPrefab, pos, Quaternion.identity);
            if (boss) enemy.Init(player, ZoneRules.BossHp(room), ZoneRules.BossDamage(room));
            else enemy.Init(player, ZoneRules.MonsterHp(room), ZoneRules.MonsterDamage(room));
            var rank = boss ? PackRank.King : spawned == 0 ? PackRank.Commander : PackRank.Wolf;
            enemy.SetPack(pack,rank,player,footShadow);
            enemy.Killed += OnKilled;
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
            spawned++;
        }

        Enemy Summon(Vector2 pos)
        {
            var wolf=Instantiate(enemyPrefab,pos,Quaternion.identity);
            wolf.Init(player,Camp!=null?44:ZoneRules.MonsterHp(2),Camp!=null?5:8);
            wolf.Field=Camp;
            wolf.WalkBounds=player.WalkBounds;
            wolf.SetWolf(BeastFrames(PackRole.Hunter),false);
            wolf.SetShadow(footShadow,1.35f);
            if(Camp!=null) wolf.SetPackRole(PackRole.Hunter);
            wolf.JoinPack();
            return wolf;
        }

        void OnKilled(Enemy enemy)
        {
            if(Rewards!=null) player.OnWolfSlain(enemy);
            fallenAt=enemy.transform.position;
            fallen.Add(enemy);
            if(ending)return;
            if(enemy.King)
            {
                bossDown=true;
                foreach(var wolf in Enemy.Alive) if(wolf)wolf.EndEncounter();
                return;
            }
            if (encounter!=null) TrackPackLoss(enemy);
            if(PursuitActive || spawned<toSpawn || Enemy.Alive.Count>0)return;
            if(InBossRoom){bossDown=true;return;}
            var node=Map.Rooms[RoomIndex];
            // A broken chest can seal a cleared route on a later visit. Keep
            // the original clear flag and all of its rewards authoritative.
            bool firstClear=!node.Cleared;
            node.Cleared=true;
            Camp?.FinishHunt();
            player.RoomCleared();
            ShowDoors();
            if (encounter!=null)
            {
                if(firstClear) PayRoom();
            }
            else if(node.DeadEnd)
            {
                float before=player.Hp;
                player.Heal(player.MaxHp*.18f);
                float gain=player.Hp-before;
                if(gain>0) player.Fx.Mend(player.transform.position);
                string reward=gain>0 ? $"체력 +{gain:0.#}" : "체력이 가득 찼다";
                hud.SetRoom($"버려진 약병    ·    {reward}");
                remedyUntil=Time.time+2.1f;
            }
            if(Camp==null) minimap.Draw(Map,RoomIndex);
            travelAfter=Time.time+.30f;
        }

        void Lost()
        {
            if(!ending)StartCoroutine(End(false));
        }
        IEnumerator End(bool won)
        {
            ending=true;
            rewardsUI?.Hide();
            rewardsUI?.SetWallet(0,false);
            player.StopKnockback();
            if(won)player.FinishStrike(fallenAt);
            else
            {
                player.CancelActions();
                player.InStory=true;
                player.StoryPose(Vector2.down,false);
            }
            foreach(var enemy in Enemy.Alive) if(enemy)enemy.EndEncounter();
            var result=journey.Finish(won);
            if(won)
            {
                var save=SaveSystem.Load()??new SaveData();
                save.zoneClears++;
                SaveSystem.Save(save);
            }
            hud.SetStatus("");
            hud.SetRoom("");
            hud.Cinematic(true);
            if(!won) GameSound.Play("Fall", .58f, .82f);
            string message=result switch {
                TrialResult.DemoClear=>title+"   ·   시련 완료\n데모를 플레이해 주셔서 감사합니다.",
                TrialResult.DungeonClear=>"마지막 시련 완료\n시련의 던전을 벗어났다.",
                TrialResult.NextStory=>"다음 이야기   ·   "+TrialDeck.Title(journey.Story),
                TrialResult.FinalTrial=>"세 이야기가 끝났다.\n마지막 시련이 시작된다.",
                _=>"시련 실패   ·   카드 테이블로 돌아갑니다."
            };
            hud.ShowMessage("",0);
            curtain.ShowEnd(won,message);
            yield return new WaitForSeconds(won?4.5f:2.7f);
            bool onward=result==TrialResult.NextStory || result==TrialResult.FinalTrial;
            SceneManager.LoadScene(onward?SceneManager.GetActiveScene().name:hubScene);
        }
        void OnDestroy()
        {
            // The canvas can already be gone during a scene unload.
            if(InCottage && Rewards!=null)Time.timeScale=oldScale;
            if(Camp!=null)
            {
                Camp.WoodHit-=BreakGrowthBox;
                DisposeCamp();
            }
            if(player)player.Died-=Lost;
            trailChart?.Dispose();
            rewardsUI?.Dispose();
            merchant?.Dispose();
            tracks?.Dispose();
            DisposeFang();
            controls?.Dispose();
            passages?.Dispose();
            atmosphere?.Dispose();
            curtain?.Dispose();
            foreach(var sprite in owned)if(sprite)Destroy(sprite);
            if(form && form!=zoneHero)Destroy(form);
        }
    }
}
