using System.Collections;
using DongHwa.Common;
using DongHwa.Zone;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class PackTests
{
    [TestCase(false)]
    [TestCase(true)]
    public void TorsoAndFeetShareHeadingAcrossAllRows(bool hood)
    {
        var go = new GameObject("Direction check");
        var body = go.AddComponent<SpriteRenderer>();
        var gait = new StrideView(body,hood);

        try
        {
            var idle=new System.Collections.Generic.HashSet<Sprite>();
            for(int i=0;i<8;i++)
            {
                var look=(Vector2)(Quaternion.Euler(0,0,i*45)*Vector3.right);
                gait.Reset(look);
                gait.Draw(look,Vector2.zero,1f/60);
                Assert.AreEqual(i,gait.Row);
                Assert.AreEqual(-1,gait.StepIndex);
                Assert.IsTrue(idle.Add(body.sprite));
                Assert.AreEqual(new Vector2(152,152),body.sprite.rect.size);
                Assert.AreEqual(0,go.transform.childCount);
                var steps=new System.Collections.Generic.HashSet<Sprite>();
                for(int j=0;j<12;j++)
                {
                    gait.Draw(look,Vector2.Perpendicular(look)*(.10833f),1f/60);
                    Assert.AreEqual(i,gait.Row);
                    Assert.IsTrue(steps.Add(body.sprite));
                    Assert.AreEqual(new Vector2(152,152),body.sprite.rect.size);
                }
            }
        }
        finally { gait.Dispose(); Object.Destroy(go); }
    }
}
