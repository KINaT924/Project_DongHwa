using DongHwa.Common;
using DongHwa.Zone;
using NUnit.Framework;
using UnityEngine;

public class VelvetInkTests
{
    [TestCase("Back",1,1,100)]
    [TestCase("Faces",3,2,240)]
    [TestCase("Table",1,1,720)]
    [TestCase("Places",1,3,480)]
    [TestCase("Wilds",1,1,720)]
    [TestCase("Binding",1,1,256)]
    [TestCase("Arts",3,3,64)]
    [TestCase("Relics",4,4,96)]
    [TestCase("Goods",2,2,120)]
    [TestCase("Seals",2,2,72)]
    [TestCase("Blades",3,1,80)]
    [TestCase("Fangs",3,1,96)]
    [TestCase("Crests",1,2,100)]
    [TestCase("Pins",3,3,42)]
    public void PointSampledAtDisplaySize(string surface,int columns,int rows,int minimum)
    {
        var map=Resources.Load<Texture2D>("Velvet"+surface);
        Assert.IsNotNull(map);
        Assert.AreEqual(FilterMode.Point,map.filterMode);
        Assert.AreEqual(TextureWrapMode.Clamp,map.wrapMode);
        Assert.AreEqual(1,map.mipmapCount);
        Assert.GreaterOrEqual(Mathf.Min(map.width/columns,map.height/rows),minimum);
        if(surface is "Table" or "Wilds")Assert.GreaterOrEqual(map.width,1280);
        if(surface=="Faces") Assert.AreEqual(columns*rows,TrialDeck.Cards);
        if(surface=="Relics") Assert.AreEqual(columns*rows,Relics.Count);
    }
}
