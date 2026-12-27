using System.Collections.Generic;
using DongHwa.Zone;
using NUnit.Framework;
using UnityEngine;

public class WoodTerrainTests
{
    [Test]
    public void WoodsAtlasHasAllGroundsAndLandmarksAtNativeScale()
    {
        var terrain=Resources.Load<Texture2D>("WoodlandGrounds");
        var props=Resources.Load<Texture2D>("WoodlandObjects");
        Assert.IsNotNull(terrain);
        Assert.IsNotNull(props);
        Assert.AreEqual(1088*3,terrain.width);
        Assert.AreEqual(704*2,terrain.height);
        Assert.AreEqual(192*4,props.width);
        Assert.AreEqual(192*3,props.height);
        Assert.AreEqual(FilterMode.Point,terrain.filterMode);
        Assert.AreEqual(FilterMode.Point,props.filterMode);
        Assert.IsNotNull(Resources.Load<Sprite>("CampGround"));
    }

    [Test]
    public void EveryEntryConnectsToAnOpenCentreAndARevisitKeepsItsLayout()
    {
        for(int seed=0;seed<24;seed++)
        {
            int world=174819*seed-107;
            var map=new TrialMap(world);
            var distinct=new HashSet<(Vector2,Vector2,Vector2)>();
            for(int i=0;i<map.Rooms.Count;i++)
            {
                var room=map.Rooms[i];
                var field=new CampField(world,room.Kind,i);
                var next=new CampField(world,room.Kind,i);
                Assert.IsTrue(field.Woods);
                Assert.AreEqual(i==map.Boss,field.Royal);
                if(field.Royal)
                    Assert.IsEmpty(field.Props);
                else
                {
                    Assert.IsNotEmpty(field.Props);
                    var layout=(field.Props[0].Center,field.Props[1].Center,field.Props[2].Center);
                    Assert.IsTrue(distinct.Add(layout),$"duplicate room {seed}/{i}");
                }
                Assert.AreEqual(field.Props.Count,next.Props.Count);
                for(int p=0;p<field.Props.Count;p++)
                {
                    var prop=field.Props[p];
                    Assert.AreEqual(prop.Center,next.Props[p].Center);
                    Assert.AreEqual(prop.Kind,next.Props[p].Kind);
                    var corner=new Vector2(Mathf.Abs(prop.Center.x),Mathf.Abs(prop.Center.y))-prop.Size*.5f;
                    Assert.Greater(corner.magnitude,2.5f);
                    Assert.Greater(corner.x,.85f);
                    Assert.Greater(corner.y,.85f);
                    Assert.IsFalse(field.Stand(prop.Center));
                    Assert.IsFalse(field.Clear(Vector2.zero,prop.Center));
                    for(int j=0;j<p;j++)
                    {
                        var other=field.Props[j];
                        var d=other.Center-prop.Center;
                        var sum=(other.Size+prop.Size)*.5f;
                        float gap=Mathf.Max(Mathf.Abs(d.x)-sum.x,Mathf.Abs(d.y)-sum.y);
                        Assert.Greater(gap,.85f,$"A narrow trap in {room.Kind} between {other.Kind} and {prop.Kind}");
                    }
                }
                for(int side=0;side<4;side++)
                {
                    var edge=(Vector2)TrialMap.Axis[side]*(side%2==0?6.55f:13);
                    var start=(Vector2)TrialMap.Axis[side]*(side%2==0?5.2f:11.4f);
                    Assert.IsTrue(field.Stand(edge,.55f));
                    Assert.IsTrue(field.Stand(start,.55f));
                    Assert.IsTrue(field.Clear(Vector2.zero,edge));
                    Assert.Less(Vector2.Distance(field.Slide(edge,-edge),Vector2.zero),.001f);
                }
            }
        }
    }

    [Test]
    public void AChargeLaneGrazingTheWallStillRequiresFootClearanceToWalk()
    {
        var arena=new CampField(349531,RoomKind.Armor,18);
        var wall=arena.Props[0];
        var edge=wall.Center+Vector2.up*(wall.Size.y*.5f+.2995f);
        var from=edge-Vector2.right*(wall.Size.x*.5f+.58f);
        var to=edge+Vector2.right*(wall.Size.x*.5f+.58f);
        Assert.IsTrue(arena.Clear(from,to));
        Assert.IsTrue(arena.Stand(from,.3f));
        Assert.IsTrue(arena.Stand(to,.3f));
        for(int i=0;i<80 && Vector2.Distance(from,to)>.13f;i++)
            from=arena.Slide(from,arena.Route(from,to)*.1f);
        Assert.Less(Vector2.Distance(from,to),.13f);
    }

    [Test]
    public void IndependentWoodsDoNotShareDestructionWithEachOtherOrTheCamp()
    {
        var woods=new CampField(189,RoomKind.Fork,2);
        var untouched=new CampField(189,RoomKind.Fork,2);
        var rail=woods.Props[0];
        Assert.IsTrue(rail.Fragile);
        woods.Strike(Vector2.zero,rail.Center.normalized,12,2,true,120,3);
        Assert.IsTrue(rail.Broken);
        Assert.IsFalse(untouched.Props[0].Broken);
        var camp=new CampField();
        Assert.IsFalse(camp.Woods);
        Assert.IsFalse(camp.Royal);
        Assert.IsFalse(camp.Clear(new Vector2(4,-4),new Vector2(4,0)));
    }
}
