using DongHwa.Zone;
using NUnit.Framework;
using UnityEngine;

public class CampFieldTests
{
    [Test]
    public void CartStopsRollAndLineOfSightButDoesNotTrapPursuit()
    {
        var arena=new CampField();
        Vector2 from=new(-8,1),to=new(-2,1);
        Assert.IsFalse(arena.Clear(from,to));
        var landing=arena.Slide(from,to-from);
        Assert.Less(landing.x,-6.57f);
        Assert.IsTrue(arena.Stand(landing,.3f));
        for(int i=0;i<160 && Vector2.Distance(from,to)>.15f;i++)
        {
            var old=from;
            from=arena.Slide(old,arena.Route(old,to)*.105f);
            Assert.IsTrue(arena.Stand(from,.3f));
            Assert.IsTrue(arena.Clear(old,from));
        }
        Assert.Less(Vector2.Distance(from,to),.15f);
    }

    [Test]
    public void FenceBreakOpensTheSameLaneForShotsAndMovement()
    {
        var arena=new CampField();
        Vector2 from=new(4,-4),to=new(4,0);
        Assert.IsFalse(arena.Clear(from,to));
        arena.Strike(from,Vector2.up,3.2f,1.7f,true,16,1);
        Assert.IsFalse(arena.Clear(from,to));
        arena.Strike(from,Vector2.up,3.2f,1.7f,true,16,1);
        Assert.IsTrue(arena.Clear(from,to));
        Assert.Greater(Vector2.Dot(Vector2.up,arena.Route(from,to)),.999f);
        Assert.Less(Vector2.Distance(to,arena.Slide(from,to-from)),.01f);
        Assert.IsFalse(new CampField().Clear(from,to));
    }
}
