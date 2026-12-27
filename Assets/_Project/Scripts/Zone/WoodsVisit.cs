using System.Collections.Generic;
using DongHwa.Common;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DongHwa.Zone
{
    public partial class ZoneRun
    {
        public WoodsRewards Rewards { get; private set; }
        public bool ChoosingReward => rewardsUI!=null && rewardsUI.Visible;
        public RoomKind CurrentKind => InCottage || Map==null ? RoomKind.Passage : Map.Rooms[RoomIndex].Kind;
        public bool AtShop => CurrentKind==RoomKind.Shop;
        public static readonly Vector2 CounterPoint=new(0,-.35f);
        public bool NearTrader => AtShop && Vector2.Distance(player.transform.position,CounterPoint)<2.75f;
        public int RewardFocus => ChoosingReward ? rewardsUI.Focus : -1;

        RewardView rewardsUI;
        RectTransform cottageUI;
        WoodsMerchant merchant;
        WoodsEncounter encounter;
        Enemy commander;
        readonly HashSet<PackRole> introduced=new();
        bool locked, onCounter;
        bool secondWave;
        WoodsPursuit pursuit;
        float rallyFrom, rallyTo, nextPursuer;
        Vector2? pursuitEntry;
        // Only count the chest pursuit here. The ongoing encounter and
        // commander reinforcements retain their own completion conditions.
        public bool PursuitActive => pursuit!=null && pursuit.Remaining>0;
        public int PackWaves => pursuit!=null ? WoodsPursuit.Waves : 0;
        public int PackWave => pursuit?.Wave ?? 0;
        public int PackTotal => pursuit?.Total ?? 0;
        public int PackRemaining => pursuit?.Remaining ?? 0;
        public int RallyCount => PursuitActive && Time.time<rallyTo && !ending ? 1 : 0;
        public float RallyProgress => Mathf.InverseLerp(rallyFrom,rallyTo,Time.time);
        public Vector2 RallyPoint(int i) => i==0 && pursuit!=null ? pursuit.Anchor : Vector2.zero;
        float messageUntil,objectiveLeadUntil;
        public bool ManagingSkills => ChoosingReward && rewardsUI.Managing;
        string tip, winnings;
        int unlockFrame;

        void BeginWoods(Canvas canvas)
        {
            gameObject.AddComponent<CampInputPhase>().Owner=this;
            oldScale=Time.timeScale;
            options=new CampOptions(controls,null);
            cottageUI=CampUI.Node(canvas.transform,"Cottage UI",0,0,1280,720);
            campMenu=new CampMenu(cottageUI,options,controls,true,false,true);
            Rewards=new WoodsRewards(journey.Seed);
            rewardsUI=new RewardView(canvas,player,controls);
        }

        void SetEncounter()
        {
            NearbyDrop=null;
            NearbyFang=false;
            encounter=Rewards!=null && !InBossRoom ? WoodsEncounter.For(Map.Rooms[RoomIndex]) : null;
            commander=null;
            secondWave=false;
            pursuit=null;
            pursuitEntry=null;
            rallyTo=rallyFrom=0;
            onCounter=false;
            tip=winnings=null;
            objectiveLeadUntil=Time.time+2.4f;
            messageUntil=0;
            if(encounter?.Count==0) Map.Rooms[RoomIndex].Cleared=true;
            if (AtShop)
            {
                merchant??=new WoodsMerchant();
            }
            merchant?.Set(AtShop);
            RefreshDrop();

        }

        bool WaitingForWave => encounter!=null && encounter.WaveBreak>0 &&
            spawned==encounter.WaveBreak && !secondWave;

        void SpawnPack(Vector2 pos,PackRole role,int depth,int pursuitSeat=-1,bool resident=false)
        {
            var enemy=Instantiate(enemyPrefab,pos,Quaternion.identity);
            enemy.Init(player,WoodsEncounter.Health(role,depth),WoodsEncounter.Power(role,depth));
            enemy.Field=Camp;
            enemy.WalkBounds=player.WalkBounds;
            enemy.SetWolf(BeastFrames(role),false);
            enemy.SetShadow(footShadow,role switch {
                PackRole.Commander=>2.18f, PackRole.Brute=>1.75f, PackRole.Elite=>1.63f,
                PackRole.Flanker=>1.30f, _=>1.35f
            });
            enemy.PursuitSeat=pursuitSeat;
            enemy.SetPackRole(role,Reinforce);
            if(resident)enemy.SetVigil();
            enemy.Killed+=OnKilled;
            if (role==PackRole.Commander) commander=enemy;
            if(pursuitSeat<0 && spawned<siteWaveEnd)StrikePack(enemy);
            if (role!=PackRole.Hunter && introduced.Add(role))
            {
                tip=WoodsEncounter.Tip(role);
                messageUntil=Time.time+4.2f;
                nextStatus=0;
            }
        }

        Enemy Reinforce(Vector2 location)
        {
            if (!commander || commander.Dead || ending || Enemy.Alive.Count>=ZoneRules.MaxAlive) return null;
            var wolf=Summon(location);
            wolf.Killed+=OnKilled;
            return wolf;
        }

        void TrackPackLoss(Enemy unit)
        {
            if (unit.Pursuing) pursuit.Lost();
            if (unit==commander)
            {
                commander=null;
                DropFang(unit.transform.position);
            }
        }

        void JoinNextWave()
        {
            secondWave=true;
            nextSpawn=Time.time+.78f;
            tip="숲이 흔들린다    ·    두 번째 무리";
            messageUntil=Time.time+1.45f;
            nextStatus=0;
            GameSound.Play("Step",.38f,.68f);
        }

        void ShowGoal()
        {
            string goal="";
            if (AtShop) goal=onCounter ? "약병과 유물" : "상인에게 다가가기";
            else if (OmenPosition.HasValue) goal=sites[site]+" 발견";
            else if (CurrentKind==RoomKind.Crossing) goal="왕의 문을 찾아라";
            else if (System.Array.IndexOf(Map.Rooms[RoomIndex].Doors,Map.Boss)>=0) goal="왕의 문을 발견했다";
            string place=Map.Rooms[RoomIndex].RegionName+"  ·  "+(encounter?.Title ?? title);
            hud.SetRoom(goal.Length==0 ? place : $"{place}    ·    {goal}");
        }

        void PayRoom()
        {
            bool crownOpen=System.Array.Exists(Map.Rooms[Map.Boss].Doors,i=>i>=0 && Map.Rooms[i].Cleared);
            if (!Rewards.Clear(RoomIndex,encounter,player)) return;
            nextStatus=0;
            messageUntil=0;
            winnings=encounter.Coins>0 ? $"+{encounter.Coins} 골드" : "";
            if (Rewards.LastHeal>0)
                winnings+=(winnings.Length>0?"   ·   ":"")+$"체력 +{Rewards.LastHeal}";
            if (winnings.Length>0)
            {
                hud.SetRoom($"{encounter.Title}   ·   {winnings}");
                remedyUntil=Time.time+2.2f;
                GameSound.Play("Deal",.24f,1.26f);
            }
            if(encounter.Offer && Rewards.ReserveRelic(RoomIndex,player.Relics,crownOpen) is RelicId relic)
                PlaceDrop(fallenAt,relic,default,Relics.Grade(relic));
        }

        void Hold()
        {
            if (locked) return;
            if (Time.time>=pickupHintUntil) pickupHintUntil=0;
            locked=true;
            player.CancelActions();
            player.StopKnockback();
            player.InStory=true;
            player.StoryPose(AtShop?Vector2.up:player.Facing,false);
            hud.SetStatus("");
            hud.SetRoom("");
        }

        void CloseMenu()
        {
            rewardsUI.Hide();
            ShowGoal();
            remedyUntil=0;
            if (pickupHintUntil>0) pickupHintUntil=Mathf.Max(pickupHintUntil,Time.time+2.5f);
            unlockFrame=Time.frameCount+1;
            nextStatus=0;
            travelAfter=Time.time+.28f;
        }

        void OpenShop()
        {
            rewardsUI.SetWallet(Rewards.Gold,true);
            rewardsUI.Shop(Rewards.Stock,WoodsRewards.TonicCost,WoodsRewards.RelicCost,
                Rewards.TonicSold,Rewards.RelicSold);
        }

        bool HandleRewards()
        {
            if (locked && !rewardsUI.Visible)
            {
                // RoomCleared latches a held attack. A held click must not lock movement.
                if (Time.frameCount<=unlockFrame) return true;
                player.RoomCleared();
                player.InStory=false;
                locked=false;
            }
            bool canInspect=Open;
            rewardsUI.SetWallet(Rewards.Gold,Open && !InBossRoom);
            bool visible=rewardsUI.Visible;
            int action=rewardsUI.Tick(canInspect,options?.SwapPressed==true);
            if (visible && !rewardsUI.Visible)
            {
                CloseMenu();
                return true;
            }
            if (rewardsUI.Visible)
            {
                Hold();
                if (action==-1) return true;
                if(rewardsUI.Managing)
                {
                    if(Open && (uint)action<player.OwnedRSkills.Count && player.SelectRSkill(player.OwnedRSkills[action]))
                    {
                        GameSound.Play("Steel",.28f,1.18f);
                        CloseMenu();
                    }
                }
                else if (AtShop)
                {
                    if (action==-2 || action==2) CloseMenu();
                    else if (Rewards.Buy(action,player)) OpenShop();
                }
                return true;
            }
            TrackHint=null;
            if(InspectLoot() || VisitSite() || TickOmen() || SearchTracks()) return true;
            if (AtShop)
            {
                if (onCounter!=NearTrader) { onCounter=NearTrader; ShowGoal(); nextStatus=0; }
                var interact=controls["Visit"];
                if (onCounter && interact.WasPressedThisFrame() && Time.time>=travelAfter)
                {
                    player.UsingGamepad=interact.activeControl?.device is Gamepad;
                    Hold();
                    OpenShop();
                    return true;
                }
            }
            return false;
        }

        bool RoomHint(bool pad)
        {
            if (commander && commander.Calling)
            {
                // The live horn bar already owns this cue. Do not cache a second
                // instruction that lingers after the summoned hunter arrives.
                hud.SetStatus("");
                return true;
            }
            if (player.CounterReady || player.CanLinkReap) return false;
            if (AtShop)
            {
                hud.SetStatus(onCounter ? $"[{VisitKey(pad)}]  거래하기    ·    {Rewards.Gold} 골드" : "등불 아래 상인에게 다가가자");
                return true;
            }
            if(Time.time<pickupHintUntil && FangHint())return true;
            if(!Open && FirstWhisper() is string whisper)
            {
                hud.SetStatus(whisper);
                return true;
            }
            if (!Open && Time.time<messageUntil && !string.IsNullOrEmpty(tip) &&
                (Time.time>=objectiveLeadUntil || !(Camp.Nesting || Camp.Rallying || Camp.ArmedTraps)))
            {
                hud.SetStatus(tip);
                return true;
            }
            if (!Open && !PursuitActive)
            {
                string instruction=Camp.Nesting ? "뼈 무덤을 부수면 굴에서 늑대가 나오지 않는다" :
                    Camp.Rallying ? "붉은 군기를 꺾어 적의 공격을 약화시키자" :
                    Camp.ArmedTraps ? "덫으로 야수를 유인하라   ·   구르기로 통과" : null;
                if(instruction!=null) {hud.SetStatus(instruction);return true;}
            }
            if (FangHint()) return true;
            if (!Open) return false;
            var room=Map.Rooms[RoomIndex];
            for(int i=0;i<4;i++)
            {
                int next=room.Doors[i];
                if (next<0 || Vector2.Distance(player.transform.position,Gates[i])>2.9f) continue;
                var n=Map.Rooms[next];
                if (n.Kind==RoomKind.Crown) return false;
                string path=n.Site==ForestSite.Forge && !n.SiteUsed ? (n.SiteFound?"대장간   ·   검을 각성할 수 있다":"나무 사이로 쇳소리가 울린다") :
                    n.Site==ForestSite.Cottage && !n.Seen ? "사과 향과 함께 익숙한 목소리가 들린다" :
                    n.Site==ForestSite.Abattoir && !n.Seen ? "녹슨 갈고리가 흔들린다" :
                    n.Site==ForestSite.Churchyard && !n.Seen ? "누군가 조종을 울리고 있다" :
                    n.Kind==RoomKind.Shop ? "상점    ·    약병과 유물" :
                    n.Drop.HasValue ? "놓고 온 송곳니를 회수할 수 있다" :
                    DropsIn(next).Count>0 ? "놓고 온 전리품이 있다" :
                    n.Cleared ? null : n.HasCommander ? (player.FangTier==0 ? "깃발    ·    지휘관이 성장 유물을 지니고 있다" : "깃발    ·    지휘관이 송곳니 조각을 지니고 있다") :
                    n.Kind switch {
                        RoomKind.Elite=>"정예    ·    뿔 늑대와 유물",
                        RoomKind.Shrine=>"버려진 제단    ·    회복과 유물",
                        RoomKind.Cache when n.Quiet=>"숲속의 빈터    ·    낯선 기척",
                        RoomKind.Cache=>n.Site==ForestSite.Cottage?"할머니의 집":"약초꾼의 은신처    ·    회복과 골드",
                        _=>CampField.Omen(n)
                    };
                if (path==null) break;
                hud.SetStatus(path);
                return true;
            }
            return false;
        }
    }
}
