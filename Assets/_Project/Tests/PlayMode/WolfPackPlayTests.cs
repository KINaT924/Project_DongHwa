using System.Collections;
using System.Collections.Generic;
using DongHwa.Common;
using DongHwa.Zone;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class WolfPackPlayTests
{
    const float Damage = 9;
    readonly List<Enemy> pack = new();
    readonly Sprite[] frames = new Sprite[16];
    InputSettings previous, settings;
    Gamepad pad;
    float delta;
    Player player;
    Enemy prefab;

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
        TrialJourney.Reset();
        yield return SceneManager.LoadSceneAsync("Run");
        yield return null;
        yield return CottageFixture.Equip();
        player = Object.FindFirstObjectByType<Player>();
        Assert.IsTrue(Object.FindFirstObjectByType<ZoneRun>().InCottage);
        Assert.IsTrue(player.Transformed);
        Assert.IsEmpty(Enemy.Alive);

        // Use Run's loaded wolf art and ordinary prefab without attaching the room spawner.
        prefab = System.Array.Find(Resources.FindObjectsOfTypeAll<Enemy>(),
            e => !e.gameObject.scene.IsValid() && e.gameObject.name=="Enemy");
        Assert.IsNotNull(prefab);
        var sprites = Resources.FindObjectsOfTypeAll<Sprite>();
        for (int i=0; i<frames.Length; i++)
        {
            string name = $"Wolf_{i:00}";
            frames[i] = System.Array.Find(sprites,s => s.name==name);
            Assert.IsNotNull(frames[i],name);
        }
    }

    [TearDown]
    public void Restore()
    {
        foreach (var wolf in pack)
        {
            Enemy.Alive.Remove(wolf);
            if (wolf) Object.Destroy(wolf.gameObject);
        }
        pack.Clear();
        TrialJourney.Reset();
        Time.captureDeltaTime = delta;
        InputSystem.RemoveDevice(pad);
        InputSystem.settings = previous;
        Object.Destroy(settings);
    }

    Enemy Wolf(float offset)
    {
        var wolf = Object.Instantiate(prefab,player.transform.position+Vector3.right*offset,Quaternion.identity);
        pack.Add(wolf);
        wolf.WalkBounds = player.WalkBounds;
        wolf.Init(player,30,Damage);
        wolf.SetWolf(frames,false);
        return wolf;
    }

    static bool Attacking(Enemy wolf) => wolf.WindingUp || wolf.Leaping;

    [UnityTest]
    public IEnumerator Wolves_TakeTurnsFromFirstWarningThroughLanding()
    {
        var left = Wolf(-1.65f);
        var right = Wolf(1.65f);
        bool sawLeft = false, sawRight = false;
        for (int i=0; i<150 && (!left.FinishedOpening || !right.FinishedOpening); i++)
        {
            yield return null;
            Assert.IsFalse(Attacking(left) && Attacking(right),"another wolf owns the warning or leap");
            sawLeft |= left.Leaping;
            sawRight |= right.Leaping;
        }
        Assert.IsTrue(sawLeft && sawRight);
        Assert.IsTrue(left.FinishedOpening && right.FinishedOpening);
        Assert.AreEqual(player.MaxHp-2*Damage,player.Hp);
    }

    [UnityTest]
    public IEnumerator FrontParry_GivesCounterTimeBeforeTheNearbyWolfCanWarnAgain()
    {
        var first = Wolf(1.65f);
        var aim = new GamepadState { rightStick = Vector2.right };
        InputSystem.QueueStateEvent(pad,aim);
        for (int i=0; i<12 && !first.WindingUp; i++) yield return null;
        Assert.IsTrue(first.WindingUp);
        var other = Wolf(-1.55f);
        for (int i=0; i<45 && !first.Leaping; i++) yield return null;
        Assert.IsTrue(first.Leaping);
        Assert.IsFalse(Attacking(other));

        // A real B press interrupts the leap via Player.ReceiveStrike and Enemy.Deflect.
        InputSystem.QueueStateEvent(pad,new GamepadState { rightStick = Vector2.right }
            .WithButton(GamepadButton.East));
        yield return null;
        InputSystem.QueueStateEvent(pad,aim);
        for (int i=0; i<14 && !player.CounterReady; i++) yield return null;
        Assert.IsTrue(player.CounterReady);
        Assert.IsFalse(Attacking(first));
        Assert.AreEqual(player.MaxHp,player.Hp);
        Assert.Less(Vector2.Distance(other.transform.position,player.transform.position),1.8f);
        float parried = Time.time;
        for (int i=0; i<20 && Time.time-parried<.30f; i++)
        {
            Assert.IsFalse(Attacking(other),"the second warning cut into the counter window");
            yield return null;
        }
        for (int i=0; i<16 && !other.WindingUp; i++) yield return null;
        Assert.IsTrue(other.WindingUp);
        Assert.That(Time.time-parried,Is.InRange(.30f,.55f));
        for (int i=0; i<54 && !other.FinishedOpening; i++) yield return null;
        Assert.IsTrue(other.FinishedOpening);
        Assert.AreEqual(player.MaxHp-Damage,player.Hp);
    }

    [UnityTest]
    public IEnumerator ClawReach_JustInsideThePaintedSideTakesOneHit() => SideOfLane(true);

    [UnityTest]
    public IEnumerator ClawReach_JustOutsideThePaintedSideIsSafe() => SideOfLane(false);

    IEnumerator SideOfLane(bool inside)
    {
        var wolf = Wolf(2.2f);
        for (int i=0; i<12 && !wolf.WindingUp; i++) yield return null;
        Assert.IsTrue(wolf.WindingUp);
        yield return null; // Enemy.LateUpdate publishes the committed lane.
        var lane = wolf.transform.Find("Claw reach").GetComponent<SpriteRenderer>();
        Assert.IsTrue(lane.enabled);
        Assert.Less(lane.transform.right.x,-.999f);
        float width = lane.size.y*Mathf.Abs(lane.transform.lossyScale.y);
        Assert.AreEqual(1.70f,width,.001f);
        Assert.AreEqual(player.transform.position.y,lane.transform.position.y,.001f);

        // Stand halfway down the straight section, clear of the rounded end cap.
        float lateral = inside ? width*.5f-.03f : -width*.5f-.03f;
        player.transform.position += new Vector3(1,lateral,0);
        Assert.AreEqual(player.MaxHp,player.Hp);
        for (int i=0; i<60 && !wolf.FinishedOpening; i++) yield return null;
        Assert.IsTrue(wolf.FinishedOpening);
        Assert.AreEqual(player.MaxHp-(inside ? Damage : 0),player.Hp);
        yield return null;
        Assert.IsFalse(lane.enabled);
    }
}
