using System.Collections;
using System.Collections.Generic;
using DongHwa.Zone;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class GreatswordPlayTests
{
    // Actual damage and knockback code, no AI advances between the input and the impact.
    sealed class Target : Enemy
    {
        protected override void Awake()
        {
            body = new GameObject("Body").AddComponent<SpriteRenderer>();
            body.transform.SetParent(transform, false);
            base.Awake();
        }
    }

    InputSettings previous, settings;
    Keyboard keyboard;
    Mouse mouse;
    Gamepad pad;
    float delta;
    Player player;
    readonly List<Target> targets = new();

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
        keyboard = InputSystem.AddDevice<Keyboard>();
        mouse = InputSystem.AddDevice<Mouse>();
        pad = InputSystem.AddDevice<Gamepad>();
        delta = Time.captureDeltaTime;
        Time.captureDeltaTime = 1f / 60;
        yield return SceneManager.LoadSceneAsync("Run");
        yield return null;
        yield return CottageFixture.Equip();
        player = Object.FindFirstObjectByType<Player>();
        Assert.IsTrue(player.Transformed);
        Assert.AreEqual(SkillData.Shape.Greatsword, player.Skill(0).shape);
        Assert.IsNotNull(player.Skill(0).hudIcon);
    }

    [TearDown]
    public void Restore()
    {
        foreach (var target in targets)
        {
            Enemy.Alive.Remove(target);
            if (target) Object.Destroy(target.gameObject);
        }
        targets.Clear();
        Time.captureDeltaTime = delta;
        InputSystem.RemoveDevice(pad);
        InputSystem.RemoveDevice(mouse);
        InputSystem.RemoveDevice(keyboard);
        InputSystem.settings = previous;
        Object.Destroy(settings);
    }

    Target Place(float x, float y)
    {
        var target = new GameObject("Stationary target").AddComponent<Target>();
        target.enabled = false;
        target.transform.position = player.transform.position + new Vector3(x, y);
        target.Init(player, 300, 0);
        targets.Add(target);
        return target;
    }

    Vector2 Center => Camera.main.WorldToScreenPoint(player.transform.position + Vector3.up * .6f);

    [UnityTest]
    public IEnumerator Tap_TierOne() => Strike(1, .045f, 39);

    [UnityTest]
    public IEnumerator ReleaseDuringTierTwo() => Strike(2, .73f, 65);

    [UnityTest]
    public IEnumerator Gamepad_HoldsTierThreeUntilRelease() => Strike(3, 1.65f, 104);

    [UnityTest]
    public IEnumerator ReversingStickOnRelease_StrikesTheDisplayedLane()
    {
        var left = Place(-1, 0);
        var right = Place(1, 0);
        InputSystem.QueueStateEvent(pad,new GamepadState { rightStick = Vector2.right }.WithButton(GamepadButton.North));
        yield return new WaitForSeconds(.71f);
        Assert.AreEqual(2,player.ChargeTier);
        InputSystem.QueueStateEvent(pad,new GamepadState { rightStick = Vector2.left });
        yield return new WaitForSeconds(.38f);
        Assert.AreEqual(235,right.Hp,.001f);
        Assert.AreEqual(300,left.Hp);
    }

    IEnumerator Strike(int tier, float seconds, float damage)
    {
        var near = Place(1, 0);
        var far = Place(3, .7f);
        float length = tier == 3 ? 5.1f : tier == 2 ? 4.1f : 3.2f;
        float halfWidth = tier == 3 ? 1.60f : tier == 2 ? 1.20f : .85f;
        var side = Place(1, halfWidth+.05f);
        var otherSide = Place(1, -halfWidth-.05f);
        var left = Place(length-.05f, halfWidth-.05f);
        var right = Place(length-.05f, -halfWidth+.05f);
        var outside = Place(length+.05f, 0);
        var behind = Place(-1, 0);
        var stick = new GamepadState { rightStick = Vector2.right };
        if (tier == 3) InputSystem.QueueStateEvent(pad, stick.WithButton(GamepadButton.North));
        else
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = Center + Vector2.right * 120 });
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
        }
        yield return new WaitForSeconds(seconds);
        Assert.AreEqual(Player.ActionState.Charging, player.State);
        Assert.AreEqual(tier, player.ChargeTier);
        Assert.AreEqual(0, player.SkillCooldown01(0));
        Assert.AreEqual(300, near.Hp);
        if (tier == 3) InputSystem.QueueStateEvent(pad, new GamepadState { rightStick = Vector2.right });
        else InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null;
        yield return null;
        Assert.AreEqual(Player.ActionState.ChargeRelease, player.State);
        Assert.AreEqual(tier, player.ChargeTier);
        Assert.Greater(player.SkillCooldown01(0), .9f);
        InputSystem.QueueStateEvent(pad, new GamepadState { rightStick = Vector2.left });
        yield return new WaitForSeconds(.44f);
        Assert.AreEqual(300 - damage, near.Hp, .001f);
        Assert.AreEqual(300 - damage, far.Hp, .001f);
        Assert.AreEqual(300, side.Hp);
        Assert.AreEqual(300, otherSide.Hp);
        Assert.AreEqual(300, outside.Hp);
        Assert.AreEqual(300 - damage, left.Hp, .001f);
        Assert.AreEqual(300 - damage, right.Hp, .001f);
        Assert.AreEqual(300, behind.Hp, "turning after release must not redirect the blow");
        yield return new WaitForSeconds(.5f);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
        yield return new WaitForSeconds(.1f);
        Assert.AreEqual(Player.ActionState.Free, player.State, "cooldown rejects a new charge");
        Assert.AreEqual(300 - damage, near.Hp, .001f, "one hit per target");
    }

    [UnityTest]
    public IEnumerator DaggerCombo_ForwardStickKeepsWolfInFront()
    {
        Assert.IsTrue(player.SelectSlot(0, true));
        var start = player.transform.position;
        var target = Place(1.9f, 0);
        InputSystem.QueueStateEvent(pad, new GamepadState
            { leftStick = Vector2.right, rightStick = Vector2.right }.WithButton(GamepadButton.West));
        for (int f = 0; f < 95 && target.Hp > 270; f++)
        {
            yield return null;
            Assert.Less(player.transform.position.x, target.transform.position.x);
            if (target.Hp < 300) Assert.AreEqual(0, player.VisualHeading);
        }
        Assert.AreEqual(270, target.Hp);
        Assert.AreEqual(1.12f, player.transform.position.x - start.x, .01f);
        InputSystem.QueueStateEvent(pad, new GamepadState());
    }

    [UnityTest]
    public IEnumerator DaggerCombo_ThirdHitBuffersStrongerRetreat()
    {
        Assert.IsTrue(player.SelectSlot(0, true));
        var target = Place(2.88f, 0);
        var start = player.transform.position;
        var aim = new GamepadState { rightStick = Vector2.right };
        InputSystem.QueueStateEvent(pad, new GamepadState { rightStick = Vector2.right }.WithButton(GamepadButton.West));
        for (int i = 0; i < 95 && player.DaggerStep != 3; i++) yield return null;
        Assert.AreEqual(3, player.DaggerStep);
        Assert.AreEqual(280, target.Hp);
        Assert.AreEqual(2.1f, player.transform.position.x - start.x, .01f);
        Assert.IsFalse(player.CanLinkReap);
        InputSystem.QueueStateEvent(pad, new GamepadState { rightStick = Vector2.right }.WithButton(GamepadButton.North));
        yield return null;
        InputSystem.QueueStateEvent(pad, aim);
        for (int i = 0; i < 28 && !player.CanLinkReap; i++) yield return null;
        Assert.IsTrue(player.CanLinkReap);
        Assert.AreEqual(270, target.Hp);
        for (int i = 0; i < 24 && !player.LinkedReap; i++) yield return null;
        Assert.IsTrue(player.LinkedReap);
        Assert.IsFalse(player.CanLinkReap);
        yield return new WaitForSeconds(.6f);
        Assert.AreEqual(240, target.Hp, "linked retreat must hit once for 30");
        Assert.AreEqual(1f, player.transform.position.x - start.x, .01f);
        Assert.AreEqual(Player.ActionState.Free, player.State);
        Assert.Greater(player.SkillCooldown01(0), 0);
    }

    [UnityTest]
    public IEnumerator Greatsword_QuickTapAndWindupTapQueueExactlyTwoCuts()
    {
        var target = Place(.52f, 0);
        var start = player.transform.position;
        void Tap()
        {
            InputSystem.QueueStateEvent(pad, new GamepadState { rightStick = Vector2.right }.WithButton(GamepadButton.West));
            InputSystem.QueueStateEvent(pad, new GamepadState { rightStick = Vector2.right });
        }
        Tap();
        yield return new WaitForSeconds(.22f);
        Assert.AreEqual(Player.ActionState.Windup, player.State);
        Tap();
        yield return new WaitForSeconds(1.8f);
        Assert.AreEqual(300-26-29.12f, target.Hp, .001f);
        Assert.AreEqual(Player.ActionState.Free, player.State);
        Assert.AreEqual(start, player.transform.position, "avoid stepping through close targets");
    }

    [UnityTest]
    public IEnumerator Greatsword_HoldSwingsThreeTimesThenStops()
    {
        var target = Place(2.18f, 0);
        var aim = new GamepadState { rightStick = Vector2.right };
        InputSystem.QueueStateEvent(pad, new GamepadState { rightStick = Vector2.right }.WithButton(GamepadButton.West));
        int count = 0;
        float hp = 300;
        var damages = new[] { 26f, 29.12f, 41.6f };
        for (int f = 0; f < 230; f++)
        {
            yield return null;
            if (count == 3 && player.State == Player.ActionState.Free) break;
            if (target.Hp >= hp) continue;
            Assert.Less(count, 3);
            Assert.AreEqual(Player.ActionState.Impact, player.State);
            Assert.AreEqual(count+1, player.HeavyStep);
            hp -= damages[count++];
            Assert.AreEqual(hp, target.Hp, .001f);
            if (count == 3) InputSystem.QueueStateEvent(pad, aim);
        }
        Assert.AreEqual(3, count);
        Assert.AreEqual(Player.ActionState.Free, player.State);
    }

    [UnityTest]
    public IEnumerator ThirdContact_StaysWithinOneFrameOfTheSameBeat()
    {
        // Two connected cuts including impact holds and the third windup.
        const float beat = .32f+.145f+.26f + .34f+.145f+.24f + .49f;
        var aim = new GamepadState { rightStick = Vector2.right };
        foreach (int hz in new[]{24, 30, 60, 120})
        {
            Time.captureDeltaTime = 1f/hz;
            yield return null;
            Assert.AreEqual(Player.ActionState.Free,player.State, $"neutral before {hz} Hz");
            var target = Place(.70f,0);
            InputSystem.QueueStateEvent(pad,new GamepadState { rightStick=Vector2.right }.WithButton(GamepadButton.West));
            yield return null;
            float start = Time.time;
            Assert.AreEqual(Player.ActionState.Windup,player.State);
            while (target.Hp>210 && Time.time-start < 2.4f) yield return null;
            Assert.AreEqual(3,player.HeavyStep);
            Assert.AreEqual(beat,Time.time-start,1f/hz+.001f,$"{hz} Hz");
            InputSystem.QueueStateEvent(pad,aim);
            yield return null;
            Assert.IsFalse(pad.buttonWest.isPressed);
            player.CancelActions();
            Enemy.Alive.Remove(target);
            Object.Destroy(target.gameObject);
            yield return null;
        }
    }

    [UnityTest]
    public IEnumerator HoldAttack_ChargeWinsAfterRecovery_TransitionCancels()
    {
        InputSystem.QueueStateEvent(mouse,
            new MouseState { position = Center + Vector2.right * 120 }.WithButton(MouseButton.Left));
        yield return new WaitForSeconds(.12f);
        Assert.AreEqual(Player.ActionState.Windup, player.State);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
        yield return new WaitForSeconds(.9f);
        Assert.AreEqual(Player.ActionState.Charging, player.State);
        player.CancelActions();
        InputSystem.QueueStateEvent(mouse, new MouseState { position = Center + Vector2.right * 120 });
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return new WaitForSeconds(.4f);
        Assert.AreEqual(Player.ActionState.Free, player.State);
        Assert.AreEqual(0, player.ChargeTier);
        Assert.AreEqual(0, player.SkillCooldown01(0));
    }

    [UnityTest]
    public IEnumerator King_TakesDamageDuringWindup_ButOnlyParryInterruptsLeap()
    {
        var king = Place(1, 0);
        king.SetWolf(new Sprite[16], true);
        king.enabled = true;
        yield return null;
        yield return null;
        Assert.IsTrue(king.WindingUp);
        var start = king.transform.position;
        king.TakeHit(26, Vector2.right);
        king.Stun(.25f);
        yield return null;
        Assert.AreEqual(274, king.Hp);
        Assert.AreEqual(start, king.transform.position);
        Assert.IsTrue(king.WindingUp);
        for (int i = 0; i < 60 && !king.Leaping; i++) yield return null;
        Assert.IsTrue(king.Leaping);
        king.Stun(.25f);
        Assert.IsTrue(king.Leaping);
        king.Deflect(Vector2.right);
        Assert.IsFalse(king.Leaping);
    }

    [UnityTest]
    public IEnumerator Backstep_UsesOppositeAimAndPreservesFacing()
    {
        Assert.IsTrue(player.SelectSlot(0, true));
        var start = player.transform.position;
        InputSystem.QueueStateEvent(mouse, new MouseState { position = Center + Vector2.right * 140 }.WithButton(MouseButton.Right));
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
        yield return new WaitForSeconds(.08f);
        Assert.AreEqual(Player.ActionState.Dodge, player.State);
        Assert.AreEqual(0, player.VisualHeading);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        InputSystem.QueueStateEvent(mouse, new MouseState { position = Center + Vector2.right * 140 });
        yield return new WaitForSeconds(.85f);
        Assert.AreEqual(-3f, player.transform.position.x - start.x, .08f);
        var aim = new Vector2(-1, -.4f).normalized;
        start = player.transform.position;
        InputSystem.QueueStateEvent(pad, new GamepadState { rightStick = aim, leftStick = Vector2.down }
            .WithButton(GamepadButton.East));
        yield return new WaitForSeconds(.08f);
        InputSystem.QueueStateEvent(pad, new GamepadState { rightStick = aim });
        yield return new WaitForSeconds(.2f);
        Vector2 delta = player.transform.position - start;
        Assert.Less((delta + aim * 3).magnitude, .08f);
        Assert.Greater(Vector2.Dot(player.Facing, aim), .99f);
    }
}
