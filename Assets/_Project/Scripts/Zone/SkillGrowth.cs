using System;
using System.Collections.Generic;

namespace DongHwa.Zone
{
    public enum RSkillKind { Strike, Fork, Ring, Dash }
    public enum LootGrade { Common, Rare, Unique, Legendary }

    // XP belongs to the slot, not the currently equipped attack. A rarer
    // drop sets a floor without consuming progress towards the next rank.
    public readonly struct SkillGrowth
    {
        public readonly LootGrade Grade;
        public readonly int XP;
        public int Required => Cost(Grade);
        public bool Maxed => Grade==LootGrade.Legendary;
        public float Fill => Maxed ? 1 : (float)XP/Required;

        SkillGrowth(LootGrade grade,int xp)
        {
            Grade=grade;
            XP=xp;
        }

        public static int Cost(LootGrade grade) => grade switch
        {
            LootGrade.Common=>10, LootGrade.Rare=>20, LootGrade.Unique=>30,
            LootGrade.Legendary=>0, _=>throw new ArgumentOutOfRangeException(nameof(grade))
        };

        public static int Value(LootGrade grade) => grade switch
        {
            LootGrade.Common=>5, LootGrade.Rare=>10, LootGrade.Unique=>15,
            LootGrade.Legendary=>25, _=>throw new ArgumentOutOfRangeException(nameof(grade))
        };

        public SkillGrowth Absorb(LootGrade grade)
        {
            if(Maxed) return this;
            int xp=XP+Value(grade);
            var rank=Grade;
            while(rank<LootGrade.Legendary && xp>=Cost(rank))
            {
                xp-=Cost(rank);
                rank++;
            }
            return new SkillGrowth(rank,rank==LootGrade.Legendary ? 0 : xp);
        }

        public SkillGrowth Equip(LootGrade grade) =>
            grade<=Grade ? this : new SkillGrowth(grade,grade==LootGrade.Legendary ? 0 : XP);

        public static string Title(LootGrade grade) => grade switch
        {
            LootGrade.Common=>"일반", LootGrade.Rare=>"레어", LootGrade.Unique=>"유니크",
            LootGrade.Legendary=>"전설", _=>throw new ArgumentOutOfRangeException(nameof(grade))
        };

        public static string Evolution(RSkillKind kind,LootGrade grade)
        {
            int tier=(int)grade;
            return kind switch
            {
                RSkillKind.Fork=>tier switch {0=>"갈래 베기",1=>"칼날 연장",2=>"교차 베기",_=>"교차 후 폭발"},
                RSkillKind.Dash=>tier switch {0=>"직선 돌진",1=>"잔상 베기",2=>"처치 시 재돌진",_=>"재돌진과 이중 잔상"},
                RSkillKind.Ring=>tier switch {0=>"회전 베기",1=>"이중 회전",2=>"흡인 후 회전",_=>"흡인 후 삼중 회전"},
                _=>tier==0?"정면 균열":$"연쇄 폭발 {tier}회"
            };
        }
        public static string Description(RSkillKind kind) => kind switch {
            RSkillKind.Strike=>"3단 차징 · 검을 내려쳐 정면에 균열을 낸다",
            RSkillKind.Fork=>"3단 차징 · 두 갈래로 벌어지는 사선 베기",
            RSkillKind.Ring=>"즉시 발동 · 주위의 적을 한 바퀴 베어낸다",
            _=>"즉시 발동 · 전방으로 돌진하며 경로 위의 적을 벤다"
        };

        public static string SkillName(RSkillKind kind) => kind switch
        {
            RSkillKind.Strike=>"강격", RSkillKind.Fork=>"쌍월", RSkillKind.Ring=>"달무리", RSkillKind.Dash=>"쇄도",
            _=>throw new ArgumentOutOfRangeException(nameof(kind))
        };

        public string Progress => Maxed ? "최고 등급" : XP+" / "+Required;
    }

    public partial class Player
    {
        public RSkillKind RSkill {get; private set;}
        public SkillGrowth RSlot {get; private set;}
        public LootGrade RGrade => RSlot.Grade;
        public int RLevel => (int)RGrade;

        readonly List<RSkillKind> learnedR = new() { RSkillKind.Strike };
        readonly LootGrade[] skillGrades = new LootGrade[(int)RSkillKind.Dash+1];
        public IReadOnlyList<RSkillKind> OwnedRSkills => learnedR;
        public LootGrade RItemGrade(RSkillKind kind) => skillGrades[(int)kind];

        public bool KnowsRSkill(RSkillKind kind) => learnedR.Contains(kind);
        public bool LearnRSkill(RSkillKind kind,LootGrade grade)
        {
            if(Dead || (uint)kind>=skillGrades.Length || (uint)grade>(uint)LootGrade.Legendary) return false;
            if(!learnedR.Contains(kind)) learnedR.Add(kind);
            else if(grade<=RItemGrade(kind)) return false;
            skillGrades[(int)kind]=grade;
            if(kind==RSkill) RSlot=RSlot.Equip(grade);
            return true;
        }

        public bool SelectRSkill(RSkillKind kind)
        {
            if(Dead || !learnedR.Contains(kind)) return false;
            RSkill=kind;
            RSlot=RSlot.Equip(RItemGrade(kind));
            return true;
        }

        public void ResetSkillGrowth()
        {
            RSkill=RSkillKind.Strike;
            learnedR.Clear();
            learnedR.Add(RSkillKind.Strike);
            Array.Clear(skillGrades,0,skillGrades.Length);
            RSlot=default;
        }

        public bool EquipRSkill(RSkillKind kind,LootGrade grade)
        {
            if(Dead || (uint)kind>(uint)RSkillKind.Dash || (uint)grade>(uint)LootGrade.Legendary) return false;
            LearnRSkill(kind,grade);
            return SelectRSkill(kind);
        }
    }
}
