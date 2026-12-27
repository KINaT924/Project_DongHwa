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

public class CampPlayerPlayTests
{
    // The normal cottage supplies the real player rig and both weapons. Disable
    // the room director to isolate camp controls from enemy AI and menu timing.
    sealed class Target : Enemy
    {
        protected override void Awake()
        {
            body=new GameObject("Body").AddComponent<SpriteRenderer>();
            body.transform.SetParent(transform,false);
            base.Awake();
        }
    }

    readonly List<Target> targets=new();
    InputSettings previous, settings;
    Gamepad pad;
    Keyboard keys;
    Mouse mouse;
    Player player;
    GameplayInput controls;
    CampField field;
    float delta;

    [UnitySetUp]
    public IEnumerator Enter()
    {
        previous=InputSystem.settings;
        settings=Object.Instantiate(previous);
        settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
        settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        InputSystem.settings=settings;
        pad=InputSystem.AddDevice<Gamepad>();
        keys=InputSystem.AddDevice<Keyboard>();
        delta=Time.captureDeltaTime;
        Time.captureDeltaTime=1f/60;
        var deck=new TrialDeck(new System.Random(713),true);
        for (int i=0;i<TrialDeck.Required;i++) deck.Draw(i);
        TrialJourney.Begin(deck,true,713);
        yield return SceneManager.LoadSceneAsync("Run");
        yield return null;
        yield return CottageFixture.Equip();
        Object.FindFirstObjectByType<ZoneRun>().enabled=false;
        player=Object.FindFirstObjectByType<Player>();
        var hood=player.Character;
        controls=new GameplayInput(false,true);
        player.BindInput(controls,hood);
        player.ResetRun();
        player.Slots.Join(hood);
        player.HoodDown=false;
        player.Field=field=new CampField();
        player.transform.position=Vector3.zero;
    }

    [TearDown]
    public void Restore()
    {
        foreach(var target in targets)
        {
            Enemy.Alive.Remove(target);
            if(target) Object.Destroy(target.gameObject);
        }
        targets.Clear();
        if (player) player.enabled=false;
        controls?.Dispose();
        TrialJourney.Reset();
        Time.captureDeltaTime=delta;
        InputSystem.RemoveDevice(pad);
        InputSystem.RemoveDevice(keys);
        if (mouse!=null) InputSystem.RemoveDevice(mouse);
        mouse=null;
        InputSystem.settings=previous;
        Object.Destroy(settings);
    }

    void Send(Vector2 aim,GamepadButton? button=null,Vector2 move=default)
    {
        var state=new GamepadState { rightStick=aim,leftStick=move };
        InputSystem.QueueStateEvent(pad,button.HasValue ? state.WithButton(button.Value) : state);
    }

    Target Place(float x,float y)
    {
        var target=new GameObject("Camp target").AddComponent<Target>();
        target.enabled=false;
        target.transform.position=new Vector3(x,y);
        target.Init(player,300,0);
        target.Field=field;
        targets.Add(target);
        return target;
    }

    [UnityTest]
    public IEnumerator SwappingKeepsDefenseAndSkillClocksWithoutGrantingImmunity()
    {
        Assert.IsFalse(player.Transformed);
        Send(Vector2.right,GamepadButton.East);
        yield return new WaitForSeconds(.06f);
        Assert.IsTrue(player.DefenseCooldown01>0);
        Assert.IsTrue(player.SelectSlot(0));
        Assert.AreEqual(0,player.DefenseCooldown01);
        player.TakeHit(7,Vector2.left);
        Assert.AreEqual(93,player.Hp);
        Send(Vector2.right,GamepadButton.North);
        yield return new WaitForSeconds(.1f);
        Send(Vector2.right);
        yield return new WaitForSeconds(.05f);
        Assert.Greater(player.CampSkillSeconds,3);
        Assert.IsTrue(player.SelectSlot(0));
        Assert.Greater(player.DefenseCooldown01,0);
        Assert.AreEqual(0,player.CampSkillSeconds);
        Assert.IsTrue(player.SelectSlot(0));
        Assert.Greater(player.CampSkillSeconds,3);
        Assert.IsTrue(player.Transformed);
    }

