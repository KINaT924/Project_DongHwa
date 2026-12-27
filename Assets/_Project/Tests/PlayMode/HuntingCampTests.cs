using System.Collections;
using System.Linq;
using DongHwa.Zone;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class HuntingCampTests
{
    InputSettings original,settings;
    Keyboard keyboard;
    Mouse mouse;
    Gamepad pad;
    float clock,scale;
    Player hero;
    ZoneRun run;

    [UnitySetUp]
    public IEnumerator Load()
    {
        original=InputSystem.settings;
        settings=Object.Instantiate(original);
        settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
        settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        InputSystem.settings=settings;
        keyboard=InputSystem.AddDevice<Keyboard>();
        mouse=InputSystem.AddDevice<Mouse>();
        pad=InputSystem.AddDevice<Gamepad>();
        clock=Time.captureDeltaTime;
        scale=Time.timeScale;
        Time.timeScale=1;
        Time.captureDeltaTime=1f/60;
        yield return SceneManager.LoadSceneAsync("HuntingCamp");
        yield return null;
        FindActors();
    }

    void FindActors()
    {
        hero=Object.FindFirstObjectByType<Player>();
        run=Object.FindFirstObjectByType<ZoneRun>();
        Assert.NotNull(run.Camp);
        Assert.AreEqual(6,Enemy.Alive.Count);
        Assert.AreEqual(6,Enemy.Alive.Select(e=>e.Role).Distinct().Count());
        Assert.AreEqual(100,hero.Hp);
        Assert.IsFalse(hero.Transformed);
        Assert.IsNull(run.Rewards);
        Assert.AreSame(run.Camp,hero.Field);
        Assert.IsTrue(Enemy.Alive.All(e=>e.Field==run.Camp && run.Camp.Stand(e.transform.position,.3f)));
    }

    [UnityTearDown]
    public IEnumerator Restore()
    {
        Time.timeScale=1;
        yield return SceneManager.LoadSceneAsync("TrialHall");
        Time.captureDeltaTime=clock;
        Time.timeScale=scale;
        InputSystem.RemoveDevice(pad);
        InputSystem.RemoveDevice(mouse);
        InputSystem.RemoveDevice(keyboard);
        InputSystem.settings=original;
        Object.Destroy(settings);
    }
    IEnumerator Tap(Key key)
    {
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
        yield return null;
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
        yield return null;
    }

    [UnityTest]
    public IEnumerator ReadyClickStartsComboAndPauseStopsFoes()
    {
        var start=Enemy.Alive.Select(e=>e.transform.position).ToArray();
        for(int i=0;i<40;i++) yield return null;
        CollectionAssert.AreEqual(start,Enemy.Alive.Select(e=>e.transform.position).ToArray());
        Assert.IsFalse(run.CampStarted);
        Assert.AreEqual(6.75f,Camera.main.orthographicSize);
        var floor=GameObject.Find("Ground").GetComponent<SpriteRenderer>();
        Assert.AreEqual("CampGround",floor.sprite.texture.name);
        Assert.AreEqual(34,floor.bounds.size.x,.01f);
        Assert.AreEqual(22,floor.bounds.size.y,.01f);
        InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(400,380)}.WithButton(MouseButton.Left));
        yield return null;
        Assert.IsTrue(run.CampStarted);
        Assert.AreEqual(Player.ActionState.Combo,hero.State);
        InputSystem.QueueStateEvent(mouse,new MouseState());
        yield return Tap(Key.Escape);
        Assert.IsTrue(run.CampMenuOpen);
        var time=run.CampSeconds;
        var feet=hero.transform.position;
        yield return Tap(Key.Digit1);
        yield return Tap(Key.W);
        Assert.AreEqual(time,run.CampSeconds,.001f);
        Assert.AreEqual(feet,hero.transform.position);
        Assert.IsFalse(hero.Transformed);
        yield return Tap(Key.Escape);
        Assert.IsFalse(run.CampMenuOpen);
        yield return Tap(Key.Digit1);
        Assert.IsTrue(hero.Transformed);
        yield return Tap(Key.Space);
        Assert.IsTrue(hero.CampRolling);
    }

    [UnityTest]
    public IEnumerator ReloadBothOutcomesWithoutJourneyOrProgression()
    {
        yield return Tap(Key.W);
        hero.TakeHit(500,Vector2.right);
        yield return null;
        Assert.IsTrue(run.CampFinished);
        Assert.IsFalse(run.CampWon);
        yield return Tap(Key.F5);
        for(int i=0;i<150 && run;i++) yield return null;
        yield return null;
        FindActors();
        yield return Tap(Key.Digit1);
        Assert.IsTrue(hero.Transformed);
        foreach(var e in Enemy.Alive.ToArray()) e.TakeHit(1000,Vector2.down);
        yield return null;
        Assert.IsTrue(run.CampWon);
        yield return new WaitForSeconds(.81f);
        yield return Tap(Key.Enter);
        for(int i=0;i<150 && run;i++) yield return null;
        yield return null;
        FindActors();
        Assert.AreEqual(0,run.CampKills);
        Assert.IsFalse(run.CampStarted);
    }

    [UnityTest]
    public IEnumerator RebindAndRestoreSkillInMenu()
    {
        yield return Tap(Key.Escape);
        for(int i=0;i<3;i++) yield return Tap(Key.DownArrow);
        yield return Tap(Key.Enter);
        yield return Tap(Key.DownArrow);
        yield return Tap(Key.DownArrow);
        yield return Tap(Key.Enter);
        yield return Tap(Key.Q);
        yield return Tap(Key.Escape);
        yield return Tap(Key.Escape);
        Assert.IsFalse(run.CampMenuOpen);
        yield return Tap(Key.R);
        Assert.IsFalse(run.CampStarted);
        yield return Tap(Key.Q);
        Assert.AreEqual(Player.ActionState.Reap,hero.State);
        yield return Tap(Key.Escape);
        for(int i=0;i<3;i++) yield return Tap(Key.DownArrow);
        yield return Tap(Key.Enter);
        yield return Tap(Key.UpArrow);
        yield return Tap(Key.UpArrow);
        yield return Tap(Key.Enter);
        yield return Tap(Key.Escape);
        yield return Tap(Key.Escape);
        yield return Tap(Key.F5);
        for(int i=0;i<150 && run;i++) yield return null;
        yield return null;
        FindActors();
        yield return Tap(Key.R);
        Assert.AreEqual(Player.ActionState.Reap,hero.State);
    }

    [UnityTest]
    public IEnumerator CameraPansButNeverShowsOutsidePaintedGround()
    {
        InputSystem.QueueStateEvent(pad,new GamepadState {leftStick=Vector2.right,rightStick=Vector2.right});
        var before=Camera.main.transform.position;
        for(int i=0;i<97;i++) yield return null;
        var camera=Camera.main;
        Assert.Greater(camera.transform.position.x,before.x+2);
        Assert.LessOrEqual(Mathf.Abs(camera.transform.position.x)+camera.orthographicSize*16/9,17);
        Assert.LessOrEqual(Mathf.Abs(camera.transform.position.y)+camera.orthographicSize,11);
        Assert.IsTrue(run.Camp.Stand(hero.transform.position,.3f));
    }
}
