using DongHwa.Zone;
using NUnit.Framework;
using UnityEngine;
using static System.BitConverter;

public class BrambleArtTests
{
    [Test]
    public void EveryPackHasFourCompleteActionRows()
    {
        foreach(string skin in new[]{"Gaunt","Silken","Ironjaw","Cervine","Hornwarden","Peltbow"})
        {
            string path="Bramble"+skin;
            var tex=Resources.Load<Texture2D>(path);
            byte[] data=Resources.Load<TextAsset>(path).bytes;
            Assert.AreEqual(128,data.Length);
            Assert.AreEqual(FilterMode.Point,tex.filterMode);
            for(int n=0;n<16;n++)
            {
                int i=n*8;
                int width=ToUInt16(data,i+4),height=ToUInt16(data,i+6);
                Assert.Greater(width,40,path);
                Assert.Greater(height,40,path);
                Assert.LessOrEqual(width+ToUInt16(data,i),tex.width,path);
                Assert.LessOrEqual(height+ToUInt16(data,i+2),tex.height,path);
            }
        }
    }

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(2)]
    public void SteelFollowsBothHoodsAndAllFourSeals(int style)
    {
        for(int level=style==2?0:1;level<=2;level++)
        for(int hood=0;hood<2;hood++)
        {
            string path=$"BrambleSteel/Edge{style}{level}{hood}";
            var tex=Resources.Load<Texture2D>(path);
            var data=Resources.Load<TextAsset>(path).bytes;
            Assert.AreEqual(FilterMode.Point,tex.filterMode);
            int cursor=level==0?104:104+96*8;
            for(int seal=0;level>0 && seal<4;seal++)
            {
                var original=Resources.Load<TextAsset>("Gloam/Stroke"+(style*4+seal)+"Layout").bytes;
                Assert.AreEqual(cursor,ToInt32(data,seal*12));
                Assert.AreEqual(ToInt32(original,0),ToInt32(data,seal*12+4));
                Assert.AreEqual(ToInt32(original,4),ToInt32(data,seal*12+8));
                cursor+=8*ToInt32(original,4);
            }
            Assert.AreEqual(48+10*cursor,data.Length);
            for(int n=0;n<cursor;n++)
            {
                int p=48+n*10,w=data[p+4],h=data[p+5];
                if(w==0 || h==0 || ToUInt16(data,p)+w>tex.width || ToUInt16(data,p+2)+h>tex.height)
                    Assert.Fail(path+" crop "+n);
                if(n<104 && (w*h<35 || Mathf.Abs(ToInt16(data,p+6))>76 || Mathf.Abs(ToInt16(data,p+8))>90))
                    Assert.Fail(path+" carry "+n);
            }
        }
    }

    [Test]
    public void PaintedCrossingsAndBuildingApproachesAreTraversable()
    {
        for(int seed=0;seed<128;seed++)
        {
            var map=new TrialMap(seed);
            for(int room=0;room<map.Rooms.Count;room++)
            {
                var n=map.Rooms[room];
                if(n.Site is ForestSite.None or ForestSite.Forge)continue;
                var f=new CampField(seed,n.Kind,room);
                f.PrepareHunt(n);
                Assert.IsTrue(f.Stand(f.SitePoint,.6f));
                if(n.Site==ForestSite.Cottage)Assert.AreEqual(Reach.Garden,f.Terrain);
                if(n.Site==ForestSite.Abattoir)Assert.AreEqual(Reach.Abbey,f.Terrain);
                if(n.Site!=ForestSite.Churchyard)continue;
                Assert.AreEqual(Reach.Ford,f.Terrain);
                foreach(float y in new[]{-8.65f,.24f,9.25f})
                {
                    var a=new Vector2(-2.5f,y);
                    var b=f.Slide(a,Vector2.right*5);
                    Assert.That(b.x,Is.EqualTo(2.5f).Within(.01f));
                }
                Assert.IsFalse(f.Stand(new Vector2(0,5)));
            }
        }
    }
}
