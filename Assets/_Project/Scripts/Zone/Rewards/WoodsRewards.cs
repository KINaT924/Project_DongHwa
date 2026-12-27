using System;
using System.Collections.Generic;

namespace DongHwa.Zone
{
    // A separate random stream keeps doors and spawn positions independent of shopping.
    public sealed partial class WoodsRewards
    {
        public const int TonicCost=30, RelicCost=45, TonicHealth=25;
        readonly int seed;
        readonly HashSet<int> paid = new();
        public int Gold { get; private set; }
        public int RoomsCleared => paid.Count;
        public RelicId Stock { get; }
        public bool TonicSold { get; private set; }
        public bool RelicSold { get; private set; }
        readonly HashSet<RelicId> reserved = new();
        int boxesOpened;
        readonly List<RSkillKind> bag = new() { RSkillKind.Dash,RSkillKind.Ring,RSkillKind.Fork };
        public int LastHeal { get; private set; }

        public WoodsRewards(int seed)
        {
            this.seed=seed;
            // Reserve one universal relic so the shop never sells a duplicate.
            var stock = new[]{RelicId.Apple,RelicId.Whetstone,RelicId.Hourglass,RelicId.Knot};
            Stock=stock[new Random(seed ^ 0x253b5f).Next(stock.Length)];
        }

        public bool Clear(int room, WoodsEncounter encounter, Player player)
        {
            if (room<0 || encounter==null || encounter.Count==0 || player.Dead ||
                !paid.Add(room)) return false;
            Gold+=encounter.Coins;
            float hp=player.Hp;
            player.MendAfterBattle();
            if (encounter.Healing>0 && player.Hp<player.MaxHp)
            {
                player.Heal(encounter.Healing);
                player.Fx.Mend(player.transform.position);
            }
            LastHeal=UnityEngine.Mathf.RoundToInt(player.Hp-hp);
            return true;
        }

        // Reserve on spawn, even if the player leaves it lying in another room.
        public RelicId? ReserveRelic(int room,IReadOnlyList<RelicId> owned,bool crownOpen)
        {
            var available=new List<RelicId>();
            for(int i=0;i<Relics.Count;i++)
            {
                var id=(RelicId)i;
                if(id!=Stock && !reserved.Contains(id) && !(crownOpen && id==RelicId.Bell))
                    available.Add(id);
            }
            foreach(var id in owned) available.Remove(id);
            if(available.Count==0) return null;
            var rng=new Random(unchecked(seed+room*104729));
            // Weight a missing companion without reserving uncollected items twice.
            foreach(var item in owned)
                if(Relics.Partner(item) is RelicId partner && available.Contains(partner))
                    for(int weight=0;weight<6;weight++) available.Add(partner);
            var relic=available[rng.Next(available.Count)];
            reserved.Add(relic);
            return relic;
        }

        // The chain offers the same manual as before, but only boxes advance
        // the grade schedule or consume a guaranteed introductory technique.
        public RSkillKind ChainSkill(int room) => RollSkill(room+500,false,out _);

        public RSkillKind DrawSkill(int room,out LootGrade grade)
        {
            var skill=RollSkill(room,true,out int roll);
            // The first two techniques teach the moves. Let early relics
            // pay for the first promotion before offering a rare floor.
            boxesOpened++;
            grade=boxesOpened<=2 || roll<78 ? LootGrade.Common :
                boxesOpened<8 || roll<97 ? LootGrade.Rare : LootGrade.Unique;
            return skill;
        }

        RSkillKind RollSkill(int room,bool consume,out int roll)
        {
            var rng=new Random(unchecked((seed^0x498f2a)+room*42589));
            roll=rng.Next(100);
            if(bag.Count==0) return (RSkillKind)rng.Next(4);
            int index=rng.Next(bag.Count);
            var skill=bag[index];
            if(consume) bag.RemoveAt(index);
            return skill;
        }

        public void FindCoins(int value) => Gold=System.Math.Max(0,Gold+value);
        public void Salvage() => Gold+=5;

        public bool Buy(int index,Player player)
        {
            if (player.Dead) return false;
            if (index==0 && !TonicSold && Gold>=TonicCost && player.Hp<player.MaxHp)
            {
                player.Heal(TonicHealth);
                player.Fx.Mend(player.transform.position);
                Gold-=TonicCost;
                TonicSold=true;
                return true;
            }
            if (index!=1 || RelicSold || Gold<RelicCost || !player.GrantRelic(Stock)) return false;
            Gold-=RelicCost;
            RelicSold=true;
            return true;
        }
    }
}
