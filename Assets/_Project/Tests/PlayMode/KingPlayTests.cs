using System.Collections;
using DongHwa.Zone;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class KingPlayTests
{
    InputSettings previous, settings;
    Gamepad pad;
    float delta;
    Player player;
    Enemy king;
    SpriteRenderer warning, point;
    Vector3 pivot;

    [UnitySetUp]
    public IEnumerator EnterCottage()
    {
        previous = InputSystem.settings;
        settings = Object.Instantiate(previous);
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        InputSystem.settings = settings;
        pad = InputSystem.AddDevice<Gamepad>();
        delta = Time.captureDeltaTime;
        Time.captureDeltaTime = 1f/60;
        yield return SceneManager.LoadSceneAsync("Run");
        yield return null;
        yield return CottageFixture.Equip();

        // The cottage has no spawner. Use its actual player, input map and loaded boss prefab.
        player = Object.FindFirstObjectByType<Player>();
        Assert.IsTrue(Object.FindFirstObjectByType<ZoneRun>().InCottage);
        Assert.IsTrue(player.Transformed);
        var prefab = System.Array.Find(Resources.FindObjectsOfTypeAll<Enemy>(),
            e => !e.gameObject.scene.IsValid() && e.gameObject.name == "Boss");
        Assert.IsNotNull(prefab);
        pivot = player.transform.position + Vector3.right*3.8f;
        king = Object.Instantiate(prefab,pivot,Quaternion.identity);
        king.WalkBounds = player.WalkBounds;
        king.Init(player,1200,18);
        king.SetKing(_ => null);
        Assert.IsTrue(king.King);
        Assert.AreEqual("King",king.transform.Find("Body").GetComponent<SpriteRenderer>().sprite.texture.name);
        AimRight();
        yield return WaitForWindup();
        warning = GameObject.Find("King's reach").GetComponent<SpriteRenderer>();
        point = warning.transform.Find("Spear contact").GetComponent<SpriteRenderer>();
    }

    [TearDown]
    public void Restore()
    {
        if (king)
        {
            Enemy.Alive.Remove(king);
            Object.Destroy(king.gameObject);
        }
        Time.captureDeltaTime = delta;
        InputSystem.RemoveDevice(pad);
        InputSystem.settings = previous;
        Object.Destroy(settings);
    }

    void AimRight() => InputSystem.QueueStateEvent(pad,new GamepadState { rightStick = Vector2.right });

    IEnumerator WaitForWindup()
    {
        for (int i=0;i<135 && !king.WindingUp;i++) yield return null;
        Assert.IsTrue(king.WindingUp);
        yield return null; // allow the matching LateUpdate to draw the ground warning
    }

    IEnumerator WaitForStrike()
    {
        for (int i=0;i<85 && !king.Leaping;i++) yield return null;
        Assert.IsTrue(king.Leaping);
    }

    [UnityTest]
    public IEnumerator Thrust_WarnsBeforeDamageAndHitsOnceAcrossSlowFrames()
    {
        Assert.IsTrue(warning.enabled);
        Assert.IsFalse(point.enabled);
        Assert.AreEqual("Royal thrust",warning.sprite.name);
        Assert.AreEqual(5.5f,warning.sprite.bounds.size.x,.001f);
        Assert.AreEqual(1.2f,warning.sprite.bounds.size.y,.001f);
        Assert.AreEqual(pivot,warning.transform.position);
        Assert.Less(warning.transform.right.x,-.999f);
        Assert.AreEqual("King",king.transform.Find("Body").GetComponent<SpriteRenderer>().sprite.texture.name);
        yield return WaitForStrike();
        Assert.AreEqual(player.MaxHp,player.Hp);
        // At 12 fps the spear travels from one side of the player to the other in one tick.
        Time.captureDeltaTime = 1f/12;
        yield return new WaitForSeconds(.50f);
        Assert.IsFalse(king.Leaping);
        Assert.Less(king.transform.position.x,pivot.x-2);
        Assert.AreEqual(player.MaxHp-18,player.Hp);
        Assert.IsFalse(warning.enabled || point.enabled);
    }

    [UnityTest]
    public IEnumerator Thrust_DoesNotRetargetAfterLock()
    {
        yield return new WaitForSeconds(.66f);
        Assert.IsTrue(king.WindingUp);
        var locked = warning.transform.right;
        var start = player.transform.position;
        InputSystem.QueueStateEvent(pad,new GamepadState { leftStick=Vector2.down, rightStick=Vector2.right });
        yield return new WaitForSeconds(.21f);
        AimRight();
        Assert.Less(player.transform.position.y,start.y-.7f);
        Assert.AreEqual(Player.ActionState.Free,player.State);
        Assert.Greater(Vector3.Dot(locked,warning.transform.right),.999f);
        yield return WaitForStrike();
        yield return new WaitForSeconds(.30f);
        Assert.AreEqual(player.MaxHp,player.Hp);
        Assert.AreEqual(pivot.y,king.transform.position.y,.001f);
        Assert.Less(king.transform.position.x,pivot.x-2);
    }

    [UnityTest]
    public IEnumerator FrontParry_InterruptsTheCommittedStrikeAndAllowsCounter()
    {
        king.Stun(2);
        Assert.IsTrue(king.WindingUp);
        yield return WaitForStrike();
        var guard = new GamepadState { rightStick=Vector2.right };
        InputSystem.QueueStateEvent(pad,guard.WithButton(GamepadButton.East));
        yield return null;
        AimRight();
        for (int i=0;i<22 && !king.Staggered;i++) yield return null;
        Assert.IsTrue(king.Staggered);
        Assert.IsFalse(king.Leaping);
        Assert.IsTrue(player.CounterReady);
        Assert.AreEqual(player.MaxHp,player.Hp);
        Assert.IsFalse(warning.enabled || point.enabled);
        yield return new WaitForSeconds(.35f);
        Assert.IsTrue(king.Staggered);
        Assert.AreEqual(player.MaxHp,player.Hp);
    }

    [UnityTest]
    public IEnumerator CloseFollowUp_SweepsClockwiseAcrossThePlayerOnce()
    {
        yield return WaitForStrike();
        yield return WaitForWindup();
        Assert.AreEqual(player.MaxHp-18,player.Hp);
        Assert.AreEqual("Royal sweep",warning.sprite.name);
        yield return WaitForStrike();
        float high = -180, low = 180;
        for (int i=0;i<30 && king.Leaping;i++)
        {
            yield return null;
            if (!point.enabled) continue;
            var delta = point.transform.position-warning.transform.position;
            Assert.AreEqual(3.2f,delta.magnitude,.005f);
            float angle = Vector2.SignedAngle(warning.transform.right,delta);
            Assert.LessOrEqual(angle,low+.01f);
            high = Mathf.Max(high,angle);
            low = Mathf.Min(low,angle);
        }
        Assert.Greater(high,60);
        Assert.Less(low,-60);
        Assert.AreEqual(player.MaxHp-18-14,player.Hp);
    }

    [UnityTest]
    public IEnumerator DeathDuringWindup_CancelsDangerAndDisposesTheGroundLayer()
    {
        int kills = 0;
        king.Killed += _ => kills++;
        king.TakeHit(king.MaxHp,Vector2.left);
        king.TakeHit(1,Vector2.left);
        Assert.IsTrue(king.Dead);
        Assert.IsFalse(Enemy.Alive.Contains(king));
        Assert.AreEqual(1,kills);
        Assert.IsFalse(warning.enabled || point.enabled);
        yield return null;
        yield return null;
        Assert.IsFalse(warning);
        Assert.IsFalse(point);
        // His fallen crown remains visible during the story curtain.
        yield return new WaitForSeconds(1.8f);
        Assert.IsTrue(king);
        yield return new WaitForSeconds(2.8f);
        Assert.IsFalse(king);
        Assert.AreEqual(player.MaxHp,player.Hp);
    }
}
