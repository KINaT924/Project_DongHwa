using System.Collections.Generic;
using DongHwa.Zone;
using NUnit.Framework;

public class GloamForgeTests
{
    [Test]
    public void EveryPairIsOrderIndependentAndAppearsInRealOffers()
    {
        var pairs=new HashSet<int>();
        var names=new HashSet<string>();
        for(int a=0;a<12;a++)
        for(int b=0;b<12;b++)
        {
            var id=Resonance.Pair((Temper)a,(Temper)b);
            if(a==b || a/4!=b/4){Assert.AreEqual(-1,id);continue;}
            Assert.AreEqual(id,Resonance.Pair((Temper)b,(Temper)a));
            Assert.That(id,Is.InRange(a/4*6,a/4*6+5));
            Assert.IsNotEmpty(Resonance.Effect(id));
            names.Add(Resonance.Name(id));
        }
        for(int seed=0;seed<64;seed++)
        for(int blade=0;blade<3;blade++)
        for(int a=0;a<2;a++)
        for(int b=0;b<2;b++)
            pairs.Add(Resonance.Pair(ForgeArts.Offer(seed,blade,0,a),ForgeArts.Offer(seed,blade,1,b)));
        Assert.AreEqual(18,names.Count);
        Assert.AreEqual(18,pairs.Count);
    }

    [Test]
    public void SideLoopsConnectWithoutDisclosingTheCrown()
    {
        for(int seed=-128;seed<128;seed++)
        {
            var map=new TrialMap(seed);
            int edges=0;
            for(int i=0;i<map.Rooms.Count;i++)
            {
                var node=map.Rooms[i];
                for(int d=0;d<4;d++)
                {
                    Assert.IsFalse(node.Walked(d));
                    int next=node.Doors[d];
                    if(next<0)continue;
                    if(node.Kind==RoomKind.Crown)Assert.IsTrue(map.Rooms[next].FinalApproach);
                    if(next>i)edges++;
                }
            }
            Assert.That(edges-map.Rooms.Count+1,Is.GreaterThanOrEqualTo(5));
            Assert.IsFalse(map.OnMap(map.Boss));
        }
    }
}
