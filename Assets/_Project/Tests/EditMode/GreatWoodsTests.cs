using System.Collections.Generic;
using System.Linq;
using DongHwa.Zone;
using NUnit.Framework;
using UnityEngine;

public class GreatWoodsTests
{
    [Test]
    public void TwoHunterTrailsAlwaysStayClearOfTheKingsApproach()
    {
        for(int seed=-500;seed<500;seed++)
        {
            var map=new TrialMap(seed);
            Assert.AreEqual(2,map.Rooms.Count(n=>n.BurrowExit>=0));
            foreach(var end in map.Rooms.Where(n=>n.BurrowExit>=0))
            {
                var node=map.Rooms[end.BurrowExit];
                Assert.IsTrue(node.Kind==RoomKind.Fork || node.Kind==RoomKind.Crossing);
                for(int i=0;i<3;i++)
                {
                    Assert.GreaterOrEqual(node.ScentDoor,0);
                    node=map.Rooms[node.Doors[node.ScentDoor]];
                    Assert.IsFalse(node.Kind==RoomKind.Vanguard || node.Kind==RoomKind.Crown);
                }
                Assert.AreSame(end,node);
                Assert.AreEqual(-1,end.ScentDoor);
            }
        }
    }

    [Test]
    public void GreatswordKeepsFirstAndFinalContactButConnectsFaster()
    {
        var weapon=ScriptableObject.CreateInstance<CharacterData>();
        try
        {
            weapon.attackCooldown=.77f;
            for(int i=1;i<=3;i++)
            {
                var original=GreatswordCut.At(i,weapon,true);
                var cut=original.ForBlade(0,i,true);
                Assert.AreEqual(original.HoldTime,cut.HoldTime);
                Assert.AreEqual(original.Contact,cut.Contact);
                Assert.AreEqual(i==2?.165f:original.Windup,cut.Windup,.0001f);
                Assert.Less(cut.Recovery,original.Recovery);
                Assert.Greater(cut.Recovery,GreatswordCut.HeavyLink);
                Assert.AreEqual(original.Recovery,original.ForBlade(0,i,false).Recovery);
            }
        }
        finally {Object.DestroyImmediate(weapon);}
    }

    [Test]
    public void WalkingCatchesABarrelCornerWithoutCrossingTheBarrel()
    {
        var field=new CampField();
        var boot=new UnityEngine.Vector2(-7,-.94f);
        var center=new UnityEngine.Vector2(-7,-.35f);
        var step=UnityEngine.Vector2.right*.1f;
        for(int i=0;i<25;i++)
        {
            boot=field.Walk(boot,step);
            center=field.Walk(center,step);
        }
        Assert.Greater(boot.x,-5);
        Assert.LessOrEqual(boot.y,-1.01f);
        Assert.Less(center.x,-6.77f);
        Assert.AreEqual(-.35f,center.y,.001f);
    }

    [Test]
    public void CrownMovesAmongAllSixOuterTrailsAndStartsHidden()
    {
        var positions=new HashSet<int>();
        for(int seed=0;seed<512;seed++)
        {
            var map=new TrialMap(seed);
            var again=new TrialMap(seed);
            Assert.AreEqual(37,map.Rooms.Count);
            Assert.AreEqual(1,map.Rooms.Count(n=>n.Quiet && WoodsEncounter.For(n).Count==0));
            Assert.AreEqual(again.Boss,map.Boss);
            positions.Add(map.Boss);
            Assert.AreEqual(6,map.Rooms.Count(n=>n.DeadEnd && n.Kind!=RoomKind.Shop));
            Assert.IsFalse(map.OnMap(map.Boss));
            Assert.IsTrue(map.Rooms[map.Boss].DeadEnd);
            Assert.GreaterOrEqual(map.Rooms[map.Boss].Depth,11);
            Assert.AreEqual(1,map.Rooms.Count(n=>n.Kind==RoomKind.Crown));
            var squads=new HashSet<string>();
            var titles=new HashSet<string>();
            int offers=0;
            for(int i=0;i<map.Rooms.Count;i++)
            {
                var n=map.Rooms[i];
                Assert.AreEqual(n.Cell,again.Rooms[i].Cell);
                Assert.AreEqual(n.Kind,again.Rooms[i].Kind);
                if(n.Kind==RoomKind.Crown || n.Kind==RoomKind.Shop) continue;
                var encounter=WoodsEncounter.For(n);
                Assert.IsTrue(titles.Add(encounter.Title),$"seed {seed} room {i}: {encounter.Title}");
                Assert.IsTrue(squads.Add(string.Join(",",encounter.Pack)),$"seed {seed} room {i}: {encounter.Title}");
                if(encounter.Offer) offers++;
                int first=encounter.WaveBreak==0?encounter.Count:encounter.WaveBreak;
                Assert.LessOrEqual(first,7);
                Assert.LessOrEqual(encounter.Count-first,7);
                if(n.Kind==RoomKind.Camp) Assert.AreEqual(6,encounter.Count);
                if(n.Kind==RoomKind.Vanguard) Assert.AreEqual(8,encounter.Count);
                if(n.Kind==RoomKind.Elite && n.DeadEnd) Assert.AreEqual(7,encounter.Count);
            }
            Assert.AreEqual(6,offers);
        }
        Assert.AreEqual(6,positions.Count);
    }

