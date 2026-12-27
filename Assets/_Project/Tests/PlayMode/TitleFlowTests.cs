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
using UnityEngine.UI;

public sealed class TitleFlowTests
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

    static IEnumerator AwaitScene(string scene)
    {
        float deadline=Time.realtimeSinceStartup+8;
        while(SceneManager.GetActiveScene().name!=scene && Time.realtimeSinceStartup<deadline)
            yield return null;
        Assert.AreEqual(scene,SceneManager.GetActiveScene().name);
        yield return null;
    }

    [UnityTest]
    public IEnumerator CardTableFontsSurviveTheInterveningTrail()
    {
        yield return SceneManager.LoadSceneAsync("Title");
        yield return SceneManager.LoadSceneAsync("Tutorial");
        yield return SceneManager.LoadSceneAsync("TrialHall");
        yield return null;
        Canvas.ForceUpdateCanvases();
        int visible=0;
        foreach(var label in Object.FindObjectsByType<SceneText>(FindObjectsSortMode.None))
        {
            if(!label.enabled || string.IsNullOrEmpty(label.text)) continue;
            Assert.IsTrue(label.font && label.font.material && label.font.material.mainTexture,label.name);
            if(label.UseDisplay) visible++;
        }
        Assert.GreaterOrEqual(visible,4,"제목과 세 개의 장 번호");
    }

    [UnityTest]
    public IEnumerator AuthoredAppearanceSurvivesStartupAndNavigation()
    {
        yield return SceneManager.LoadSceneAsync("Title");
        yield return null;
        var live=Object.FindFirstObjectByType<TitleFolio>();
        // Edit an inactive scene copy before its first Awake without writing to the asset.
        live.gameObject.SetActive(false);
        var copy=Object.Instantiate(live);
        var root=copy.transform.Find("Frontispiece/Folio");
        var menu=(RectTransform)root.Find("Contents");
        var begin=menu.Find("이야기 시작").GetComponent<Text>();
        var art=root.Find("The keeper").GetComponent<RawImage>();
        var cancel=root.Find("End/돌아가기").GetComponent<Text>();
        var position=menu.anchoredPosition+new Vector2(24,-12);
        menu.anchoredPosition=position;
        begin.text="문을 엽니다";
        begin.color=Color.cyan;
        cancel.text="그대로 읽기";
        art.texture=Texture2D.whiteTexture;
        copy.gameObject.SetActive(true);
        yield return new WaitForSecondsRealtime(.35f);
        yield return Press(Key.DownArrow);
        yield return Press(Key.UpArrow);
        Assert.AreEqual(0,copy.Focus);
        Assert.AreEqual(position,menu.anchoredPosition);
        Assert.AreEqual("문을 엽니다",begin.text);
        Assert.AreEqual(Color.cyan,begin.color);
        Assert.AreEqual(Texture2D.whiteTexture,art.texture);
        Assert.AreEqual(1,copy.GetComponentsInChildren<Canvas>(true).Length);
        yield return Press(Key.Escape);
        StringAssert.Contains("그대로 읽기",cancel.text);
    }

    [UnityTest]
    public IEnumerator StartAndReturnAreDistinctRoutes()
    {
        Assert.AreEqual("Assets/_Project/Scenes/Title.unity",SceneUtility.GetScenePathByBuildIndex(0));
        yield return SceneManager.LoadSceneAsync("Title");
        yield return new WaitForSecondsRealtime(.35f);
        var title=Object.FindFirstObjectByType<TitleFolio>();
        Assert.AreEqual(0,title.Focus);
        yield return Press(Key.DownArrow);
        Assert.AreEqual(title.CanSkip?1:2,title.Focus);
        if(title.CanSkip)yield return Press(Key.DownArrow);
        yield return Press(Key.Enter);
        Assert.IsTrue(title.Configuring);
        yield return Press(Key.Escape);
        Assert.IsFalse(title.Configuring);
        yield return Press(Key.UpArrow);
        if(title.CanSkip)yield return Press(Key.UpArrow);
        yield return Press(Key.Enter);
        yield return AwaitScene("Tutorial");

        TitleFolio.SawTable();
        yield return SceneManager.LoadSceneAsync("Title");
        yield return new WaitForSecondsRealtime(.35f);
        title=Object.FindFirstObjectByType<TitleFolio>();
        Assert.IsTrue(title.CanSkip);
        yield return Press(Key.DownArrow);
        yield return Press(Key.Enter);
        yield return AwaitScene("TrialHall");
        Assert.AreEqual(TrialHall.Moment.Choose,Object.FindFirstObjectByType<TrialHall>().State);
        yield return Press(Key.Escape);
        yield return AwaitScene("Title");
    }

    [UnityTest]
    public IEnumerator FullscreenShortcutDoesNotConfirmTitleOrDrawACard()
    {
        IEnumerator ToggleWindow()
        {
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.LeftAlt,Key.Enter));
            yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return null;
        }
        yield return SceneManager.LoadSceneAsync("Title");
        yield return new WaitForSecondsRealtime(.35f);
        yield return Press(Key.UpArrow);
        Assert.AreEqual(4,Object.FindFirstObjectByType<TitleFolio>().Focus);
        yield return ToggleWindow();
        Assert.IsNull(GameObject.Find("End"));
        yield return Press(Key.Enter);
        Assert.IsNotNull(GameObject.Find("End"));
        yield return Press(Key.Escape);
        yield return SceneManager.LoadSceneAsync("TrialHall");
        yield return null;
        var hall=Object.FindFirstObjectByType<TrialHall>();
        yield return ToggleWindow();
        Assert.AreEqual(TrialHall.Moment.Choose,hall.State);
        Assert.IsEmpty(hall.Deck.Order);
        yield return Press(Key.Enter);
        Assert.AreEqual(1,hall.Deck.Order.Count);
    }

    [UnityTest]
    public IEnumerator QuitPromptRequiresAFreshHorizontalTilt()
    {
        var pad=InputSystem.AddDevice<Gamepad>();
        try
        {
            yield return SceneManager.LoadSceneAsync("Title");
            yield return new WaitForSecondsRealtime(.35f);
            void Tilt(Vector2 direction)=>InputSystem.QueueStateEvent(pad,new GamepadState {leftStick=direction});
            bool Selected(string text)=>System.Array.Exists(
                GameObject.Find("End").GetComponentsInChildren<UnityEngine.UI.Text>(),
                label=>label.text.Contains("‹") && label.text.Contains(text));
            Tilt(Vector2.left);
            yield return Press(Key.Escape);
            Assert.IsTrue(Selected("돌아가기"),"A held stick must not activate Quit on entry.");
            Tilt(Vector2.zero);
            yield return null;
            Tilt(Vector2.left);
            yield return null;
            Assert.IsTrue(Selected("종료"));
            Tilt(Vector2.zero);
            yield return null;
            Tilt(Vector2.right);
            yield return null;
            Assert.IsTrue(Selected("돌아가기"));
            yield return Press(Key.Enter);
            Assert.IsNull(GameObject.Find("End"));
        }
        finally {InputSystem.RemoveDevice(pad);}
    }

    [UnityTest]
    public IEnumerator ForestForfeitDefaultsToContinueAndRestoresTimeOnExit()
    {
        var deck=new TrialDeck(new System.Random(161),true);
        for(int i=0;i<TrialDeck.Required;i++)deck.Draw(i);
        TrialJourney.Begin(deck,true,161);
        yield return SceneManager.LoadSceneAsync("Run");
        yield return null;
        yield return new WaitForSeconds(3.65f);
        var run=Object.FindFirstObjectByType<ZoneRun>();
        var hero=Object.FindFirstObjectByType<Player>();
        for(int i=0;i<50;i++)yield return null;
        yield return Press(Key.Escape);
        Assert.IsTrue(run.CampMenuOpen);
        Assert.IsTrue(hero.InStory);
        Assert.IsNull(GameObject.Find("Choose steel"));
        yield return Press(Key.Enter);
        yield return null;
        Assert.IsFalse(run.CampMenuOpen);
        Assert.IsFalse(hero.InStory);
        Assert.IsNull(GameObject.Find("Choose steel"));
        Assert.AreEqual(1,Time.timeScale);
        yield return CottageFixture.Equip(2);
        Assert.AreEqual(2,hero.BladeStyle);
        hero.transform.position=ZoneRun.CottageExit;
        for(int i=0;i<24;i++)yield return null;
        Assert.IsFalse(run.InCottage);
        yield return Press(Key.Escape);
        Assert.IsTrue(run.CampMenuOpen);
        yield return Press(Key.M);
        Assert.IsTrue(run.MapOpen);
        Assert.IsFalse(run.CampMenuOpen);
        yield return Press(Key.Escape);
        yield return null;
        Assert.IsFalse(run.MapOpen);
        yield return Press(Key.Escape);
        yield return Press(Key.UpArrow);
        yield return Press(Key.Enter);
        Assert.IsTrue(run.CampMenuOpen);
        Assert.AreEqual(0,Time.timeScale);
        yield return Press(Key.Enter);
        Assert.IsFalse(run.CampMenuOpen);
        Assert.AreEqual(1,Time.timeScale);
        Assert.AreEqual(2,hero.BladeStyle);
        yield return Press(Key.Escape);
        yield return Press(Key.UpArrow);
        yield return Press(Key.Enter);
        yield return Press(Key.DownArrow);
        yield return Press(Key.Enter);
        yield return AwaitScene("Title");
        Assert.IsNull(TrialJourney.Current);
        Assert.AreEqual(1,Time.timeScale);
    }
}
