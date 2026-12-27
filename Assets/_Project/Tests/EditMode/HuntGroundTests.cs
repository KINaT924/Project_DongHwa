using System.Linq;
using DongHwa.Zone;
using NUnit.Framework;
using UnityEngine;

public class HuntGroundTests
{
    [Test]
    public void RegionsAndThreatsUseGroundDistanceAndNeverRevealTheKing()
    {
        var ends=new System.Collections.Generic.HashSet<Vector2Int>();
        for(int seed=0;seed<256;seed++)
        {
            var map=new TrialMap(seed);
            var boss=map.Rooms[map.Boss];
            Assert.IsTrue(boss.DeadEnd);
            Assert.AreEqual(Woodland.Heart,boss.Region);
            Assert.IsFalse(map.OnMap(map.Boss));
            Assert.IsNull(CampField.Omen(boss));
            ends.Add(boss.Cell);
            for(int i=0;i<map.Rooms.Count;i++)
            {
                var room=map.Rooms[i];
                var field=new CampField(seed,room.Kind,i);
                field.PrepareHunt(room);
                Assert.AreEqual(room.Region,field.Region);
                if(i!=0)Assert.AreEqual(room.Depth-1,room.Doors.Where(x=>x>=0).Min(x=>map.Rooms[x].Depth));
                if(field.Objective!=null)
                {
                    var site=field.Objective;
                    Assert.IsTrue(field.Stand(site.Center,.52f));
                    Assert.IsFalse(field.Royal);
                    Assert.IsTrue(field.Nesting || field.Rallying);
                    Assert.IsTrue(field.GrowthBox==null || Vector2.Distance(site.Center,field.GrowthBox.Center)>1);
                }
                if(field.Snares.Length>0)
                {
                    Assert.Greater(Vector2.Distance(field.Snares[0],field.Snares[1]),1.45f);
                    foreach(var trap in field.Snares)Assert.IsTrue(field.Stand(trap,.48f));
                }
            }
        }
        Assert.GreaterOrEqual(ends.Count,6);
    }

    [TestCase(RoomKind.Camp)]
    [TestCase(RoomKind.Patrol)]
    public void OnlyPlayerBreaksObjectiveAndRevisitingDoesNotResetIt(RoomKind kind)
    {
        var map=new TrialMap(777);
        var n=map.Rooms.First(a=>a.Kind==kind);
        var field=new CampField(777,kind,14);
        field.PrepareHunt(n);
        var point=field.Objective.Center;
        int times=0;
        field.WoodHit+=(prop,_)=>{if(prop==field.Objective && prop.Broken)times++;};
        field.Strike(point-Vector2.up*.48f,Vector2.up,1,90,false,110,3);
        Assert.AreEqual(0,times);
        field.Strike(point-Vector2.up*.48f,Vector2.up,1,90,false,110,3,true);
        field.PrepareHunt(n);
        field.Strike(point-Vector2.up*.48f,Vector2.up,1,90,false,110,3,true);
        Assert.AreEqual(1,times);
        Assert.IsFalse(field.Rallying || field.Nesting);
    }

    [Test]
    public void AllPackSheetsHavePointFilteringAndAlpha()
    {
        foreach(string name in new[]{"Gaunt","Cervine","Ironjaw","Silken","Peltbow","Hornwarden","HuntSigns"})
        {
            var sheet=Resources.Load<Texture2D>(name);
            Assert.IsNotNull(sheet,name);
            Assert.AreEqual(FilterMode.Point,sheet.filterMode,name);
            Assert.AreEqual(sheet.width,sheet.height);
            Assert.AreEqual(1,sheet.mipmapCount);
            Assert.IsTrue(UnityEngine.Experimental.Rendering.GraphicsFormatUtility.HasAlphaChannel(sheet.graphicsFormat));
        }
    }
}
