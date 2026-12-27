using System.Collections.Generic;
using System.Linq;
using DongHwa.Zone;
using NUnit.Framework;

public class WoodsRouteTests
{
    static HashSet<int> Reach(TrialMap map,int exclude=-1)
    {
        var found=new HashSet<int>{0};
        var q=new Queue<int>();
        q.Enqueue(0);
        while (q.Count>0)
        {
            var n=map.Rooms[q.Dequeue()];
            foreach (int next in n.Doors)
                if (next>=0 && next!=exclude && found.Add(next)) q.Enqueue(next);
        }
        return found;
    }

    [Test]
    public void BothTrailsMeetAtCampAndKingNeverNeedsAnElite()
    {
        var kingSides=new HashSet<int>();
        var firstElite=new HashSet<int>();
        for (int seed=0;seed<512;seed++)
        {
            var m=new TrialMap(seed);
            Assert.AreEqual(ZoneRules.MaxRooms,m.Rooms.Count);
            Assert.AreEqual(m.Rooms.Count,Reach(m).Count);
            Assert.IsFalse(Reach(m,m.Camp).Contains(m.Boss));
            Assert.IsTrue(Reach(m,m.Shop).Contains(m.Boss));
            Assert.IsTrue(m.Rooms[m.Camp].Doors.Contains(m.Shop));
            Assert.AreEqual(1,m.Rooms.Count(n=>n.Kind==RoomKind.Camp));
            Assert.AreEqual(5,m.Rooms.Count(n=>n.HasCommander));
            Assert.AreEqual(2,m.Rooms.Count(n=>n.Kind==RoomKind.Elite));
            Assert.AreEqual(RoomKind.Crown,m.Rooms[m.Boss].Kind);
            Assert.IsTrue(m.Rooms[m.Shop].DeadEnd);
            Assert.AreEqual(1,WoodsEncounter.For(m.Rooms[0]).Count);
            kingSides.Add(System.Math.Sign(m.Rooms[m.Boss].Cell.x));
            firstElite.Add(m.Rooms.First(n=>n.Kind==RoomKind.Elite).Cell.x);
            for(int i=0;i<m.Rooms.Count;i++)
            {
                var n=m.Rooms[i];
                for(int d=0;d<4;d++)
                {
                    int id=n.Doors[d];
                    if (id<0) continue;
                    Assert.AreEqual(n.Cell+TrialMap.Axis[d],m.Rooms[id].Cell);
                    Assert.AreEqual(i,m.Rooms[id].Doors[(d+2)%4]);
                }
                if (n.Kind==RoomKind.Elite) Assert.IsTrue(Reach(m,i).Contains(m.Boss));
                if (i==m.Boss) continue;
                var encounter=WoodsEncounter.For(n);
                Assert.AreEqual(i==m.Shop || n.Quiet,encounter.Count==0);
                Assert.AreEqual(n.HasCommander?1:0,encounter.Pack.Count(role=>role==PackRole.Commander));
                if (encounter.WaveBreak!=0) Assert.Less(encounter.WaveBreak,encounter.Count);
            }
        }
        Assert.AreEqual(2,kingSides.Count);
        Assert.AreEqual(2,firstElite.Count);
    }

    [Test]
    public void PrototypeStoriesRetainTheirOriginalLayout()
    {
        var map=new TrialMap(328,false);
        Assert.IsTrue(map.Rooms.All(n=>n.Kind==RoomKind.Passage));
        Assert.AreEqual(-1,map.Camp);
        Assert.AreEqual(-1,map.Shop);
        Assert.AreEqual(map.Rooms.Count,Reach(map).Count);
    }

    [Test]
    public void SixUncollectedGroundRelicsNeverRepeatOrCompeteWithStock()
    {
        for(int seed=0;seed<512;seed++)
        {
            var map=new TrialMap(seed);
            var wallet=new WoodsRewards(seed);
            var replay=new WoodsRewards(seed);
            var drops=new HashSet<RelicId>{wallet.Stock};
            var empty=System.Array.Empty<RelicId>();
            for(int i=0;i<map.Rooms.Count;i++)
            {
                if(WoodsEncounter.For(map.Rooms[i])?.Offer!=true) continue;
                bool crownOpen=drops.Count>=5;
                var drop=wallet.ReserveRelic(i,empty,crownOpen);
                Assert.IsTrue(drop.HasValue);
                Assert.AreEqual(drop,replay.ReserveRelic(i,empty,crownOpen));
                Assert.IsTrue(drops.Add(drop.Value));
                if(crownOpen) Assert.AreNotEqual(RelicId.Bell,drop.Value);
            }
            Assert.AreEqual(7,drops.Count);
        }
    }
}
