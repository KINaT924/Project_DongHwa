using DongHwa.Common;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DongHwa.Zone
{
    public sealed partial class WoodsRewards
    {
        readonly bool[] struck=new bool[2];
        public Temper Offer(int blade,int smith,int side)=>ForgeArts.Offer(seed,blade,smith,side);
        public bool Paid(int smith)=>struck[smith];

        // Check everything before committing. Inspecting a hand is free.
        internal bool Forge(Player hero,int smith,int side)
        {
            if((uint)smith>=2 || (uint)side>=2 || struck[smith] || !hero || hero.Dead ||
                Gold<ForgeArts.Price(smith))return false;
            if(!hero.Inscribe(Offer(hero.BladeStyle,smith,side)))return false;
            struck[smith]=true;
            Gold-=ForgeArts.Price(smith);
            return true;
        }
    }

    public partial class Player
    {
        internal void Supper()
        {
            MaxHp+=6;
            Heal(18);
            Fx.Mend(transform.position);
        }
    }

    public partial class ZoneRun
    {
        SiteFolio folio;
        public bool ReadingSite => folio?.Visible==true;
        public int SiteFocus=>ReadingSite?folio.Focus:-1;
        public string SiteHint {get;private set;}
        string siteNews;
        float siteNewsUntil,metalAt;
        bool wasLit;
        int siteWaveEnd;

        string FirstWhisper()
        {
            if(Camp.SilentSite || Time.time>objectiveLeadUntil || PursuitActive)return null;
            return Camp.Site switch
            {
                ForestSite.Cottage=>"저 집에서 할머니가 내 이름을 부른다.",
                ForestSite.Abattoir=>"도마 옆의 사슬을 당기면 늑대들을 덮칠 수 있다.",
                ForestSite.Churchyard=>"종을 울리면 늑대들의 발을 묶을 수 있다.",
                _=>null
            };
        }

        void StrikePack(Enemy beast)
        {
            if(!beast || beast.Dead || beast.Field!=Camp || beast.King)return;
            player.Fx.Burst(beast.transform.position,Vector2.up,true);
            if(Camp.Site==ForestSite.Churchyard)beast.Snare(2f);
            else beast.TakeHit(32,Vector2.zero);
        }
        float savedPace;
        public Temper ForgeOption(int side)=>Rewards.Offer(player.BladeStyle,Camp.Smith,side);

        void StartSite(TrialMap.Node room)
        {
            SiteHint=siteNews=null;
            siteNewsUntil=0;
            siteWaveEnd=0;
            Camp.SilentSite=room.SiteUsed;
            metalAt=Time.time+1.1f;
            wasLit=false;
        }

        bool VisitSite()
        {
            SiteHint=Time.time<siteNewsUntil ? siteNews : null;
            if(Camp==null || Camp.Site==ForestSite.None || InspectingLoot)return false;
            var room=Map.Rooms[RoomIndex];
            if(room.SiteUsed || PursuitActive)return false;
            var delta=(Vector2)player.transform.position-Camp.SitePoint;
            bool forge=room.Site==ForestSite.Forge;
            if(forge && Time.time>metalAt && !room.SiteFound)
            {
                GameSound.Play("Hammer",.21f,.81f);
                metalAt=Time.time+6.5f;
            }
            if(delta.sqrMagnitude<25 && !room.SiteFound)
            {
                room.SiteFound=true;
                GameSound.Play("Draw",.36f,.77f);
            }
            if(forge && !Open) return false;
            if(delta.sqrMagnitude>2.05f*2.05f || !Camp.Clear(player.transform.position,Camp.SitePoint))
            {
                if(!wasLit && Open && !forge && !room.SiteFound)
                {
                    wasLit=true;
                    siteNews=room.Site switch
                    {
                        ForestSite.Cottage=>"문틈으로 따뜻한 빵 냄새가 새어 나온다.",
                        ForestSite.Abattoir=>"갈고리 끝에 무언가 걸려 있다.",
                        _=>"종 아래의 흙이 갓 뒤집혀 있다."
                    };
                    siteNewsUntil=Time.time+2.5f;
                }
                if(!wasLit && Open && forge && !room.SiteFound)
                {
                    wasLit=true;
                    siteNews=Camp.Terrain switch
                    {
                        Reach.Abbey=>"무너진 회랑 너머로 대장장이의 망치 소리가 울린다.",
                        Reach.HuntingPath=>"수레바퀴 자국 끝에서 불티가 날아온다.",
                        _=>"나무 너머에서 쇠 두드리는 소리가 난다."
                    };
                    siteNewsUntil=Time.time+3;
                    GameSound.Play("Hammer",.33f,.8f);
                }
                return false;
            }
            string action=room.Site switch
            {
                ForestSite.Forge=>"숨은 대장간    ·    각성 "+ForgeArts.Price(Camp.Smith)+" 골드",
                ForestSite.Cottage=>"할머니의 문을 두드린다",
                ForestSite.Abattoir=>"도축장의 사슬을 살핀다",
                _=>"공동묘지의 종을 살핀다"
            };
            SiteHint=$"[{VisitKey(player.UsingGamepad)}]    {action}";
            if(!controls["Visit"].WasPressedThisFrame() || Time.time<travelAfter)return false;
            player.UsingGamepad=controls["Visit"].activeControl?.device is Gamepad;
            folio??=new SiteFolio(campHud.Root);
            folio.Show(this,player);
            savedPace=Time.timeScale;
            Camp.Paused=true;
            Time.timeScale=0;
            if(!Application.isBatchMode)Cursor.visible=true;
            return true;
        }

        void ReadSite()
        {
            int decision=folio.Tick();
            if(decision==-1)return;
            var room=Map.Rooms[RoomIndex];
            if(decision>=0 && !room.SiteUsed)
            {
                if(Camp.Site==ForestSite.Forge)
                {
                    if(!Rewards.Forge(player,Camp.Smith,decision)){folio.Refuse();return;}
                    var art=ForgeOption(decision);
                    siteNews=player.BladeName+"    ·    "+ForgeArts.Name(art)+" 각성";
                    if(player.Harmony>=0)
                        siteNews+="    /    "+Resonance.Name(player.Harmony)+" 공명 개방";
                    GameSound.Play("AnvilStrike",.59f,.93f);
                    player.Fx.ChargeStep(player.transform.position,Vector2.up,3);
                }
                else ResolveStory(room.Site,decision);
                Camp.SiteDecision=decision+1;
                Camp.SilentSite=room.SiteUsed=true;
                siteNewsUntil=Time.time+3.4f;
            }
            folio.Hide();
            Time.timeScale=savedPace;
            player.RoomCleared();
            resuming=true;
            travelAfter=Time.time+.25f;
            nextStatus=0;
        }

        void ResolveStory(ForestSite place,int choice)
        {
            if(place==ForestSite.Cottage)
            {
                if(choice==0)
                {
                    float before=player.Hp;
                    player.Supper();
                    siteNews=$"아직 따뜻하다.   최대 체력 +6    ·    체력 {player.Hp-before:0.#} 회복";
                }
                else
                {
                    Rewards.FindCoins(15);
                    siteNews="바구니 밑에서 동전을 찾았다.    ·    골드 +15";
                }
                GameSound.Play("Deal",.48f,.78f);
                return;
            }
            if(choice==1)
            {
                if(place==ForestSite.Abattoir)
                {
                    Rewards.FindCoins(20);
                    siteNews="사냥꾼의 이름이 새겨진 동전이다.    ·    골드 +20";
                }
                else
                {
                    float before=player.Hp;
                    player.Heal(24);
                    player.Fx.Mend(player.transform.position);
                    siteNews="종이 울리지 않자 숲도 잠잠해졌다."+
                        (player.Hp>before?$"    ·    체력 {player.Hp-before:0.#} 회복":"");
                }
                GameSound.Play("Draw",.4f,.83f);
                return;
            }
            bool bell=place==ForestSite.Churchyard;
            player.Fx.Toll(Camp.SitePoint,bell);
            if(!Open)
            {
                // A player at the north door can reach the chain before the
                // whole pack has spawned. Include this wave's last arrivals.
                siteWaveEnd=secondWave || encounter.WaveBreak==0 ? toSpawn : encounter.WaveBreak;
                foreach(var beast in new System.Collections.Generic.List<Enemy>(Enemy.Alive))
                    StrikePack(beast);
            }
            if(bell)
            {
                if(Rewards.ReserveRelic(500+RoomIndex,player.Relics,false) is RelicId gift)
                {
                    PlaceDrop(Camp.SitePoint,gift,default,Relics.Grade(gift));
                    siteNews="종 아래, 묻힌 유품이 드러났다.";
                }
                else
                {
                    Rewards.FindCoins(15);
                    siteNews="빈 무덤에서 동전을 찾았다.    ·    골드 +15";
                }
                GameSound.Play("ChapelBell",.62f,.88f);
            }
            else
            {
                var skill=Rewards.DrawSkill(RoomIndex+500,out _);
                PlaceDrop(Camp.SitePoint,null,skill,LootGrade.Rare);
                siteNews="고리에서 사냥꾼의 검술서가 떨어졌다.";
                GameSound.Play("ChainDrop",.60f,.82f);
            }
        }
    }
}
