using System.Collections;
using DongHwa.Common;
using DongHwa.Hub;
using DongHwa.Zone;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public sealed class CottageTests
{
    Keyboard keyboard;
    InputSettings original, local;
    float delta, scale;

    [SetUp]
    public void SetUp()
    {
        original=InputSystem.settings;
        local=Object.Instantiate(original);
        local.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
        local.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        InputSystem.settings=local;
        keyboard=InputSystem.AddDevice<Keyboard>();
        delta=Time.captureDeltaTime;
        scale=Time.timeScale;
        Time.timeScale=1;
        Time.captureDeltaTime=1f/30;
        TrialJourney.Reset();
    }

    [UnityTearDown]
    public IEnumerator Restore()
    {
        TrialJourney.Reset();
        yield return SceneManager.LoadSceneAsync("TrialHall");
        InputSystem.RemoveDevice(keyboard);
        InputSystem.settings=original;
        Object.Destroy(local);
        Time.captureDeltaTime=delta;
        Time.timeScale=scale;
    }

    IEnumerator Press(Key key)
    {
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
        yield return null;
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
        yield return null;
    }
    [UnityTest]
    public IEnumerator WakeDiscoverCancelConfirmAndLeave()
    {
        yield return SceneManager.LoadSceneAsync("Run");
        yield return null;
        var hero=Object.FindFirstObjectByType<Player>();
        var run=Object.FindFirstObjectByType<ZoneRun>();
        Assert.IsTrue(hero.InStory && !hero.Transformed);
        Assert.IsTrue(GameObject.Find("Closed eyes").GetComponent<SpriteRenderer>().enabled);
        Assert.IsNull(GameObject.Find("Sword trace"));
        Assert.IsNull(Resources.Load<Texture2D>("CottageMemory"));
        bool discovered=false;
        for(int i=0;i<120 && hero.InStory;i++)
        {
            discovered|=GameObject.Find("Discovery").GetComponent<SpriteRenderer>().enabled;
            yield return null;
        }
        Assert.IsTrue(discovered && !hero.InStory);
        yield return null;
        var hint=System.Array.Find(Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None),
            label=>label.isActiveAndEnabled && label.text.Contains("위쪽 제단으로 다가가세요"));
        Assert.IsNotNull(hint);
        Assert.IsTrue(hint.text.StartsWith("[") && hint.text.IndexOf(']')>1);
        Assert.Less(hint.rectTransform.anchoredPosition.y+hint.rectTransform.rect.height*.5f,-250f);
        Assert.IsFalse(hero.SelectSlot(0,true));
        hero.transform.position=ZoneRun.CottageExit;
        yield return null;
        Assert.IsTrue(run.InCottage);
        hero.transform.position=ZoneRun.AltarFront;
        yield return Press(Key.F);
        Assert.IsNotNull(GameObject.Find("Choose steel"));
        yield return Press(Key.Escape);
        Assert.IsFalse(run.CampMenuOpen || hero.InStory || hero.Transformed);
        yield return Press(Key.F);
        yield return Press(Key.RightArrow);
        yield return Press(Key.F);
        Assert.IsTrue(hero.InStory);
        yield return new WaitForSeconds(.8f);
        Assert.Less(Camera.main.orthographicSize,2);
        Assert.IsFalse(hero.Transformed);
        yield return new WaitForSeconds(1);
        Assert.IsTrue(hero.Transformed && hero.InStory);
        yield return new WaitForSeconds(1.4f);
        Assert.IsNull(GameObject.Find("Cottage altar"));
        Assert.AreEqual(5.625f,Camera.main.orthographicSize);
        Assert.IsFalse(hero.InStory);
        yield return Press(Key.X);
        yield return Press(Key.Z);
        yield return Press(Key.F);
        hero.ChooseBlade(1);
        Assert.AreEqual(2,hero.BladeStyle);
        Assert.IsNull(GameObject.Find("Choose steel"));
        hero.transform.position=ZoneRun.CottageExit;
        yield return null;
        Assert.IsFalse(run.InCottage);
        yield return Press(Key.Digit1);
        Assert.IsFalse(hero.Transformed);
        yield return Press(Key.Digit1);
        Assert.IsTrue(hero.Transformed);
        Assert.AreEqual(2,hero.BladeStyle);
    }

    [UnityTest]
    public IEnumerator AltEnterCannotVisitOrCommitAnOffering()
    {
        IEnumerator ToggleWindow()
        {
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.RightAlt,Key.Enter));
            yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return null;
        }
        yield return SceneManager.LoadSceneAsync("Run");
        yield return new WaitForSeconds(3.7f);
        var hero=Object.FindFirstObjectByType<Player>();
        hero.transform.position=ZoneRun.AltarFront;
        yield return ToggleWindow();
        Assert.IsNull(GameObject.Find("Choose steel"));
        yield return Press(Key.Enter);
        Assert.IsNotNull(GameObject.Find("Choose steel"));
        yield return ToggleWindow();
        Assert.IsNotNull(GameObject.Find("Choose steel"));
        yield return Press(Key.Enter);
        Assert.IsNull(GameObject.Find("Choose steel"));
        Assert.IsTrue(hero.InStory);
    }

    [UnityTest]
    public IEnumerator NorthExitGuideSurvivesPauseOnlyInsideTheCottage()
    {
        yield return SceneManager.LoadSceneAsync("Run");
        yield return null;
        var ui=GameObject.Find("Cottage UI");
        UnityEngine.UI.Text Guide()=>System.Array.Find(ui.GetComponentsInChildren<UnityEngine.UI.Text>(),
            t=>t.isActiveAndEnabled && t.text=="북쪽 가시 문으로 나가기");
        Assert.IsNull(Guide());
        yield return CottageFixture.Equip();
        Assert.IsNotNull(Guide());
        yield return Press(Key.Escape);
        Assert.IsNull(Guide());
        yield return Press(Key.Escape);
        yield return null;
        Assert.IsNotNull(Guide());
        Object.FindFirstObjectByType<Player>().transform.position=ZoneRun.CottageExit;
        yield return null;
        yield return null;
        Assert.IsFalse(Object.FindFirstObjectByType<ZoneRun>().InCottage);
        Assert.IsNull(Guide());
    }

    [UnityTest]
    public IEnumerator ClickSelectsGreatswordWithoutStartingAnAttack()
    {
        var mouse=InputSystem.AddDevice<Mouse>();
        try
        {
            yield return SceneManager.LoadSceneAsync("Run");
            yield return new WaitForSeconds(3.7f);
            var hero=Object.FindFirstObjectByType<Player>();
            hero.transform.position=ZoneRun.AltarFront;
            yield return Press(Key.Enter);
            Canvas.ForceUpdateCanvases();
            var panel=GameObject.Find("Choose steel").transform;
            var tab=(RectTransform)panel.Find("Velvet/Blade choice");
            var canvas=tab.GetComponentInParent<Canvas>();
            var cam=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
            var state=new MouseState {position=RectTransformUtility.WorldToScreenPoint(cam,tab.position)};
            InputSystem.QueueStateEvent(mouse,state.WithButton(MouseButton.Left));
            yield return new WaitForSeconds(2);
            Assert.IsTrue(hero.InStory && hero.Transformed);
            Assert.AreEqual("Gait40",hero.transform.Find("Body").GetComponent<SpriteRenderer>().sprite.texture.name);
            yield return new WaitForSeconds(1.3f);
            Assert.IsFalse(hero.InStory);
            Assert.AreEqual(0,hero.BladeStyle);
            Assert.AreEqual(Player.ActionState.Free,hero.State);
            InputSystem.QueueStateEvent(mouse,state);
            yield return null;
        }
        finally {InputSystem.RemoveDevice(mouse);}
    }

    [UnityTest]
    public IEnumerator ShoulderRequiresFreshPressAndLocksRapier()
    {
        var pad=InputSystem.AddDevice<Gamepad>();
        try
        {
            yield return SceneManager.LoadSceneAsync("Run");
            yield return new WaitForSeconds(3.7f);
            var hero=Object.FindFirstObjectByType<Player>();
            hero.transform.position=ZoneRun.AltarFront+Vector2.left*1.5f;
            void Send(GamepadState state)=>InputSystem.QueueStateEvent(pad,state);
            Send(new GamepadState().WithButton(GamepadButton.RightShoulder));
            yield return new WaitForSeconds(.24f);
            Assert.IsNotNull(GameObject.Find("Choose steel"));
            Send(new GamepadState().WithButton(GamepadButton.DpadRight));
            yield return null;
            Send(default);
            yield return null;
            Send(new GamepadState().WithButton(GamepadButton.South));
            yield return null;
            Send(default);
            yield return new WaitForSeconds(3.2f);
            Assert.IsTrue(hero.Transformed && !hero.InStory);
            Send(new GamepadState().WithButton(GamepadButton.LeftShoulder));
            yield return null;
            Assert.AreEqual(1,hero.BladeStyle);
        }
        finally {InputSystem.RemoveDevice(pad);}
    }
}

