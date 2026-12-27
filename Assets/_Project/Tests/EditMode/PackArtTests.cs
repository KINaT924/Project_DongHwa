using System.IO;
using NUnit.Framework;
using UnityEngine;

public class PackArtTests
{
    // Read the source PNG without changing the runtime texture's import settings.
    static Texture2D Read(string name)
    {
        var texture = new Texture2D(2,2);
        var path = UnityEditor.AssetDatabase.GetAssetPath(Resources.Load<Texture2D>(name));
        Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(path)));
        return texture;
    }

    static int VisibleHeight(Texture2D sheet,int width,int height,int row,int column,int columns=1)
    {
        var pixels=sheet.GetPixels(column*width,sheet.height-(row+1)*height,width*columns,height);
        int bottom=height,top=-1;
        for(int i=0;i<pixels.Length;i++)
        {
            if(pixels[i].a<.25f) continue;
            int y=i/(width*columns);
            bottom=Mathf.Min(bottom,y);
            top=Mathf.Max(top,y);
        }
        return top-bottom+1;
    }

    [Test]
    public void NorthKingIsTwiceTheHeroAndStoryPosesStayUpright()
    {
        var hero=Read("HeroStride");
        var pack=Read("Werewolves");
        try
        {
            float player=VisibleHeight(hero,76,76,8,12,2)*1.3f/55.466667f;
            float king=VisibleHeight(pack,96,112,9,0)/32f;
            Assert.AreEqual(player*2,king,.001f);
            // Columns 14 and 15 are the fall. The call and three spear poses follow them.
            for(int row=0;row<10;row++)
            for(int frame=16;frame<20;frame++)
                Assert.Greater(VisibleHeight(pack,96,112,row,frame),60,$"row {row} frame {frame}");
        }
        finally
        {
            Object.DestroyImmediate(hero);
            Object.DestroyImmediate(pack);
        }
    }
}
