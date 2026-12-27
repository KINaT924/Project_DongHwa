using System.Collections;
using DongHwa.Common;
using DongHwa.Zone;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using State = DongHwa.Zone.Player.ActionState;

public class PlayerBufferTests
{
    const GamepadButton X = GamepadButton.West, Y = GamepadButton.North, B = GamepadButton.East;
    InputSettings previous, settings;
    Gamepad pad;
    Mouse mouse;
    float delta;
    Player player;
    ZoneRun run;
    float Cooldown => player.Skill(0).cooldown * player.SkillCooldown01(0);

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

        // Always enter a fresh Red Hood chapter, even after tests that left a journey in progress.
        var deck = new TrialDeck(new System.Random(82),true);
        for (int i=0; i<TrialDeck.Required; i++) deck.Draw(i);
        TrialJourney.Begin(deck,true,82);
        yield return SceneManager.LoadSceneAsync("Run");
        yield return null;
        yield return CottageFixture.Equip();
        player = Object.FindFirstObjectByType<Player>();
        run = Object.FindFirstObjectByType<ZoneRun>();
        Assert.IsTrue(run.InCottage);
        Assert.IsTrue(player.Transformed);
        Assert.AreEqual(SkillData.Shape.Greatsword,player.Skill(0).shape);
    }

    [TearDown]
    public void Restore()
    {
        TrialJourney.Reset();
        Time.captureDeltaTime = delta;
        if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
        InputSystem.RemoveDevice(pad);
        InputSystem.settings = previous;
        Object.Destroy(settings);
    }

    void SetButtons(params GamepadButton[] pressed)
    {
        var state = new GamepadState { rightStick = Vector2.right };
        foreach (var key in pressed) state = state.WithButton(key);
        InputSystem.QueueStateEvent(pad,state);
    }

    [UnityTest]
    public IEnumerator HeldY_StartsChargingOnTheFirstFrameAfterTransformation()
    {
        var hood = player.Character;
        player.ResetRun();
        Assert.IsTrue(player.Slots.Join(hood));
        Assert.IsTrue(player.SelectSlot(0));
        float start = Time.time;
        SetButtons(Y);
        for (int i=0; i<40 && player.State==State.Free; i++) yield return null;
        Assert.AreEqual(State.Charging,player.State);
        Assert.That(Time.time-start,Is.InRange(.519f,.54f));
        Assert.AreEqual(1,player.ChargeTier);
        Assert.AreEqual(0,Cooldown);
        yield return new WaitForSeconds(.60f);
        Assert.AreEqual(2,player.ChargeTier,"charge time starts after the transformation");
        SetButtons();
        yield return null;
        yield return null;
        Assert.AreEqual(State.ChargeRelease,player.State);
        Assert.AreEqual(2,player.ChargeTier);
    }

    IEnumerator NearEndOfCooldown()
    {
        SetButtons(Y);
        yield return null;
        yield return null;
        Assert.AreEqual(State.Charging,player.State);
        SetButtons();
        yield return null;
        yield return null;
        Assert.AreEqual(State.ChargeRelease,player.State);
        Assert.Greater(Cooldown,1);
        yield return new WaitForSeconds(Cooldown-.34f);
        Assert.AreEqual(State.Free,player.State);
        Assert.That(Cooldown,Is.InRange(.24f,.36f));
    }

    [UnityTest]
    public IEnumerator HeldY_BeforeCooldownEnds_ChargesWithoutAnotherPress()
    {
        yield return NearEndOfCooldown();
        SetButtons(Y);
        for (int i=0; i<28 && Cooldown>0; i++)
        {
            Assert.AreEqual(State.Free,player.State);
            yield return null;
        }
        Assert.AreEqual(0,Cooldown);
        yield return null;
        Assert.AreEqual(State.Charging,player.State);
        Assert.AreEqual(1,player.ChargeTier);
        SetButtons();
        yield return null;
        yield return null;
        Assert.AreEqual(State.ChargeRelease,player.State);
        Assert.Greater(Cooldown,1);
    }

    [UnityTest]
    public IEnumerator YReleasedJustBeforeCooldownEnds_DoesNotSpendTheSkill()
    {
        yield return NearEndOfCooldown();
        SetButtons(Y);
        for (int i=0; i<24 && Cooldown>.085f; i++) yield return null;
        Assert.That(Cooldown,Is.InRange(.05f,.085f));
        SetButtons();
        for (int i=0; i<35; i++)
        {
            yield return null;
            Assert.AreEqual(State.Free,player.State);
            Assert.AreEqual(0,player.ChargeTier);
        }
        Assert.AreEqual(0,Cooldown);
    }

    [UnityTest]
    public IEnumerator ParryDuringCharge_CancelsWithoutSpendingTheSkill()
    {
        SetButtons(Y);
        yield return new WaitForSeconds(.64f);
        Assert.AreEqual(2,player.ChargeTier);
        SetButtons(Y,B);
        yield return null;
        SetButtons();
        yield return null;
        Assert.IsTrue(player.Parrying);
        Assert.AreEqual(0,player.ChargeTier);
        Assert.AreEqual(0,Cooldown);
        player.TakeHit(18,Vector2.left);
        Assert.AreEqual(player.MaxHp,player.Hp);
        Assert.IsTrue(player.CounterReady);
        yield return new WaitForSeconds(.4f);
        Assert.AreEqual(State.Free,player.State);
        Assert.AreEqual(0,Cooldown);
    }

    [UnityTest]
    public IEnumerator CanceledY_ReleasedLateInGuard_DoesNotRestartTheCharge()
    {
        SetButtons(Y);
        yield return new WaitForSeconds(.2f);
        Assert.AreEqual(State.Charging,player.State);
        SetButtons(Y,B);
        yield return null;
        SetButtons(Y);
        yield return new WaitForSeconds(.24f);
        Assert.AreEqual(State.Guard,player.State);
        // The last 140 ms buffer a new tap, but this Y belongs to the canceled attack.
        SetButtons();
        yield return new WaitForSeconds(.18f);
        Assert.AreEqual(State.Free,player.State);
        Assert.AreEqual(0,Cooldown);
        SetButtons(Y);
        yield return null;
        yield return null;
        Assert.AreEqual(State.Charging,player.State,"a fresh press still works");
    }

    [UnityTest]
    public IEnumerator GuardTappedDuringImpact_WaitsForRecoveryAndCancelsTheNextCut()
    {
        SetButtons(X);
        yield return new WaitForSeconds(.1f);
        Assert.AreEqual(State.Windup,player.State);
        SetButtons();
        for (int i=0; i<30 && player.State!=State.Impact; i++) yield return null;
        Assert.AreEqual(State.Impact,player.State);
        Assert.AreEqual(1,player.HeavyStep);
        yield return null;
        yield return null;
        SetButtons(X,B);
        yield return null;
        Assert.AreEqual(State.Impact,player.State,"the committed impact cannot be skipped");
        SetButtons();
        for (int i=0; i<8 && !player.Parrying; i++) yield return null;
        Assert.IsTrue(player.Parrying);
        Assert.AreEqual(0,player.HeavyStep);
        yield return new WaitForSeconds(.46f);
        Assert.AreEqual(State.Free,player.State);
    }

    [UnityTest]
    public IEnumerator DamageProtection_RejectsOverlappingHitsFor450Milliseconds()
    {
        float start = Time.time;
        player.TakeHit(11,Vector2.right);
        player.TakeHit(19,Vector2.left);
        Assert.AreEqual(player.MaxHp-11,player.Hp);
        for (int i=0; i<30 && Time.time-start<.42f; i++) yield return null;
        Assert.That(Time.time-start,Is.InRange(.42f,.449f));
        player.TakeHit(19,Vector2.left);
        Assert.AreEqual(player.MaxHp-11,player.Hp);
        yield return null;
        yield return null;
        Assert.That(Time.time-start,Is.InRange(.451f,.48f));
        player.TakeHit(19,Vector2.left);
        Assert.AreEqual(player.MaxHp-30,player.Hp,"ignored hits must not extend protection");
    }

    IEnumerator CrossDoorHoldingY()
    {
        // Use the real EnterRoom path. The first wolf spawns after .6 seconds.
        player.transform.position = ZoneRun.CottageExit;
        yield return null;
        Assert.IsFalse(run.InCottage);
        Assert.AreEqual(0,run.RoomIndex);
        for (int i=0; i<24; i++)
        {
            Assert.AreEqual(State.Free,player.State);
            Assert.AreEqual(0,player.ChargeTier);
            yield return null;
        }
        SetButtons();
        yield return null;
        yield return null;
        Assert.AreEqual(State.Free,player.State);
        Assert.AreEqual(0,Cooldown);
    }

    [UnityTest]
    public IEnumerator RoomTransition_DropsQueuedCutAndCharge()
    {
        SetButtons(X);
        yield return new WaitForSeconds(.12f);
        SetButtons();
        yield return new WaitForSeconds(.09f);
        SetButtons(X,Y);
        yield return null;
        yield return null;
        Assert.AreEqual(State.Windup,player.State);
        SetButtons(Y);
        yield return CrossDoorHoldingY();
    }

    [UnityTest]
    public IEnumerator RoomTransition_DropsHeldSkillWaitingForCooldown()
    {
        yield return NearEndOfCooldown();
        SetButtons(Y);
        yield return null;
        yield return null;
        Assert.Greater(Cooldown,0);
        yield return CrossDoorHoldingY();
    }

    [UnityTest]
    public IEnumerator Dagger_LastWolfStopsHeldChainUntilFreshPress() => LastWolf(true,false);

    [UnityTest]
    public IEnumerator Greatsword_LastWolfStopsHeldChainUntilFreshPress() => LastWolf(false,false);

    [UnityTest]
    public IEnumerator Dagger_LastWolfDiscardsQueuedTap() => LastWolf(true,true);

    [UnityTest]
    public IEnumerator Greatsword_LastWolfDiscardsQueuedTap() => LastWolf(false,true);

    IEnumerator FirstWolf()
    {
        // This wolf belongs to ZoneRun, so its death must actually open the room.
        player.transform.position = ZoneRun.CottageExit;
        for (int i=0; i<60 && (run.InCottage || Enemy.Alive.Count==0); i++) yield return null;
        Assert.AreEqual(0,run.RoomIndex);
        Assert.IsFalse(run.Open);
        Assert.AreEqual(1,Enemy.Alive.Count);
    }

    IEnumerator LastWolf(bool dagger,bool queueTap)
    {
        if (dagger) Assert.IsTrue(player.SelectSlot(0,true));
        int Step() => dagger ? player.DaggerStep : player.HeavyStep;
        yield return FirstWolf();
        Enemy wolf = Enemy.Alive[0];
        wolf.Stun(4);
        wolf.transform.position = player.transform.position+Vector3.right*1.8f;
        if (queueTap) wolf.TakeHit(wolf.Hp-1,Vector2.zero);
        // Keep the lethal hit inside this chain. At full forest health (43)
        // a hunter survives all three dagger attacks (39) and dies on the next opener.
        else if (dagger) wolf.TakeHit(wolf.Hp-39,Vector2.zero);

        SetButtons(X);
        if (queueTap)
        {
            // Queue a follow-up in the first swing, with X already up on the lethal frame.
            yield return null;
            yield return null;
            SetButtons();
            yield return new WaitForSeconds(dagger ? .025f : .085f);
            SetButtons(X);
            yield return null;
            SetButtons();
            yield return null;
            Assert.IsFalse(wolf.Dead);
            Assert.AreEqual(1,Step());
        }
        for (int i=0; i<130 && !run.Open; i++) yield return null;
        Assert.IsTrue(run.Open);
        Assert.IsTrue(wolf.Dead);
        Assert.IsEmpty(Enemy.Alive);
        Assert.AreEqual(dagger ? State.Combo : State.Impact,player.State,
            "the killing stroke should still be visible when the door opens");
        int killingStep = Step();
        if (!queueTap) Assert.Greater(killingStep,1,"holding X must still chain while a wolf lives");
        for (int i=0; i<45 && player.State!=State.Free; i++)
        {
            Assert.AreEqual(killingStep,Step(),"chained another cut after the last wolf died");
            Assert.AreNotEqual(State.Windup,player.State);
            yield return null;
        }
        var position = player.transform.position;
        for (int i=0; i<26; i++)
        {
            Assert.AreEqual(State.Free,player.State);
            Assert.AreEqual(0,Step());
            Assert.AreEqual(position,player.transform.position);
            yield return null;
        }

        SetButtons();
        yield return null;
        SetButtons(X);
        yield return null;
        yield return null;
        Assert.AreEqual(dagger ? State.Combo : State.Windup,player.State);
        Assert.AreEqual(1,Step());
        for (int i=0; i<55 && Step()!=2; i++) yield return null;
        Assert.AreEqual(2,Step(),"a new press must allow a full chain even in the cleared room");
        SetButtons();
    }

    [UnityTest]
    public IEnumerator HeldAttack_ContinuesWhenAnotherWolfSurvivesTheFirstSwing()
    {
        yield return FirstWolf();
        var opening = Enemy.Alive[0];
        opening.TakeHit(opening.Hp,Vector2.zero);
        Assert.IsTrue(run.Open);
        yield return new WaitForSeconds(.36f);
        player.transform.position = ZoneRun.Thresholds[0];
        yield return null;
        Assert.AreEqual(run.Map.Rooms[0].Doors[0],run.RoomIndex);
        for (int i=0; i<120 && Enemy.Alive.Count<2; i++) yield return null;
        Assert.GreaterOrEqual(Enemy.Alive.Count,2);
        var first = Enemy.Alive[0];
        var second = Enemy.Alive[1];
        first.Stun(4);
        second.Stun(4);
        first.transform.position = player.transform.position+Vector3.right*1.2f;
        second.transform.position = player.transform.position+Vector3.right*1.8f;
        first.TakeHit(first.Hp-1,Vector2.zero);

        SetButtons(X);
        for (int i=0; i<35 && !first.Dead; i++) yield return null;
        Assert.IsTrue(first.Dead);
        Assert.IsFalse(run.Open);
        Assert.IsFalse(second.Dead);
        Assert.Less(second.Hp,second.MaxHp);
        Assert.AreEqual(1,player.HeavyStep);
        for (int i=0; i<60 && !second.Dead; i++) yield return null;
        Assert.IsTrue(second.Dead);
        Assert.AreEqual(2,player.HeavyStep);
        SetButtons();
    }

    [UnityTest]
    public IEnumerator StrafingAfterParry_AnimatesFeetAndPreservesCounter()
    {
        SetButtons(B);
        yield return new WaitForSeconds(.06f);
        Assert.IsTrue(player.Parrying);
        player.TakeHit(8,Vector2.left);
        yield return null;
        yield return null;
        Assert.IsTrue(player.CounterReady);
        var body=player.transform.Find("Body").GetComponent<SpriteRenderer>();
        Assert.IsNotNull(body);
        var frame=body.sprite;
        var start=player.transform.position;
        InputSystem.QueueStateEvent(pad,new GamepadState { leftStick = Vector2.up, rightStick = Vector2.right });
        yield return new WaitForSeconds(.15f);
        Assert.Greater(player.transform.position.y,start.y+.25f);
        Assert.AreNotSame(frame,body.sprite);
        var moving=body.sprite;
        yield return new WaitForSeconds(.09f);
        Assert.AreNotSame(moving,body.sprite);
        Assert.IsTrue(player.CounterReady);
        SetButtons(X);
        yield return null;
        yield return null;
        Assert.AreEqual(State.Windup,player.State);
        Assert.AreEqual(1,player.HeavyStep);
    }

    [UnityTest]
    public IEnumerator GuardAndBackstep_HideEveryLayerAfterCooldown()
    {
        int ActiveMarks()
        {
            int marks=0;
            foreach(var r in Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
                if (r.name=="Guard timing" && r.enabled) marks++;
            return marks;
        }
        SetButtons(B);
        yield return new WaitForSeconds(.07f);
        Assert.AreEqual(4, ActiveMarks());
        SetButtons();
        yield return new WaitForSeconds(.26f);
        Assert.AreEqual(3, ActiveMarks());
        yield return new WaitForSeconds(.39f);
        Assert.AreEqual(0, ActiveMarks());
        Assert.IsTrue(player.SelectSlot(0,true));
        SetButtons(B);
        yield return new WaitForSeconds(.31f);
        Assert.AreEqual(3, ActiveMarks());
        SetButtons();
        yield return new WaitForSeconds(.61f);
        Assert.AreEqual(0, ActiveMarks());
    }

    [UnityTest]
    public IEnumerator ReboundMouseButtonsReturnAimToTheStationaryPointer()
    {
        mouse=InputSystem.AddDevice<Mouse>();
        var target=player.transform.position+Vector3.up*.6f;
        var cursor=new MouseState {position=(Vector2)Camera.main.WorldToScreenPoint(target)+Vector2.left*120};
        InputSystem.QueueStateEvent(mouse,cursor);
        yield return null;
        using var input=new GameplayInput(true,true);
        input["Skill"].ApplyBindingOverride(0,"<Mouse>/backButton");
        input["CampRoll"].ApplyBindingOverride(0,"<Mouse>/middleButton");
        input["Slot1"].ApplyBindingOverride(0,"<Mouse>/forwardButton");
        yield return null;
        foreach(var button in new[]{MouseButton.Back,MouseButton.Middle,MouseButton.Forward})
        {
            InputSystem.QueueStateEvent(pad,new GamepadState {rightStick=Vector2.up});
            yield return null;
            var aim=input.Facing(Camera.main,target,Vector2.down);
            Assert.Greater(aim.y,.99f);
            InputSystem.QueueStateEvent(pad,new GamepadState());
            yield return null;
            Assert.AreEqual(aim,input.Facing(Camera.main,target,aim),"Releasing the stick must preserve aim.");
            InputSystem.QueueStateEvent(mouse,cursor.WithButton(button));
            yield return null;
            Assert.Less(input.Facing(Camera.main,target,aim).x,-.99f,button.ToString());
            InputSystem.QueueStateEvent(mouse,cursor.WithButton(button,false));
            yield return null;
        }
    }

    [UnityTest]
    public IEnumerator PadConfirmedEntry_IgnoresCursorUntilMouseMoves()
    {
        mouse = InputSystem.AddDevice<Mouse>();
        var center = (Vector2)Camera.main.WorldToScreenPoint(player.transform.position + .6f * Vector3.up);
        InputSystem.QueueStateEvent(mouse,new MouseState { position = center + Vector2.left*120 });
        yield return null;
        using var input = new GameplayInput(true);
        yield return null;
        var focus = player.transform.position + .6f * Vector3.up;
        Assert.IsFalse(input.PointerMoved);
        Assert.AreEqual(Vector2.down,input.Facing(Camera.main,focus,Vector2.down));
        InputSystem.QueueStateEvent(mouse,new MouseState { position = center + Vector2.right*120 });
        yield return null;
        Assert.IsTrue(input.PointerMoved);
        Assert.Greater(input.Facing(Camera.main,focus,Vector2.down).x,.99f);
    }

    [UnityTest]
    public IEnumerator LeftStick_TakesFacingFromParkedMouseUntilDeliberateRightStickAim()
    {
        mouse = InputSystem.AddDevice<Mouse>();
        Vector2 center = Camera.main.WorldToScreenPoint(player.transform.position+Vector3.up*.6f);
        InputSystem.QueueStateEvent(mouse,new MouseState { position = center+Vector2.right*120 });
        yield return null;
        yield return null;
        Assert.Greater(player.Facing.x,.99f);
        Assert.IsFalse(player.UsingGamepad);

        var start = player.transform.position;
        InputSystem.QueueStateEvent(pad,new GamepadState { leftStick = Vector2.down });
        yield return null;
        yield return null;
        Assert.IsTrue(player.UsingGamepad);
        Assert.Less(player.transform.position.y,start.y);
        Assert.Less(player.Facing.y,-.99f);
        InputSystem.QueueStateEvent(pad,new GamepadState { leftStick = Vector2.left });
        yield return null;
        yield return null;
        Assert.Less(player.Facing.x,-.99f);
        InputSystem.QueueStateEvent(pad,new GamepadState());
        yield return null;
        yield return null;
        Assert.Less(player.Facing.x,-.99f,"stopping must not restore the parked pointer");

        InputSystem.QueueStateEvent(pad,new GamepadState { rightStick = Vector2.up });
        yield return null;
        yield return null;
        Assert.Greater(player.Facing.y,.99f);
        start = player.transform.position;
        InputSystem.QueueStateEvent(pad,new GamepadState { leftStick = Vector2.right });
        yield return null;
        yield return null;
        Assert.Greater(player.transform.position.x,start.x);
        Assert.Greater(player.Facing.y,.99f,"the deliberate aim should persist during a strafe");
    }
}
