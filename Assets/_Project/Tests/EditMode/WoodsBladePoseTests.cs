using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class WoodsBladePoseTests
{
    [Test]
    public void BakedBladeFitsBothCostumesAndCarriesBetweenCuts()
    {
        const int stride=8, rows=8, poses=96, firstHood=rows*117;
        var marks=Resources.Load<TextAsset>("CrimsonTips");
        var table=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Art/Flash/CombatFrames.bytes");
        Assert.IsNotNull(marks);
        Assert.IsNotNull(table);
        byte[] trace=marks.bytes, layout=table.bytes;
        Assert.AreEqual(rows*poses*stride,trace.Length);
        Assert.AreEqual((firstHood+rows*poses*2)*stride,layout.Length);

        int Read(int i) => (short)(trace[i] | trace[i+1]<<8);
        for (int row=0;row<rows;row++)
        {
            int start=row*poses*stride;
            // The first two follow-ups may start early when the button
            // is held. Their new windup begins at the current grip and tip.
            foreach (var pair in new[] { (16,20), (38,42), (0,69), (0,78), (0,95) })
                for (int i=0;i<stride;i++)
                    Assert.AreEqual(trace[start+pair.Item1*stride+i],trace[start+pair.Item2*stride+i],
                        $"Direction {row}, transition {pair}");
            for (int frame=0;frame<poses;frame++)
            {
                int offset=start+frame*stride;
                Vector2 hand=new(Read(offset), Read(offset+2));
                Vector2 tip=new(Read(offset+4), Read(offset+6));
                Assert.Greater((tip-hand).sqrMagnitude,40*40,$"Missing blade {row}/{frame}");
                for (int hood=0;hood<2;hood++)
                {
                    int cell=(firstHood+hood*rows*poses)*stride+offset;
                    int width=layout[cell+4], height=layout[cell+5];
                    int px=layout[cell+6], py=height-layout[cell+7];
                    for (int k=0;k<8;k+=4)
                    {
                        int x=px+Read(offset+k), y=py+Read(offset+k+2);
                        Assert.IsTrue(x>=0 && x<width && y>=0 && y<height,
                            $"Blade outside sprite, direction {row}, frame {frame}, hood {hood}");
                    }
                }
            }
        }
    }
}
