using System;
using DongHwa.Zone;
using NUnit.Framework;
using UnityEngine;

public sealed class GloamReachTests
{
    [Test]
    public void EveryEntranceAcceptsAFighterAndHasAPathHome()
    {
        var reached=new int[Enum.GetValues(typeof(Reach)).Length];
        for(int seed=0;seed<64;seed++)
        {
            var map=new TrialMap(seed);
            for(int i=0;i<map.Rooms.Count;i++)
            {
                var room=map.Rooms[i];
                var field=new CampField(seed,room.Kind,i);
                field.PrepareHunt(room);
                if(field.Terrain==Reach.Clearing)continue;
                reached[(int)field.Terrain]++;
                var tag=$"seed={seed} room={i} {field.Terrain} {room.Kind}";
                for(int door=0;door<4;door++)
                {
                    Vector2 gate=field.Exits[door];
                    Vector2 spawn=gate-(Vector2)TrialMap.Axis[door]*1.6f;
                    Assert.IsTrue(field.Stand(gate,.55f) && field.Stand(spawn,.55f),tag+" "+door);
                    if(seed>=8)continue;
                    var target=field.Exits[(door+1)%4];
                    var at=spawn;
                    for(int n=0;n<360 && Vector2.Distance(at,target)>.38f;n++)
                        at=field.Slide(at,field.Route(at,target)*.16f);
                    Assert.Less(Vector2.Distance(at,target),.4f,tag+" "+door+" at "+at);
                }
                if(field.Terrain!=Reach.Ford)continue;
                foreach(float y in new[]{8.4f,0,-8.1f})
                    Assert.IsTrue(field.Stand(new Vector2(0,y),.72f),tag);
                Assert.IsFalse(field.Stand(new Vector2(0,4)),tag);
                Assert.IsFalse(field.DirectApproach(new Vector2(-3,4),new Vector2(3,4)),tag);
                Assert.IsTrue(field.DirectApproach(new Vector2(-3,0),new Vector2(3,0)),tag);
                Assert.IsTrue(field.Clear(new Vector2(-3,4),new Vector2(3,4)),tag);
                Assert.Less(field.Slide(new Vector2(-3,4),Vector2.right*6).x,-2,tag);
            }
        }
        for(int i=1;i<reached.Length;i++)Assert.Greater(reached[i],0);
    }

    [Test]
    public void TheTwoRiverLinksAreDistinctWalkableFordsWithNoDeadEnd()
    {
        for(int seed=0;seed<256;seed++)
        {
            var map=new TrialMap(seed);
            int east=0,west=0;
            for(int i=0;i<map.Rooms.Count;i++)
            {
                var room=map.Rooms[i];
                if(room.Kind!=RoomKind.Ambush)continue;
                string name=WoodsEncounter.For(room).Title;
                bool bridge=name=="이끼 다리",stones=name=="검은 징검돌";
                var field=new CampField(seed,room.Kind,i);
                field.PrepareHunt(room);
                Assert.AreEqual(bridge||stones,field.Terrain==Reach.Ford,name);
                if(!bridge && !stones)continue;
                if(bridge)east++;
                if(stones)west++;
                Assert.IsTrue(room.Doors[0]>=0 && room.Doors[2]>=0);
                Assert.IsFalse(room.FinalApproach || room.DeadEnd);
                Assert.IsTrue(field.Stand(Vector2.zero,.55f));
            }
            Assert.AreEqual(1,east);
            Assert.AreEqual(1,west);
        }
    }

    [Test]
    public void AllEngravingsHaveEightAnglesAndTwoCostumes()
    {
        for(int id=0;id<12;id++)
        {
            string file="Gloam/Stroke"+id;
            var data=Resources.Load<TextAsset>(file+"Layout").bytes;
            int start=BitConverter.ToInt32(data,0),count=BitConverter.ToInt32(data,4);
            Assert.That(count,Is.GreaterThan(1));
            Assert.LessOrEqual(start+count,96);
            int trace=8+16*count*8;
            Assert.AreEqual(trace+8*96*8,data.Length);
            for(int row=0;row<16;row++)
            {
                var sheet=Resources.Load<Texture2D>(file+(row<8?"":"Down"));
                Assert.AreEqual(FilterMode.Point,sheet.filterMode,file);
                for(int f=0;f<count;f++)
                {
                    int offset=8+(row*count+f)*8;
                    int w=data[offset+4],h=data[offset+5];
                    Assert.Greater(w*h,0);
                    Assert.LessOrEqual(BitConverter.ToUInt16(data,offset)+w,sheet.width,file);
                    Assert.LessOrEqual(BitConverter.ToUInt16(data,offset+2)+h,sheet.height,file);
                }
            }
        }
    }
}
