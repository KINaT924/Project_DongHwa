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
            for (int i=0;i<32;i++)
            {
                var look=(Vector2)(Quaternion.Euler(0,0,i*11.25f)*Vector3.right);
                gait.Reset(look);
                gait.Draw(look,Vector2.zero,1f/60);
                Assert.AreEqual(i,gait.Row);
                Assert.AreEqual((31-i)*76,body.sprite.rect.y);
                Assert.AreEqual(12*76,body.sprite.rect.x);
                Assert.AreEqual(2,go.transform.childCount);
                foreach (Transform leg in go.transform)
                {
                    var boot=leg.GetComponent<SpriteRenderer>();
                    Assert.AreEqual(body.sprite.rect.y,boot.sprite.rect.y);
                    Assert.AreEqual(13*76,boot.sprite.rect.x);
                }
                gait.Draw(look,Vector2.Perpendicular(look)*.15f,.04f);
                Assert.Less(body.sprite.rect.x,12*76);
                Assert.AreEqual(i,gait.Row);
            }
        }
        finally { gait.Dispose(); Object.Destroy(go); }
    }

    [UnityTest]
    public IEnumerator FirstRoomCommanderCallsExistingWolvesAndReleasesThem()
    {
        float scale=Time.timeScale, dt=Time.captureDeltaTime;
        try
        {
            Time.timeScale=4;
            Time.captureDeltaTime=1f/60;
            yield return SceneManager.LoadSceneAsync("Run");
            yield return null;
            var hero=Object.FindFirstObjectByType<Player>();
            var zone=Object.FindFirstObjectByType<ZoneRun>();
            hero.transform.position=ForestMap.Door;
            float deadline=Time.time+30;
            do { yield return null; } while((hero.InForest || zone.InCottage) && Time.time<deadline);
            while(Enemy.Alive.Count<4 && Time.time<deadline)
            {
                foreach(var member in Enemy.Alive) member.enabled=false;
                yield return null;
            }
            Assert.AreEqual(4,Enemy.Alive.Count);
            var chief=Enemy.Alive[0];
            Assert.AreEqual(PackRank.Commander,chief.Rank);
            hero.transform.position=new Vector3(0,-4);
            for(int i=0;i<4;i++)
            {
                var unit=Enemy.Alive[i];
                unit.transform.position=i==0 ? new Vector3(0,2) : new Vector3((i-2)*3,3.5f);
                unit.enabled=true;
            }
            yield return null;
            yield return null;
            Assert.IsTrue(chief.Calling);
            var wolf=Enemy.Alive[1];
            Assert.IsTrue(wolf.FollowingOrder);
            float distance=Vector2.Distance(chief.transform.position,wolf.transform.position);
            yield return new WaitForSeconds(.34f);
            Assert.Less(Vector2.Distance(chief.transform.position,wolf.transform.position),distance);
            Assert.AreEqual(4,Enemy.Alive.Count);
            yield return new WaitForSeconds(.45f);
            Assert.IsFalse(chief.Calling);
            Assert.IsTrue(wolf.FollowingOrder);
            float gap=Vector2.Distance(hero.transform.position,wolf.transform.position);
            yield return new WaitForSeconds(.2f);
            Assert.Less(Vector2.Distance(hero.transform.position,wolf.transform.position),gap);
            chief.TakeHit(999,Vector2.zero);
            Assert.IsFalse(wolf.FollowingOrder);
            Assert.AreEqual(3,Enemy.Alive.Count);
        }
        finally { Time.timeScale=scale; Time.captureDeltaTime=dt; }
    }
}