    [UnityTest]
    public IEnumerator PairedBladeStaysWithTheCoatAndLeavesWithTheHood()
    {
        Assert.IsTrue(player.SelectSlot(0));
        player.Field=null;
        player.ChooseBlade(2);
        player.Field=field;
        Send(Vector2.right);
        yield return null;
        yield return null;
        var body=player.transform.Find("Body").GetComponent<SpriteRenderer>();
        Assert.AreEqual("Gait30",body.sprite.texture.name);
        player.HoodDown=true;
        yield return null;
        yield return null;
        Assert.AreEqual("Gait60",body.sprite.texture.name);
        Send(Vector2.right,GamepadButton.South,Vector2.right);
        yield return new WaitForSeconds(.1f);
        var coat=player.transform.Find("Roll cloak").GetComponent<SpriteRenderer>();
        Assert.IsTrue(player.CampRolling && coat.enabled);
        Assert.AreEqual("Gait60",coat.sprite.texture.name);
        Send(Vector2.right);
        yield return new WaitForSeconds(.38f);
        Assert.IsFalse(player.CampRolling);
        Assert.IsFalse(coat.enabled);
        Assert.AreEqual("Gait60",body.sprite.texture.name);
        Assert.IsTrue(player.SelectSlot(0));
        yield return null;
        yield return null;
        Assert.IsFalse(coat.enabled);
        Assert.AreEqual("Gait00",body.sprite.texture.name);
        Assert.Zero(player.RollingHits);
    }

    [UnityTest]
    public IEnumerator RollFollowsMovementAndLosesInvulnerabilityBeforeLanding()
    {
        Assert.IsTrue(player.SelectSlot(0));
        Send(Vector2.left,GamepadButton.South,Vector2.right);
        yield return new WaitForSeconds(.11f);
        Assert.IsTrue(player.CampRolling);
        Assert.Greater(player.transform.position.x,.25f);
        Assert.IsTrue(player.transform.Find("Roll hood").GetComponent<SpriteRenderer>().enabled);
        player.TakeHit(7,Vector2.up);
        Assert.AreEqual(100,player.Hp);
        Send(Vector2.up);
        yield return new WaitForSeconds(.14f);
        Assert.IsTrue(player.CampRolling);
        player.TakeHit(7,Vector2.up);
        Assert.AreEqual(93,player.Hp);
        yield return new WaitForSeconds(.15f);
        Assert.IsFalse(player.CampRolling);
        Assert.AreEqual(2.58f,player.transform.position.x,.04f);
        Assert.IsFalse(player.transform.Find("Roll hood").GetComponent<SpriteRenderer>().enabled);
        Assert.IsTrue(player.SelectSlot(0) && player.SelectSlot(0));
        Assert.Greater(player.RollCooldown01,0);
        Send(Vector2.right,GamepadButton.South);
        yield return new WaitForSeconds(.055f);
        Assert.IsFalse(player.CampRolling);
    }

    [UnityTest]
    public IEnumerator SpaceOnlyRollsInHoodAndCannotCrossFenceOrMoveWhilePaused()
    {
        player.transform.position=new Vector3(4,-1);
        InputSystem.QueueStateEvent(keys,new KeyboardState(Key.S,Key.Space));
        yield return new WaitForSeconds(.05f);
        Assert.IsFalse(player.CampRolling);
        InputSystem.QueueStateEvent(keys,new KeyboardState());
        yield return new WaitForSeconds(.05f);
        player.SelectSlot(0);
        InputSystem.QueueStateEvent(keys,new KeyboardState(Key.S,Key.Space));
        yield return new WaitForSeconds(.08f);
        Assert.IsTrue(player.CampRolling);
        yield return new WaitForSeconds(.32f);
        Assert.Greater(player.transform.position.y,-1.46f);
        field.Paused=true;
        var old=player.transform.position;
        InputSystem.QueueStateEvent(keys,new KeyboardState(Key.A,Key.R));
        yield return new WaitForSeconds(.12f);
        Assert.AreEqual(old,player.transform.position);
        Assert.AreEqual(Player.ActionState.Free,player.State);
    }

    [UnityTest]
    public IEnumerator AttackCanRedirectTheKickToTheOppositeSide()
    {
        var first=Place(.95f,0);
        var second=Place(-.85f,0);
        Send(Vector2.right,GamepadButton.West);
        yield return new WaitForSeconds(.22f);
        Assert.Less(first.Hp,300);
        float after=first.Hp;
        Send(Vector2.left,GamepadButton.West);
        yield return new WaitForSeconds(.32f);
        Assert.AreEqual(after,first.Hp);
        Assert.Less(second.Hp,300);
    }

