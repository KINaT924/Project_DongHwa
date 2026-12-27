using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DongHwa.Zone
{
    public partial class ZoneRun
    {
        readonly Dictionary<int,CampField> woodFields=new();
        Enemy wildKing;
        public bool MapOpen { get; private set; }
        public bool RoyalScene => wildKing && wildKing.RoyalScenePlaying;
        bool WoodsModal => !huntingCamp && (ReadingSite || RoyalScene || CampMenuOpen || MapOpen || resuming);
        internal string Caption => hud.RoomCaption;
        internal Enemy Throne => wildKing;
        internal string Prompt => hud.CombatTip;
        RectTransform atlas;
        TrailChart trailChart;
        UnityEngine.UI.Text atlasRegion,atlasRoom,atlasCount,atlasLoose,atlasIron,atlasSteel,atlasSecond,atlasHarmony;
        internal int Unclaimed(int id) => DropsIn(id).Count+(Map.Rooms[id].Drop.HasValue?1:0);

        void DescribeAtlas()
        {
            int paths=0,items=0;
            for(int i=0;i<Map.Rooms.Count;i++)
            {
                if(!Map.Rooms[i].Seen)continue;
                paths++;
                items+=Unclaimed(i);
            }
            string smiths="";
            foreach(var room in Map.Rooms)
            {
                if(!room.Seen || !room.SiteFound || room.Site!=ForestSite.Forge)continue;
                int tier=room.Region==Woodland.Heart ? 1 : 0;
                smiths+=room.RegionName+"    ·    "+(room.SiteUsed?"각성 완료":ForgeArts.Price(tier)+" 골드")+"\n";
            }
            atlasIron.text=smiths.Length>0 ? "모루    /    발견한 대장간\n"+smiths.TrimEnd() : "";
            atlasSteel.text=atlasSecond.text="";
            for(int i=player.BladeStyle*4;i<player.BladeStyle*4+4;i++)
            {
                var seal=(Temper)i;
                if(!player.Forged(seal))continue;
                var label=atlasSteel.text.Length==0?atlasSteel:atlasSecond;
                label.text=ForgeArts.Name(seal)+"     /     "+ForgeArts.Effect(seal).Replace("\n"," ");
            }
            atlasHarmony.text=player.Harmony<0?"":"공명   /   "+Resonance.Name(player.Harmony)+"    ·    "+
                Resonance.Condition(player.BladeStyle)+"    /    6초 동안 "+Resonance.Effect(player.Harmony)+"    ·    "+Resonance.Technique(player.BladeStyle);
            atlasCount.text=$"탐험한 방    {paths}";
            atlasLoose.text=items>0?$"남은 전리품    {items}":"남은 전리품 없음";
        }

        void EnterWoods(TrialMap.Node node,int fromDoor)
        {
            if(Camp==null)
            {
                oldScale=Time.timeScale;
                wasCursorVisible=Cursor.visible;
                atmosphere?.Dispose();
                atmosphere=null;
                hud.UseWoodsHud();
            }
            else
            {
                Camp.Wounded-=OnCampHit;
                Camp.WoodHit-=BreakGrowthBox;
                scenery.Dispose();
                trails.Dispose();
            }
            // The same broken rails and barrels must be missing on a return trip.
            if(!woodFields.TryGetValue(RoomIndex,out var field))
                woodFields.Add(RoomIndex,field=new CampField(journey.Seed,node.Kind,RoomIndex));
            Camp=field;
            Camp.PrepareHunt(node,fromDoor);
            var layouts=GetComponent<ForestLayouts>();
            if(layouts && layouts.enabled) layouts.ApplyProps(Camp);
            StartSite(node);
            nextBrood=Time.time+2.55f;
            denEntry=null;
            Camp.View=follow;
            Camp.Wounded+=OnCampHit;
            Camp.WoodHit+=BreakGrowthBox;
            player.Field=Camp;
            SetOmen();
            LayTracks(node);
            player.WalkBounds=Camp.PlayArea;
            Vector2 feet=InBossRoom || fromDoor<0 ? new Vector2(0,-4.15f) :
                Openings[fromDoor]-(Vector2)TrialMap.Axis[fromDoor]*1.6f;
            if(fromDoor<0 && node.Cleared) feet=WalkableDrop(new Vector2(0,-2.5f));
            player.transform.position=feet;
            player.CampCameraKick=Vector2.zero;
            ground.sharedMaterial=normalMaterial;
            scenery=new CampScenery(transform,ground,Camp);
            if(layouts && layouts.enabled) layouts.ApplyGround(Camp,ground,scenery);
            scenery.DressExits(Map,node);
            trails=new CampTrails(player,Camp);
            follow.orthographicSize=6.75f;
            lead=cameraSpeed=Vector2.zero;
            focus=feet+Vector2.up*.82f;
            track=ClampView(focus);
            if(fromDoor>=0 && !Camp.Royal)
                track+=(Vector2)TrialMap.Axis[fromDoor]*(fromDoor==0?.61f:.94f);
            if(Camp.Royal) track=focus=Vector2.zero;
            follow.transform.position=new Vector3(track.x,track.y,-10);
            if(campHud==null)
            {
                var canvas=hud.GetComponentInParent<Canvas>();
                options.BindField(Camp);
                campHud=new CampHud(canvas,player,Camp,options);
                campMenu.EnterForest(campHud.Root);
                atlas=CampUI.Box(campHud.Root,"Woods atlas",0,0,1280,720,new Color32(9,5,16,241)).rectTransform;
                var silk=CampUI.Node(atlas,"Velvet",0,0,1280,720).gameObject.AddComponent<UnityEngine.UI.RawImage>();
                silk.texture=Resources.Load<Texture2D>("VelvetWilds");
                silk.raycastTarget=false;
                CampUI.Label(atlas,"빨간 망토의 숲",0,304,600,52,32,CampUI.Gold);
                VelvetInk.Rule(atlas,304,168,134);
                const int x=405;
                foreach(int side in new[]{-x,x})
                {
                    CampUI.Box(atlas,"Rule",side,128,154,1,CampUI.Tin);
                    CampUI.Box(atlas,"Clasp",side,128,6,6,CampUI.Gold).rectTransform.localRotation=Quaternion.Euler(0,0,45);
                }
                atlasRegion=CampUI.Label(atlas,"",-x,165,236,48,28,CampUI.Gold);
                atlasRoom=CampUI.Label(atlas,"",-x,92,262,44,21,CampUI.Paper);
                atlasCount=CampUI.Label(atlas,"",-x,-25,244,31,17,CampUI.Dull);
                atlasLoose=CampUI.Label(atlas,"",-x,-56,244,31,17,CampUI.Jade);
                var note=CampUI.Label(atlas,"",-x,39,274,59,16,CampUI.Jade);
                atlasIron=CampUI.Label(atlas,"",-x,-150,278,110,18,CampUI.Gold);
                CampUI.Box(atlas,"Legend wash",0,-264,1020,96,new Color32(5,13,17,133));
                atlasSteel=CampUI.Label(atlas,"",0,-236,988,34,17,CampUI.Gold);
                atlasSecond=CampUI.Label(atlas,"",0,-263,988,34,17,CampUI.Gold);
                atlasHarmony=CampUI.Label(atlas,"",0,-292,1120,28,17,CampUI.Jade);
                CampUI.Label(atlas,"길의 표식",x,165,236,48,28,CampUI.Gold);
                var signs=new[]{"현재 위치","남은 전리품","대장간","상점","지휘관","정예 무리","왕의 방"};
                int[] icons={-1,-1,3,4,5,7,8};
                for(int i=0;i<signs.Length;i++)
                {
                    int y=95-i*36;
                    if(i<2)
                    {
                        var mark=CampUI.Box(atlas,"Stone",x-63,y,i==0?16:9,i==0?16:9,i==0?CampUI.Blood:CampUI.Gold);
                        mark.rectTransform.localRotation=Quaternion.Euler(0,0,45);
                        CampUI.Box(mark.transform,"Glint",0,0,5,5,CampUI.Paper);
                    }
                    else VelvetInk.Print(atlas,VelvetInk.Pins,icons[i],x-63,y,33);
                    CampUI.Label(atlas,signs[i],x+44,y,150,33,17,CampUI.Paper,TextAnchor.MiddleLeft);
                }
                CampUI.Box(atlas,"Walked",x-63,-158,32,4,CampUI.Jade);
                for(int step=-1;step<=1;step++) CampUI.Box(atlas,"Unwalked",x-63+step*12,-190,7,4,CampUI.Gold);
                CampUI.Label(atlas,"지나온 길",x+44,-158,150,30,16,CampUI.Jade,TextAnchor.MiddleLeft);
                CampUI.Label(atlas,"안 가 본 길",x+44,-190,150,30,16,CampUI.Gold,TextAnchor.MiddleLeft);
                CampUI.Label(atlas,"마우스  /  방향키  /  십자키     방 살펴보기             M  /  Esc  /  RS     지도 닫기",0,-329,1040,30,16,CampUI.Paper);
                trailChart=new TrailChart(this,atlas,atlasRegion,atlasRoom,note);
                atlas.gameObject.SetActive(false);
            }
            else
            {
                options.BindField(Camp);
                campHud.ChangeField(Camp);
            }
            campStart=Time.time;
            nextSpawn=Time.time+(RoomIndex==0?.55f:.48f);
            if(node.Cleared) nextSpawn=0;
        }

        void ToggleAtlas(bool open)
        {
            if(open)
            {
                campHud.ShowField(false);
                if(Rewards!=null) rewardsUI?.SetWallet(Rewards.Gold,false);
            }
            MapOpen=open;
            atlas.gameObject.SetActive(open);
            if(open)
            {
                Camp.Paused=true;
                atlas.SetAsLastSibling();
                DescribeAtlas();
                trailChart.Open();
                Time.timeScale=0;
            }
            else
            {
                Time.timeScale=oldScale;
                player.RoomCleared();
                resuming=true;
            }
        }

        void TickWoodsInput()
        {
            if(ReadingSite){ReadSite();return;}
            if(ending || bossDown || player.Dead || ChoosingReward || (locked && Time.frameCount<=unlockFrame)) return;
            if(RoyalScene)
            {
                if(wildKing.TickRoyalScene()) { Time.timeScale=oldScale; resuming=true; }
                return;
            }
            var key=Keyboard.current;
            var pad=Gamepad.current;
            bool pause=key?.escapeKey.wasPressedThisFrame==true || pad?.startButton.wasPressedThisFrame==true;
            bool chart=key?.mKey.wasPressedThisFrame==true || pad?.rightStickButton.wasPressedThisFrame==true;
            if(MapOpen)
            {
                if(chart || pause || pad?.buttonEast.wasPressedThisFrame==true) ToggleAtlas(false);
                else trailChart.Read();
                return;
            }
            if(campMenu.Open)
            {
                var result=campMenu.Tick(pause);
                if(result==CampMenu.Decision.None) return;
                campHud.RefreshControls();
                if(result==CampMenu.Decision.Retry) { ToggleAtlas(true); return; }
                Time.timeScale=oldScale;
                if(result==CampMenu.Decision.Quit)
                {
                    UnityEngine.SceneManagement.SceneManager.LoadScene("Title");
                    return;
                }
                player.RoomCleared();
                resuming=true;
                return;
            }
            if(resuming) {resuming=false; Camp.Paused=false;}
            if(wildKing && wildKing.TryBeginRoyalScene())
            {
                Camp.Paused=true;
                Time.timeScale=0;
                return;
            }
            if(chart) { ToggleAtlas(true); return; }
            if(pause)
            {
                Camp.Paused=true;
                campMenu.Show();
                Time.timeScale=0;
                return;
            }
            if(controls["Slot1"].WasPressedThisFrame())
            {
                player.UsingGamepad=controls["Slot1"].activeControl?.device is Gamepad;
                player.SelectSlot(0);
                nextStatus=0;
            }
        }

        void DrawWoods()
        {
            viewport.Apply(follow);
            if(!Camp.Paused && !locked) TrackCamp();
            scenery.Draw(player.transform.position);
            var node=Map.Rooms[RoomIndex];
            tracks?.Draw((node.ScentDoor>=0 || BurrowSpot.HasValue) && Open && !WoodsModal && !ending,node.BurrowFound);
            DrawOmen();
            trails.Draw();
            passages.Draw(player.transform.position,Openings);
            merchant?.Draw(NearTrader,Rewards.TonicSold,Rewards.RelicSold);
            DrawFang();
            // Paused overlays skip HandleRewards. Hide its separate canvas layer too.
            if(WoodsModal && Rewards!=null) rewardsUI?.SetWallet(Rewards.Gold,false);
            bool show=!ending && !ChoosingReward && !RoyalScene && !ReadingSite;
            if(campHud.Root.gameObject.activeSelf!=show) campHud.Root.gameObject.SetActive(show);
            if(show) campHud.Draw(this,commander,WoodsModal,0,hurt,dealt);
            else if(!Application.isBatchMode) Cursor.visible=!RoyalScene;
            curtain.Draw();
            if(bossDown&&!ending)StartCoroutine(End(!player.Dead));
        }

        Vector2 LootWithinReach(Vector2 at)
        {
            var half=Camp.PlayArea.max-new Vector2(2.8f,2.65f);
            return new Vector2(Mathf.Clamp(at.x,-half.x,half.x),Mathf.Clamp(at.y,-half.y,half.y));
        }

        Vector2 WalkableDrop(Vector2 at)
        {
            for(int i=0;i<80;i++)
            {
                float a=i*2.39996f;
                var p=at+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(.42f*Mathf.Sqrt(i));
                if(Mathf.Abs(p.x)<=Camp.PlayArea.xMax-1.95f && Mathf.Abs(p.y)<=Camp.PlayArea.yMax-1.95f && Camp.Stand(p,.39f)) return p;
            }
            return Vector2.zero;
        }

        readonly Vector2[] packPositions=new Vector2[ZoneRules.MaxAlive];

        int CachePackPositions()
        {
            int count=0;
            foreach(var enemy in Enemy.Alive)
                if(enemy && enemy.Field==Camp && !enemy.Dead) packPositions[count++]=enemy.transform.position;
            return count;
        }

        void BreakGrowthBox(CampProp prop,int force)
        {
            if(prop==Camp.Objective)
            {
                if(prop.Broken) BreakObjective(prop);
                return;
            }
            if(prop!=Camp.GrowthBox || !prop.Broken || ending || player.Dead) return;
            DropGrowth(prop.Center);
            if(Camp.PursuitSize==0) return;
            pursuit=new WoodsPursuit(Camp.PursuitSize,player.transform.position);
            atCrown=false;
            remedyUntil=nextStatus=0;
            ShowDoors();
            BeginRally();
        }

        void BeginRally()
        {
            rallyFrom=Time.time;
            rallyTo=nextPursuer=Time.time+(pursuit.Wave==1 ? .87f : .62f);
            player.Fx.Rustle(pursuit.Anchor,rallyTo-rallyFrom);
        }

        Vector2 Formation(PackRole role,bool resident=false)
        {
            Vector2 feet=player.transform.position;
            int rank=secondWave ? spawned-encounter.WaveBreak : spawned;
            Vector2 front=feet.sqrMagnitude>1 ? -feet.normalized : Vector2.up;
            var side=Vector2.Perpendicular(front);
            float turn=(Map.Rooms[RoomIndex].Variant%2==0?1:-1)*(secondWave?-1:1);
            var center=feet+front*Mathf.Clamp(feet.magnitude,4.6f,7.3f);
            float across=rank switch {0=>0,1=>-1.32f,2=>1.32f,3=>-.65f,4=>1.95f,_=>-2.2f};
            if(role==PackRole.Archer) across=3.45f;
            float distance=role switch { PackRole.Archer=>2.45f,PackRole.Brute=>1.58f,
                PackRole.Commander=>1.74f,PackRole.Elite=>1.5f,_=>rank>=3?1.2f:0 };
            var desired=center+side*(turn*across)+front*distance;
            if(resident)
            {
                float depth=Mathf.Abs(front.y)>.68f ? 4.9f:6.2f;
                float span=rank switch { 0=>.18f,1=>-2.7f,2=>3.4f,_=>-1.54f };
                float extra=rank switch{0=>-.38f,1=>.62f,2=>-.71f,_=>1.41f};
                if(role==PackRole.Archer)extra+=.78f;
                desired=feet+front*(depth+extra)+side*(turn*span);
            }
            // Prefer a visible open lane. Never pop into a sword swing or on top of a wolf.
            Vector2 best=Vector2.zero;
            float score=float.PositiveInfinity;
            for(int i=0;i<160;i++)
            {
                float a=i*2.39996f;
                var p=desired+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(.61f*Mathf.Sqrt(i));
                if(Mathf.Abs(p.x)>Camp.PlayArea.xMax-1.7f || Mathf.Abs(p.y)>Camp.PlayArea.yMax-1.8f || !Camp.Stand(p,.55f) ||
                    (feet-p).sqrMagnitude<12.25f) continue;
                bool occupied=false;
                if(resident)
                {
                    foreach(var jaw in Camp.Snares)if((p-jaw).sqrMagnitude<2.25f)occupied=true;
                    if(Camp.Objective!=null && (p-Camp.Objective.Center).sqrMagnitude<2)occupied=true;
                }
                foreach(var e in Enemy.Alive)
                    if(e && Vector2.SqrMagnitude(p-(Vector2)e.transform.position)<(resident?3.15f:1.44f)) {occupied=true;break;}
                if(occupied)continue;
                float cost=(p-desired).sqrMagnitude+(Camp.InView(p,.84f)?0:20)+(Camp.Clear(feet,p)?0:7);
                if(cost<score){score=cost;best=p;}
                if(score<=i*.37f)break;
            }
            return float.IsPositiveInfinity(score) ? WalkableDrop(center) : best;
        }

        bool ArrivalBlocked(Vector2 position)
        {
            if(!Camp.Stand(position,.55f) || Vector2.Distance(player.transform.position,position)<2.42f) return true;
            // A recoil or a charge can cross the landing between the leaf
            // effect and the actual spawn. Give the next spot a fresh tell.
            foreach(var enemy in Enemy.Alive)
                if(enemy && enemy.Field==Camp && ((Vector2)enemy.transform.position-position).sqrMagnitude<.81f)
                    return true;
            return false;
        }

        void TickPursuit()
        {
            if(!PursuitActive) return;
            if(pursuit.Advance()) BeginRally();
            if(!pursuit.CanJoin(Enemy.Alive.Count) || Time.time<nextPursuer-ArrivalLead) return;
            if(!pursuitEntry.HasValue)
            {
                if(!pursuit.TrySlot(Camp,player.transform.position,packPositions,CachePackPositions(),out var point))
                {
                    nextPursuer=Time.time+.45f;
                    return;
                }
                pursuitEntry=point;
                nextPursuer=Mathf.Max(nextPursuer,Time.time+.11f);
                player.Fx.Rustle(point,nextPursuer-Time.time);
            }
            if(Time.time<nextPursuer) return;
            var at=pursuitEntry.Value;
            pursuitEntry=null;
            if(ArrivalBlocked(at))
            {
                nextPursuer=Time.time+.25f;
                return;
            }
            // The pursuers bite in melee. No ranged fire, duplicate leader,
            // independent treasure or second encounter reward.
            SpawnPack(at,PackRole.Hunter,Map.Rooms[RoomIndex].Depth,pursuit.Entered);
            pursuit.Joined();
            nextPursuer=Time.time+.145f;
        }

        void TickPack()
        {
            if(Open || spawned>=toSpawn || Enemy.Alive.Count>=ZoneRules.MaxAlive) return;
            if(WaitingForWave)
            {
                if(Enemy.Alive.Count>(pursuit?.Living ?? 0)) return;
                JoinNextWave();
            }
            if(!wolfArrival.HasValue && Time.time>=nextSpawn-ArrivalLead)
            {
                wolfArrival=Formation(encounter.Pack[spawned]);
                nextSpawn=Mathf.Max(nextSpawn,Time.time+.13f);
                player.Fx.Rustle(wolfArrival.Value,nextSpawn-Time.time);
            }
            if(Time.time<nextSpawn)return;
            if(wolfArrival.HasValue && (PursuitActive ? ArrivalBlocked(wolfArrival.Value) :
                Vector2.Distance(player.transform.position,wolfArrival.Value)<1.55f))
            {
                wolfArrival=null;
                nextSpawn=Time.time+.22f;
                return;
            }
            Spawn();
            nextSpawn=Time.time+.17f;
        }
    }
}
