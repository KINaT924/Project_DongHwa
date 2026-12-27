using System.Collections;
using DongHwa.Hub;
using DongHwa.Common;
using DongHwa.Tutorial;
using DongHwa.Zone;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class PrologueTests
{
    InputSettings original, settings;
    Keyboard keyboard;
    Gamepad pad;
    Mouse mouse;
    float scale, delta;

    [UnitySetUp]
    public IEnumerator SetUp()
    {
        scale = Time.timeScale;
        delta = Time.captureDeltaTime;
        Time.timeScale = 4;
        Time.captureDeltaTime = 1f / 60;
        original = InputSystem.settings;
        settings = Object.Instantiate(original);
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        InputSystem.settings = settings;
        keyboard = InputSystem.AddDevice<Keyboard>();
        pad = InputSystem.AddDevice<Gamepad>();
        mouse = InputSystem.AddDevice<Mouse>();
        yield return SceneManager.LoadSceneAsync("Tutorial");
        yield return null;
    }

    [UnityTearDown]
    public IEnumerator TearDown()
    {
        InputSystem.RemoveDevice(keyboard);
        InputSystem.RemoveDevice(pad);
        InputSystem.RemoveDevice(mouse);
        InputSystem.settings = original;
        Object.Destroy(settings);
        Time.timeScale = scale;
        Time.captureDeltaTime = delta;
        yield return SceneManager.LoadSceneAsync("TrialHall");
    }

    [Test]
    public void SceneFrameStaysCenteredWhenChangingAspect()
    {
        Assert.AreEqual(new Rect(0, 0, 1, 1), StoryViewport.Fit(1280, 720));
        Assert.AreEqual(new Rect(0, .125f, 1, .75f), StoryViewport.Fit(1024, 768));
        var wide = StoryViewport.Fit(1680, 720);
        Assert.AreEqual(1280, wide.width * 1680, .01f);
        Assert.AreEqual(200, wide.x * 1680, .01f);
        Assert.AreEqual(1, wide.height);
    }

    IEnumerator Press(Key key)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null;
    }

    static RectTransform Card(int number) => GameObject.Find("Card " + number).GetComponent<RectTransform>();
    static Vector2 Center(RectTransform element) => RectTransformUtility.WorldToScreenPoint(null, element.position);

    void Point(Vector2 position, bool click = false) =>
        InputSystem.QueueStateEvent(mouse, new MouseState { position = position }.WithButton(MouseButton.Left, click));

    IEnumerator Click(Vector2 position)
    {
        Point(position, true);
        yield return null;
        Point(position);
        yield return null;
    }

    IEnumerator SkipToCards()
    {
        yield return Press(Key.Space);
        yield return WaitForHall();
        yield return Press(Key.Escape);
        yield return Expect(Object.FindFirstObjectByType<TrialHall>(), TrialHall.Moment.Choose);
        Canvas.ForceUpdateCanvases();
    }

    static IEnumerator WaitForHall()
    {
        float timeout = Time.time + 32;
        while (SceneManager.GetActiveScene().name != "TrialHall" && Time.time < timeout)
            yield return null;
        yield return null;
        Assert.AreEqual("TrialHall", SceneManager.GetActiveScene().name);
    }

    static IEnumerator Expect(TrialHall hall, TrialHall.Moment state)
    {
        float timeout = Time.time + 40;
        while (hall.State != state && Time.time < timeout) yield return null;
        Assert.AreEqual(state, hall.State);
    }

    static void ExpectGraphic(GameObject panel)
    {
        Assert.IsNotNull(panel);
        var renderer = panel.GetComponent<CanvasRenderer>();
        Assert.IsNotNull(renderer);
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
        Canvas.ForceUpdateCanvases();
        Assert.IsFalse(renderer.cull);
        Assert.IsNotNull(renderer.GetMesh());
        Assert.Greater(renderer.GetMesh().vertexCount, 4);
    }

    static void ExpectSpeech(string words, bool upper)
    {
        var speech = GameObject.Find("Speech");
        ExpectGraphic(speech);
        var bubble = speech.GetComponent<RectTransform>();
        Assert.AreEqual(upper, bubble.anchoredPosition.y > 0);
        Assert.LessOrEqual(Mathf.Abs(bubble.anchoredPosition.x) + bubble.rect.width / 2, 640);
        var line = speech.GetComponentInChildren<Text>();
        StringAssert.Contains(words, line.text);
        Assert.Less(line.preferredWidth, bubble.rect.width);
        Assert.IsNull(GameObject.Find("Dialogue"));
    }

    [UnityTest]
    public IEnumerator SilentEntrance_NarrowGate_WakesHealed_OperatorDeals()
    {
        yield return new WaitForSeconds(1.1f);
        var intro=Object.FindFirstObjectByType<TutorialIntro>();
        Assert.IsNotNull(intro);
        Assert.IsNull(GameObject.Find("Pursuer"));
        var hero=GameObject.Find("Hero").GetComponent<SpriteRenderer>();
        StringAssert.StartsWith("DH_Heroine_InjuredWalk152_N_", hero.sprite.name);
        int opened=0;
        bool stagger=false, surprise=false, push=false, squeeze=false, crossing=false;
        float deadline=Time.time+28;
        while(intro && Time.time<deadline)
        {
            string pose=hero.sprite.name;
            stagger|=intro.State==TutorialIntro.Moment.Trail && pose=="DH_Heroine_InjuredStagger152_N_11";
            surprise|=intro.State==TutorialIntro.Moment.Discovery && pose=="DH_Heroine_InjuredIdle152_N_00";
            push|=intro.State==TutorialIntro.Moment.Push && pose=="DH_Heroine_GatePush152_N_15";
            squeeze|=intro.State==TutorialIntro.Moment.Squeeze && pose.StartsWith("DH_Heroine_InjuredWalk152_N_");
            if (intro.State == TutorialIntro.Moment.Squeeze)
            {
                Assert.Less(GameObject.Find("Fade").GetComponent<Image>().color.a, .35f);
                if (Camera.main.orthographicSize < 2.95f && GameObject.Find("Vision"))
                {
                    crossing = true;
                    Assert.Less(Mathf.Abs(Camera.main.transform.position.x - hero.transform.position.x), .08f,
                        "keep the heroine in sight between the leaves");
                }
            }
            opened=Mathf.Max(opened,intro.GateOpening);
            yield return null;
        }
        Assert.IsTrue(stagger, "stumble on the trail");
        Assert.IsTrue(surprise, "pause on discovering the gate");
        Assert.IsTrue(push, "full effort on the second push");
        Assert.IsTrue(squeeze, "limp through the narrow opening");
        Assert.IsTrue(crossing, "push through the doorway without an early cut to black");
        Assert.That(opened,Is.InRange(10,22));
        yield return WaitForHall();
        var hall=Object.FindFirstObjectByType<TrialHall>();
        hero=GameObject.Find("Hero").GetComponent<SpriteRenderer>();
        var fade=GameObject.Find("Fade").GetComponent<Image>();
        Assert.AreEqual(TrialHall.Moment.Collapse, hall.State);
        Assert.That(fade.color.a, Is.InRange(.25f, .95f));
        Assert.IsNotNull(GameObject.Find("Vision"));
        Assert.Less(Camera.main.orthographicSize, 3);
        yield return Expect(hall,TrialHall.Moment.Blackout);
        float blackout=Time.time;
        Assert.AreEqual(Color.black, fade.color);
        Assert.IsFalse(hall.Healed);
        Assert.AreEqual("Fall152_13",hero.sprite.name);
        Assert.AreEqual("HeroCollapse152",hero.sprite.texture.name);
        Assert.AreEqual(FilterMode.Point,hero.sprite.texture.filterMode);
        Assert.AreEqual(83.2f,hero.sprite.pixelsPerUnit,.001f);
        Assert.AreEqual(new Rect(13*152,152,152,152),hero.sprite.rect);
        while (hall.State == TrialHall.Moment.Blackout && Time.time - blackout < 4)
        {
            Assert.AreEqual(Color.black, fade.color);
            yield return null;
        }
        Assert.AreEqual(TrialHall.Moment.Wake, hall.State);
        Assert.That(Time.time - blackout, Is.InRange(2.8f, 3.2f), "three seconds fully black");
        Assert.IsTrue(hall.Healed);
        Assert.AreEqual("Rise152_13",hero.sprite.name);
        Assert.AreEqual(new Rect(13*152,0,152,152),hero.sprite.rect);
        Assert.IsNull(GameObject.Find("LoreTablet"));
        yield return new WaitForSeconds(2.7f);
        ExpectGraphic(GameObject.Find("Vision"));
        Assert.AreEqual(0, fade.color.a, .001f);
        ExpectSpeech("상처", true);
        yield return Expect(hall,TrialHall.Moment.Call);
        yield return new WaitForSeconds(1.28f);
        ExpectSpeech("이봐. 정신이 드나?", true);
        Assert.IsNull(GameObject.Find("Vision"));
        Assert.AreEqual(5.625f, Camera.main.orthographicSize, .001f);
        Assert.IsNotNull(GameObject.Find("Candlelight"));
        var flame = GameObject.Find("Flame").transform;
        var initial = flame.localScale;
        bool flickered = false;
        for (int i = 0; i < 6; i++)
        {
            yield return null;
            flickered |= flame.localScale != initial;
        }
        Assert.IsTrue(flickered);
        yield return Expect(hall,TrialHall.Moment.Explain);
        Assert.AreEqual("Heroine_Idle152_N",hero.sprite.name);
        yield return new WaitForSeconds(.25f);
        ExpectSpeech("제 팔", false);
        yield return Press(Key.Enter);
        yield return new WaitForSeconds(.25f);
        ExpectSpeech("운영자", true);
        Assert.AreEqual(0, hall.Deck.Order.Count, "advancing a line must not draw a card");
        yield return Expect(hall,TrialHall.Moment.Choose);
        Assert.IsNull(GameObject.Find("Speech"));
        Assert.IsNull(GameObject.Find("Advance hint"));
        Assert.IsNotNull(GameObject.Find("Card 6"));
        Assert.AreEqual(0,hall.Deck.Order.Count);
    }

    [UnityTest]
    public IEnumerator OnePressAdvancesOneLine_DealFinishesBeforeSelection()
    {
        StringAssert.Contains("대화로", GameObject.Find("Skip hint").GetComponent<Text>().text);
        yield return Press(Key.Space);
        yield return WaitForHall();
        var hall = Object.FindFirstObjectByType<TrialHall>();
        StringAssert.Contains("카드 선택으로", GameObject.Find("Skip hint").GetComponent<Text>().text);
        yield return new WaitForSeconds(.25f);
        ExpectSpeech("제 팔", false);
        InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.South));
        yield return new WaitForSeconds(.7f);
        ExpectSpeech("운영자", true);
        InputSystem.QueueStateEvent(pad, new GamepadState());
        yield return Click(Center(Card(6)));
        yield return new WaitForSeconds(.25f);
        ExpectSpeech("돌아갈게요", false);
        yield return Press(Key.F);
        yield return new WaitForSeconds(.25f);
        ExpectSpeech("나가는 길", true);
        foreach (var words in new[] { "동화 한 편", "주인공과", "그 아이들", "마지막 시련", "세 장을 뽑게" })
        {
            yield return Press(Key.Enter);
            yield return new WaitForSeconds(.25f);
            ExpectSpeech(words, words != "그 아이들");
            Assert.Less(Mathf.Abs(Card(6).anchoredPosition.x), 5, "no fan during the explanation");
        }
        yield return Press(Key.Enter);
        yield return new WaitForSeconds(.12f);
        Assert.AreEqual(TrialHall.Moment.Explain, hall.State);
        Assert.Greater(Card(6).anchoredPosition.x, 0, "the top card is moving");
        Assert.Greater(Card(1).anchoredPosition.x, -235, "do not snap to the last frame");
        yield return Expect(hall, TrialHall.Moment.Choose);
        Assert.AreEqual(-235, Card(1).anchoredPosition.x, .01f);
        Assert.AreEqual(0, hall.Deck.Order.Count);
    }

    [UnityTest]
    public IEnumerator ReturnLabelAcceptsTheMouseDuringDraft()
    {
        yield return SkipToCards();
        var button=GameObject.Find("Return").GetComponent<RectTransform>();
        yield return Click(Center(button));
        float end=Time.realtimeSinceStartup+4;
        while(SceneManager.GetActiveScene().name!="Title" && Time.realtimeSinceStartup<end)
            yield return null;
        Assert.AreEqual("Title",SceneManager.GetActiveScene().name);
    }

    [UnityTest]
    public IEnumerator AllStartingPositionsRequireASeparateEntryPress()
    {
        yield return SkipToCards();
        for(int first=1; first<=TrialDeck.Cards; first++)
        {
            if(first>1)
            {
                yield return SceneManager.LoadSceneAsync("TrialHall");
                yield return null;
                Canvas.ForceUpdateCanvases();
            }
            var hall=Object.FindFirstObjectByType<TrialHall>();
            yield return Click(Center(Card(first)));
            yield return Expect(hall,TrialHall.Moment.Choose);
            Assert.IsFalse(hall.Deck.Available(first-1));
            Assert.AreEqual(StoryId.RedHood,hall.Deck.Order[0]);
            yield return Press(Key.Enter);
            yield return Expect(hall,TrialHall.Moment.Choose);
            InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.South));
            yield return null;
            yield return Expect(hall,TrialHall.Moment.Ready);
            yield return new WaitForSeconds(.35f);
            Assert.AreEqual(TrialHall.Moment.Ready,hall.State);
            Assert.IsNull(TrialJourney.Current);
            Assert.AreEqual(3,new System.Collections.Generic.HashSet<StoryId>(hall.Deck.Order).Count);
            InputSystem.QueueStateEvent(pad,new GamepadState());
            yield return null;
        }
    }

    [UnityTest]
    public IEnumerator PrintedHandMatchesTheJourneyEvenWhenDrawnRightToLeft()
    {
        yield return SkipToCards();
        var hall=Object.FindFirstObjectByType<TrialHall>();
        var faces=Resources.Load<Texture2D>("VelvetFaces");
        var back=Resources.Load<Texture2D>("VelvetBack");
        RawImage Art(int number)=>Card(number).Find("Face").GetComponent<RawImage>();
        for(int i=1;i<=6;i++) Assert.AreSame(back,Art(i).texture);
        int[] picks={6,4,1};
        for(int i=0;i<picks.Length;i++)
        {
            yield return Click(Center(Card(picks[i])));
            yield return Expect(hall,i==2?TrialHall.Moment.Ready:TrialHall.Moment.Choose);
            int id=(int)hall.Deck.Order[i];
            var print=Art(picks[i]);
            Assert.AreSame(faces,print.texture);
            Assert.AreEqual(id%3,Mathf.FloorToInt(print.uvRect.center.x*3));
            Assert.AreEqual(id/3,Mathf.FloorToInt((1-print.uvRect.center.y)*2));
            Assert.AreSame(back,Art(3).texture);
        }
        Assert.AreEqual(StoryId.RedHood,hall.Deck.Order[0]);
        Assert.Less(Center(Card(6)).x,Center(Card(4)).x);
        Assert.Less(Center(Card(4)).x,Center(Card(1)).x);
    }

    [UnityTest]
    public IEnumerator CursorMovedDuringFlip_FocusesHoveredBack_EntryRequiresFreshClick()
    {
        yield return SkipToCards();
        var hall = Object.FindFirstObjectByType<TrialHall>();
        Vector2 fifth = Center(Card(5));
        Point(Center(Card(1)), true);
        yield return null;
        Assert.AreEqual(TrialHall.Moment.Reveal, hall.State);
        Point(fifth);
        yield return null;
        yield return Click(fifth);
        yield return Expect(hall, TrialHall.Moment.Choose);
        Assert.AreEqual(1, hall.Deck.Order.Count, "ignore clicks during the flip");
        Assert.Greater(Card(5).localScale.x, 1);
        yield return Press(Key.Enter);
        Assert.IsFalse(hall.Deck.Available(4));
        Assert.IsTrue(hall.Deck.Available(1));
        yield return Expect(hall, TrialHall.Moment.Choose);
        yield return Click(Center(Card(4)));
        yield return Expect(hall, TrialHall.Moment.Ready);
        var button = GameObject.Find("Enter").GetComponent<Image>();
        Color normal = button.color;
        Point(Center(button.rectTransform));
        yield return null;
        Assert.AreNotEqual(normal, button.color);
        yield return Click(Center(Card(2)));
        Assert.AreEqual(normal, button.color);
        Assert.AreEqual(TrialHall.Moment.Ready, hall.State);
        yield return Click(Center(button.rectTransform));
        Assert.AreEqual(TrialHall.Moment.Enter, hall.State);
    }

    [UnityTest]
    public IEnumerator StickReversesWithoutNeutral_ThenRepeatsPastTheEdge()
    {
        yield return SkipToCards();
        Vector2 parked = Center(Card(1));
        Point(parked);
        yield return null;
        InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = Vector2.right });
        yield return null;
        Assert.Greater(Card(2).localScale.x, 1);
        Point(parked + Vector2.right);
        yield return null;
        Assert.Greater(Card(2).localScale.x, 1, "one pixel of drift must not steal focus");
        InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = Vector2.left });
        yield return null;
        Assert.Greater(Card(1).localScale.x, 1);
        float limit = Time.unscaledTime + .55f;
        while (Card(6).localScale.x < 1.1f && Time.unscaledTime < limit) yield return null;
        Assert.Greater(Card(6).localScale.x, 1);
        InputSystem.QueueStateEvent(pad, new GamepadState());
        yield return null;
    }

    [UnityTest]
    public IEnumerator Skip_ThreeDifferentBacks_EnterAndLose_ReturnsToFreshDraft()
    {
        yield return Press(Key.Space);
        yield return WaitForHall();
        var hall=Object.FindFirstObjectByType<TrialHall>();
        yield return Expect(hall,TrialHall.Moment.Explain);
        yield return Press(Key.Escape);
        Assert.IsTrue(hall.Healed);
        yield return Expect(hall,TrialHall.Moment.Choose);
        yield return Press(Key.LeftArrow);
        for(int i=0;i<3;i++)
        {
            yield return Press(Key.Enter);
            Assert.AreEqual(i+1,hall.Deck.Order.Count);
            yield return Expect(hall,i==2?TrialHall.Moment.Ready:TrialHall.Moment.Choose);
        }
        Assert.IsFalse(hall.Deck.Available(5));
        Assert.AreEqual(StoryId.RedHood,hall.Deck.Order[0]);
        InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.South));
        yield return null;
        InputSystem.QueueStateEvent(pad,new GamepadState());
        float until=Time.time+10;
        while(SceneManager.GetActiveScene().name!="Run" && Time.time<until)yield return null;
        yield return null;
        var player=Object.FindFirstObjectByType<Player>();
        Assert.IsNotNull(player);
        Assert.IsTrue(player.InStory && !player.Transformed);
        Assert.IsTrue(Object.FindFirstObjectByType<ZoneRun>().InCottage);
        Assert.IsTrue(player.HoodDown);
        var body=player.transform.Find("Body").GetComponent<SpriteRenderer>();
        Assert.AreEqual("Gait00",body.sprite.texture.name);
        yield return CottageFixture.Equip();
        Assert.AreEqual("Gait40",body.sprite.texture.name);
        Assert.IsTrue(TrialJourney.Current.Demo);
        player.TakeHit(9999,Vector2.zero);
        yield return WaitForHall();
        hall=Object.FindFirstObjectByType<TrialHall>();
        Assert.AreEqual(TrialHall.Moment.Choose,hall.State);
        Assert.IsNull(TrialJourney.Current);
        Assert.AreEqual(0,hall.Deck.Order.Count);
    }

    [UnityTest]
    public IEnumerator SkipWhileUnconscious_RestoresHealedBodyAndBriefing()
    {
        yield return WaitForHall();
        var hall=Object.FindFirstObjectByType<TrialHall>();
        yield return Expect(hall,TrialHall.Moment.Blackout);
        yield return Press(Key.Escape);
        Assert.IsTrue(hall.Healed);
        Assert.AreEqual(TrialHall.Moment.Explain,hall.State);
        Assert.IsNull(GameObject.Find("Vision"));
        Assert.AreEqual(5.625f, Camera.main.orthographicSize, .001f);
        Assert.AreEqual(0, GameObject.Find("Fade").GetComponent<Image>().color.a);
        Assert.AreEqual("Heroine_Idle152_N",GameObject.Find("Hero").GetComponent<SpriteRenderer>().sprite.name);
        yield return Press(Key.Space);
        Assert.AreEqual(TrialHall.Moment.Choose,hall.State);
    }
}
