using System;
using System.Collections.Generic;
using System.Linq;
using DongHwa.Zone;
using NUnit.Framework;
using UnityEngine;

public sealed class VesperSiteTests
{
    [Test]
    public void EverySeedOffersTwoReachableSmithsAndThreeSeparateStories()
    {
        var near=new HashSet<int>();
        var far=new HashSet<int>();
        for(int seed=-256;seed<256;seed++)
        {
            var map=new TrialMap(seed);
            int[] counts=new int[5];
            int early=0,late=0;
            for(int i=0;i<map.Rooms.Count;i++)
            {
                var n=map.Rooms[i];
                if(n.Site==ForestSite.None)continue;
                string tag=$"seed {seed} room {i} {n.Site}";
                counts[(int)n.Site]++;
                Assert.IsFalse(n.SiteFound || n.SiteUsed || i==map.Boss || n.Quiet,tag);
                var field=new CampField(seed,n.Kind,i);
                field.PrepareHunt(n);
                field.PrepareHunt(n);
                Assert.IsTrue(field.Stand(field.SitePoint),tag);
                Assert.AreEqual(1,field.Props.Count(p=>p.Kind==CampKind.Landmark),tag);
                Assert.IsTrue(field.Clear(field.SitePoint-Vector2.up,field.SitePoint),tag);
                if(n.Site!=ForestSite.Forge)continue;
                if(n.Depth<8){early++;near.Add(i);Assert.AreEqual(0,field.Smith);}
                else {late++;far.Add(i);Assert.AreEqual(1,field.Smith);}
            }
            CollectionAssert.AreEqual(new[]{0,2,1,1,1},counts);
            Assert.AreEqual(1,early);
            Assert.AreEqual(1,late);
        }
        Assert.GreaterOrEqual(near.Count,3);
        Assert.GreaterOrEqual(far.Count,2);
    }

    [Test]
    public void AReopenedHandStaysFixedAndNeverDuplicatesAnotherSmith()
    {
        for(int blade=0;blade<3;blade++)
        {
            var seen=new HashSet<Temper>();
            for(int seed=0;seed<256;seed++)
            {
                var hand=new HashSet<Temper>();
                var rewards=new WoodsRewards(seed);
                for(int smith=1;smith>=0;smith--)
                for(int side=0;side<2;side++)
                {
                    var art=rewards.Offer(blade,smith,side);
                    Assert.AreEqual(blade,(int)art/4);
                    Assert.IsTrue(hand.Add(art));
                    Assert.AreEqual(art,ForgeArts.Offer(seed,blade,smith,side));
                    Assert.IsNotEmpty(ForgeArts.Effect(art));
                    Assert.IsNotEmpty(ForgeArts.Name(art));
                    if(smith==0 && side==0)seen.Add(art);
                }
            }
            Assert.AreEqual(4,seen.Count);
        }
        Assert.Throws<ArgumentOutOfRangeException>(()=>ForgeArts.Offer(42,3,0,1));
    }

    [Test]
    public void FourRelicFamiliesExplainAllThreeWeapons()
    {
        int[] sizes=new int[4];
        foreach(RelicId item in Enum.GetValues(typeof(RelicId)))
        {
            sizes[ForgeArts.Family(item)]++;
            Assert.AreEqual(3,Enumerable.Range(0,3).Select(blade=>ForgeArts.Tie(item,blade)).Distinct().Count());
        }
        CollectionAssert.AreEqual(new[]{4,4,4,4},sizes);
    }

    [Test]
    public void LandmarksAndTemperingArtArePackaged()
    {
        foreach(string art in new[]{"VesperCloth","VesperSteel","VesperSites","VesperOrchard","VesperYard","VesperHallowed","VesperTokens"})
            Assert.NotNull(Resources.Load<Texture2D>(art),art);
        foreach(string sound in new[]{"AnvilStrike","ChainDrop","ChapelBell"})
            Assert.NotNull(Resources.Load<AudioClip>("Sounds/"+sound),sound);
    }
}