// Combat fixtures start in the cottage after a real offering, with the same
// idle position and clock settings as their original combat measurements.
internal static class CottageFixture
{
    public static IEnumerator Equip(int blade=0)
    {
        var player=Object.FindFirstObjectByType<Player>();
        if(player.Transformed)yield break;
        float step=Time.captureDeltaTime, scale=Time.timeScale;
        var original=InputSystem.settings;
        var local=Object.Instantiate(original);
        local.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
        local.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        InputSystem.settings=local;
        var keys=InputSystem.AddDevice<Keyboard>();
        try
        {
            Time.captureDeltaTime=.1f;
            Time.timeScale=3;
            for(int i=0;i<24 && player.InStory;i++)yield return null;
            Assert.IsFalse(player.InStory);
            player.transform.position=ZoneRun.AltarFront+Vector2.right*(blade-1)*1.5f;
            for(int i=0;i<2;i++)
            {
                InputSystem.QueueStateEvent(keys,new KeyboardState(Key.F));
                yield return null;
                InputSystem.QueueStateEvent(keys,new KeyboardState());
                yield return null;
            }
            for(int i=0;i<24 && player.InStory;i++)yield return null;
            Assert.IsTrue(player.Transformed && !player.InStory,"제단 동화");
            Assert.AreEqual(blade,player.BladeStyle);
            player.transform.position=new Vector2(0,-1.15f);
        }
        finally
        {
            InputSystem.RemoveDevice(keys);
            InputSystem.settings=original;
            Object.Destroy(local);
            Time.timeScale=scale;
            Time.captureDeltaTime=step;
        }
        yield return null;
    }
}