    [UnityTest]
    public IEnumerator MouseAimIgnoresCameraKickAndCanBreakTheDaggerLink()
    {
        mouse=InputSystem.AddDevice<Mouse>();
        var first=Place(.95f,0);
        var second=Place(-.85f,0);
        var cam=Camera.main;
        player.CampCameraKick=new Vector2(0,.35f);
        cam.transform.position+=(Vector3)player.CampCameraKick;
        void Point(float side)
        {
            var center=player.transform.position+Vector3.up*.6f+(Vector3)player.CampCameraKick;
            Vector2 at=cam.WorldToScreenPoint(center+Vector3.right*side);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=at}.WithButton(MouseButton.Left));
        }
        Point(1);
        yield return new WaitForSeconds(.22f);
        Assert.IsFalse(player.UsingGamepad);
        Assert.Less(Mathf.Abs(player.Facing.y),.03f);
        Assert.Less(first.Hp,300);
        float after=first.Hp;
        Point(-1);
        yield return new WaitForSeconds(.32f);
        Assert.AreEqual(after,first.Hp);
        Assert.Less(second.Hp,300);
    }

    [UnityTest]
    public IEnumerator AimAssistOffRespectsTheUnassistedKickArc()
    {
        field.AimAssist=false;
        var first=Place(.95f,0);
        Send(Vector2.right,GamepadButton.West);
        yield return new WaitForSeconds(.22f);
        float after=first.Hp;
        Assert.Less(after,300);
        // 58 degrees is inside the gamepad link cone, outside the 54-degree half-kick.
        Send(new Vector2(.53f,-.848f),GamepadButton.West);
        yield return new WaitForSeconds(.32f);
        Assert.AreEqual(2,player.DaggerStep);
        Assert.AreEqual(after,first.Hp);
    }

    [UnityTest]
    public IEnumerator HeavyWindupRecoveryAndChargeAllowWASDWithoutReversingReleasedSkill()
    {
        player.SelectSlot(0);
        InputSystem.QueueStateEvent(keys,new KeyboardState(Key.W));
        Send(Vector2.right,GamepadButton.West);
        yield return new WaitForSeconds(.17f);
        Assert.Greater(player.transform.position.y,.08f);
        Send(Vector2.right);
        yield return new WaitForSeconds(.38f);
        var y=player.transform.position.y;
        yield return new WaitForSeconds(.15f);
        Assert.Greater(player.transform.position.y,y+.08f);
        yield return new WaitForSeconds(.22f);
        InputSystem.QueueStateEvent(keys,new KeyboardState(Key.S,Key.R));
        y=player.transform.position.y;
        yield return new WaitForSeconds(.68f);
        Assert.Less(player.transform.position.y,y-.45f);
        Assert.AreEqual(2,player.ChargeTier);
        var feet=player.transform.position;
        var inside=Place(feet.x+4,feet.y+1.13f);
        var beyond=Place(feet.x+4.25f,feet.y);
        var wide=Place(feet.x+3,feet.y+1.3f);
        Assert.IsTrue(player.CampChargeCovers(inside.transform.position));
        Assert.IsFalse(player.CampChargeCovers(beyond.transform.position));
        Assert.IsFalse(player.CampChargeCovers(wide.transform.position));
        InputSystem.QueueStateEvent(keys,new KeyboardState());
        Send(Vector2.left);
        yield return new WaitForSeconds(.29f);
        Assert.Less(inside.Hp,300);
        Assert.AreEqual(300,beyond.Hp);
        Assert.AreEqual(300,wide.Hp);
    }

    [UnityTest]
    public IEnumerator DaggerAndChargedSlamBreakFenceBeforeAnyDamageCanPassThroughIt()
    {
        player.transform.position=new Vector3(4,-1.35f);
        var enemy=Place(4,-2.65f);
        int wood=0;
        field.WoodHit+=(prop,force)=>wood++;
        Send(Vector2.down,GamepadButton.West);
        yield return new WaitForSeconds(.21f);
        Assert.AreEqual(1,wood);
        Assert.AreEqual(300,enemy.Hp);
        Assert.IsFalse(field.Clear(player.transform.position,enemy.transform.position));
        player.SelectSlot(0);
        Send(Vector2.down,GamepadButton.North);
        yield return new WaitForSeconds(1.23f);
        Assert.IsFalse(player.CampChargeCovers(enemy.transform.position));
        Send(Vector2.down);
        yield return new WaitForSeconds(.33f);
        Assert.AreEqual(2,wood);
        Assert.AreEqual(300,enemy.Hp);
        Assert.IsTrue(field.Clear(player.transform.position,enemy.transform.position));
        player.SelectSlot(0);
        Send(Vector2.down,GamepadButton.North);
        yield return new WaitForSeconds(.29f);
        Assert.Less(enemy.Hp,300);
    }
}
