using System.Collections.Generic;
using DongHwa.Common;
using UnityEngine;

namespace DongHwa.Zone
{
    public sealed class ForestDrop
    {
        public readonly Vector2 Position;
        public readonly RelicId? Relic;
        public readonly RSkillKind Skill;
        public readonly LootGrade Grade;
        public readonly string Label;

        internal ForestDrop(Vector2 position,RelicId? relic,RSkillKind skill,LootGrade grade)
        {
            Position=position;
            Relic=relic;
            Skill=skill;
            Grade=grade;
            Label=SkillGrowth.Title(grade)+"  "+(relic.HasValue ? Relics.Name(relic.Value) : "R · "+SkillGrowth.SkillName(skill));
        }
    }

    public partial class ZoneRun
    {
        readonly Dictionary<int,List<ForestDrop>> forestLoot=new();
        public IReadOnlyList<ForestDrop> CurrentDrops => DropsIn(RoomIndex);
        public IReadOnlyList<ForestDrop> DropsIn(int index) =>
            forestLoot.TryGetValue(index,out var drops) ? drops : System.Array.Empty<ForestDrop>();

        void DropGrowth(Vector2 at)
        {
            var skill=Rewards.DrawSkill(RoomIndex,out var grade);
            PlaceDrop(at,null,skill,grade);
        }

        void PlaceDrop(Vector2 at,RelicId? relic,RSkillKind skill,LootGrade grade)
        {
            at=LootWithinReach(at);
            if(!forestLoot.TryGetValue(RoomIndex,out var drops))
                forestLoot[RoomIndex]=drops=new List<ForestDrop>(2);
            var spot=WalkableDrop(at);
            for(int i=0;i<16;i++)
            {
                if((!FangDrop.HasValue || (spot-FangDrop.Value).sqrMagnitude>4) &&
                    !drops.Exists(d=>(spot-d.Position).sqrMagnitude<6)) break;
                spot=WalkableDrop(at+new Vector2(Mathf.Cos(i*2.4f),Mathf.Sin(i*2.4f))*2.65f);
            }
            drops.Add(new ForestDrop(spot,relic,skill,grade));
            GameSound.Play("Draw",.34f,1.12f);
            nextStatus=0;
        }

        public ForestDrop NearbyDrop {get; private set;}
        public bool NearbyFang {get; private set;}
        public string InspectName {get; private set;}
        public string InspectEffect {get; private set;}
        public string InspectLink {get; private set;}
        public LootGrade InspectGrade {get; private set;}
        public bool InspectingLoot => NearbyFang || NearbyDrop!=null;

        bool InspectLoot()
        {
            var feet=(Vector2)player.transform.position;
            float best=1.68f*1.68f;
            ForestDrop pick=null;
            bool fang=FangDrop is Vector2 f && (f-feet).sqrMagnitude<=best;
            if(fang) best=(FangDrop.Value-feet).sqrMagnitude;
            for(int i=0;i<CurrentDrops.Count;i++)
            {
                var d=CurrentDrops[i];
                float distance=(feet-d.Position).sqrMagnitude;
                if(distance>=best) continue;
                best=distance;
                pick=d;
                fang=false;
            }
            if(NearbyDrop!=pick || NearbyFang!=fang)
            {
                InspectLink=null;
                NearbyDrop=pick;
                NearbyFang=fang;
                InspectGrade=pick?.Grade ?? LootGrade.Common;
                if(fang)
                {
                    InspectName=player.FangTier==0 ? "붉은 송곳니" : "송곳니 조각";
                    InspectEffect=player.FangTier switch {
                        0=>"공격력 +5% · R 경험치 +5",1=>"3타 명중 후 다음 기술 피해 +25%",
                        2=>"강화 기술 명중 시 체력 4 회복",_=>"체력 8 회복"};
                }
                else if(pick!=null)
                {
                    InspectName=pick.Relic.HasValue ? Relics.Name(pick.Relic.Value) : "R · "+SkillGrowth.SkillName(pick.Skill);
                    InspectEffect=pick.Relic is RelicId id ? Relics.Description(id).Replace("\n"," ") :
                        player.KnowsRSkill(pick.Skill) && player.RItemGrade(pick.Skill)>=pick.Grade ?
                        "중복 기술 · 5골드로 교환" : SkillGrowth.Description(pick.Skill);
                    if(pick.Relic is RelicId item && Relics.Partner(item) is RelicId mate && player.HasRelic(mate))
                        InspectLink=Relics.LinkEffect(item);
                }
            }
            if(!InspectingLoot || !controls["Visit"].WasPressedThisFrame()) return false;
            // Enter confirms panels and exits, but never consumes an item.
            if(controls["Visit"].activeControl is UnityEngine.InputSystem.Controls.KeyControl key &&
                key.keyCode!=UnityEngine.InputSystem.Key.F) return true;
            player.UsingGamepad=controls["Visit"].activeControl?.device is UnityEngine.InputSystem.Gamepad;
            // A deliberate pickup supersedes the line saying it just fell.
            siteNewsUntil=0;
            SiteHint=null;
            if(fang) CollectFang();
            else CollectDrop(pick);
            NearbyFang=false;
            NearbyDrop=null;
            return true;
        }

        void CollectDrop(ForestDrop chosen)
        {
            if(!forestLoot.TryGetValue(RoomIndex,out var drops) || player.Dead) return;
            for(int i=drops.Count-1;i>=0;i--)
            {
                var d=drops[i];
                if(d!=chosen) continue;
                drops.RemoveAt(i);
                var rank=player.RGrade;
                if(d.Relic is RelicId id && player.GrantRelic(id))
                {
                    pickupHint=d.Label+"   ·   "+(rank==LootGrade.Legendary ? "R 최고 등급" :
                        $"R 경험치 +{SkillGrowth.Value(d.Grade)}");
                    if(Relics.Partner(id) is RelicId mate && player.HasRelic(mate))
                        pickupHint="연계   ·   "+Relics.Name(mate)+" + "+Relics.Name(id)+"   ·   "+Relics.LinkEffect(id);
                }
                else if(!d.Relic.HasValue && player.LearnRSkill(d.Skill,d.Grade))
                    pickupHint=d.Label+" 보관   ·   전투 후 "+(player.UsingGamepad ? "[LB]   기술 교체" : options.SwapHint);
                else
                {
                    Rewards.Salvage();
                    pickupHint="중복 전리품   ·   +5 골드";
                }
                bool raised=rank<player.RGrade;
                if(raised) pickupHint+="   ·   "+SkillGrowth.Title(player.RGrade)+" 승급";
                GameSound.Play(raised ? "Steel" : "Deal",.38f,raised ? 1.42f : 1.16f);
                pickupHintUntil=Time.time+3.2f;
                nextStatus=0;
            }
        }
    }
}