    [Test]
    public void OnePlayerOnlyBoxPerCombatRoomRollsOneDeterministicPursuit()
    {
        int trapped=0,eligible=0;
        var sizes=new HashSet<int>();
        for(int seed=0;seed<64;seed++)
        {
            var map=new TrialMap(seed);
            for(int i=0;i<map.Rooms.Count;i++)
            {
                var room=map.Rooms[i];
                var field=new CampField(seed,room.Kind,i);
                var box=field.GrowthBox;
                if(room.Kind is RoomKind.Shop or RoomKind.Crown or RoomKind.Glade)
                {
                    Assert.IsNull(box);
                    Assert.Zero(field.PursuitSize);
                    continue;
                }
                Assert.AreEqual(1,field.Props.Count(p=>p.Kind==CampKind.CacheBox));
                Assert.AreEqual(WoodsPursuit.Roll(seed,i),field.PursuitSize);
                eligible++;
                if(field.PursuitSize>0)
                {
                    trapped++;
                    sizes.Add(field.PursuitSize);
                    Assert.That(field.PursuitSize,Is.InRange(15,20));
                }
                int drops=0;
                field.WoodHit+=(p,_)=>{ if(p==box && p.Broken) drops++; };
                var from=box.Center-Vector2.up;
                field.Strike(from,Vector2.up,1.5f,1.25f,true,999,3);
                Assert.IsFalse(box.Broken);
                field.Strike(from,Vector2.up,1.5f,1.25f,true,10,1,true,Vector2.up);
                field.Strike(from,Vector2.up,1.5f,1.25f,true,10,1,true);
                Assert.IsTrue(box.Broken);
                Assert.AreEqual(1,drops);
                Assert.IsTrue(field.Stand(box.Center));
            }
        }
        Assert.AreEqual(6,sizes.Count);
        Assert.That((float)trapped/eligible,Is.InRange(.36f,.44f));
    }

    [Test]
    public void PursuersEnterFromOneSideEvenWhenTheHeroRunsIntoTheMarker()
    {
        var occupied=new Vector2[ZoneRules.MaxAlive];
        for(int seed=0;seed<12;seed++)
        {
            var map=new TrialMap(seed);
            for(int i=0;i<map.Rooms.Count;i++)
            {
                var room=map.Rooms[i];
                var field=new CampField(seed,room.Kind,i);
                if(field.PursuitSize==0) continue;
                for(int side=-1;side<=1;side+=2)
                {
                    var feet=new Vector2(side*8f,0);
                    var chase=new WoodsPursuit(field.PursuitSize,feet);
                    Assert.IsTrue(field.Stand(chase.Anchor));
                    Assert.IsFalse(chase.CanJoin(ZoneRules.MaxAlive));
                    feet=chase.Anchor;
                    for(int j=0;j<10;j++)
                    {
                        Assert.IsTrue(chase.TrySlot(field,feet,occupied,j,out var p));
                        Assert.Less(p.x*side,0);
                        Assert.IsTrue(field.Stand(p,.55f));
                        Assert.GreaterOrEqual((p-feet).sqrMagnitude,14.44f);
                        for(int k=0;k<j;k++) Assert.GreaterOrEqual((p-occupied[k]).sqrMagnitude,1.69f);
                        occupied[j]=p;
                    }
                }
            }
        }
    }

    [Test]
    public void UnbuffedCommonTargetsFallOnSecondOrThirdCut()
    {
        for(int depth=0;depth<16;depth++)
        foreach(var role in new[]{PackRole.Hunter,PackRole.Flanker,PackRole.Archer,PackRole.Brute})
        {
            float hp=WoodsEncounter.Health(role,depth);
            Assert.Greater(hp,26);
            Assert.LessOrEqual(hp,96.72f);
        }
    }
}
