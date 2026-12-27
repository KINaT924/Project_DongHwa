using System.Collections;
using System.IO;
using DongHwa.Common;
using DongHwa.Zone;
using DongHwa.Hub;
using UnityEngine.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class RunEndTests
{
    string directory;
    float oldScale, oldDelta;
    SaveStore saves;
    Player player;
    Enemy boss;
    ZoneRun zone;
    InputSettings original,local;
    Keyboard keys;
    Mouse mouse;
    Gamepad pad;

    [UnitySetUp]
    public IEnumerator ReachBoss()
    {
        TrialJourney.Reset();
        original=InputSystem.settings;
        local=Object.Instantiate(original);
        local.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
        local.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        InputSystem.settings=local;
        oldScale = Time.timeScale;
        oldDelta = Time.captureDeltaTime;
        Time.timeScale = 8;
        Time.captureDeltaTime = 1f / 60;
        directory = Path.Combine(Application.temporaryCachePath, "DongHwa-" + System.Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        saves = new SaveStore(directory);

        yield return SceneManager.LoadSceneAsync("Run");
        yield return null;
        yield return CottageFixture.Equip();
        keys=InputSystem.AddDevice<Keyboard>();
        zone = Object.FindFirstObjectByType<ZoneRun>();
        zone.Saves = saves;
        player = Object.FindFirstObjectByType<Player>();
        player.transform.position=ZoneRun.CottageExit;
        yield return null;
        yield return null;
        Assert.IsFalse(zone.InCottage);
        Assert.IsTrue(player.Transformed);
        // Skip only the randomized route. Let the real room spawn and bind the king.
        var enter=typeof(ZoneRun).GetMethod("EnterRoom",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        enter.Invoke(zone,new object[]{zone.Map.Boss,-1});
        for(int i=0;i<300 && !boss;i++)
        {
            yield return null;
            boss=Enemy.Alive.Find(e=>e && e.King);
        }
        Assert.IsNotNull(boss);
        yield return new WaitForSeconds(2);
    }

    [UnityTearDown]
    public IEnumerator CleanUp()
    {
        Time.timeScale = oldScale;
        Time.captureDeltaTime = oldDelta;
        if (SceneManager.GetActiveScene().name == "Run")
            yield return SceneManager.LoadSceneAsync("TrialHall");
        if(keys!=null)InputSystem.RemoveDevice(keys);
        if(mouse!=null)InputSystem.RemoveDevice(mouse);
        if(pad!=null)InputSystem.RemoveDevice(pad);
        InputSystem.settings=original;
        Object.Destroy(local);
        TrialJourney.Reset();
        if (directory != null && Directory.Exists(directory)) Directory.Delete(directory, true);
    }

    IEnumerator Tap(Key key)
    {
        InputSystem.QueueStateEvent(keys,new KeyboardState(key));
        yield return null;
        InputSystem.QueueStateEvent(keys,new KeyboardState());
        yield return null;
    }

    IEnumerator Pad(GamepadButton button)
    {
        InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(button));
        yield return null;
        InputSystem.QueueStateEvent(pad,new GamepadState());
        yield return null;
    }

    IEnumerator Click(int id)
    {
        var target=GameObject.Find("Option "+id).GetComponent<RectTransform>();
        var point=RectTransformUtility.WorldToScreenPoint(null,target.position);
        InputSystem.QueueStateEvent(mouse,new MouseState{position=point}.WithButton(MouseButton.Left));
        yield return null;
        InputSystem.QueueStateEvent(mouse,new MouseState{position=point});
        yield return null;
    }

    IEnumerator Results()
    {
        for(int i=0;i<240 && zone && !zone.ResultsOpen;i++)yield return null;
        Assert.IsTrue(zone && zone.ResultsOpen);
        Assert.AreEqual(0,zone.ResultFocus);
        Assert.AreEqual(TrialResult.DemoClear,TrialJourney.Current.Outcome);
        Assert.IsNull(GameObject.Find("Sword farewell"));
        Assert.IsFalse(player.Transformed);
        Assert.AreEqual(1,System.Array.FindAll(Object.FindObjectsByType<CanvasGroup>(FindObjectsSortMode.None),
            group=>group.name=="Results").Length);
    }

    static void Shown(string words)
    {
        Assert.IsTrue(System.Array.Exists(GameObject.Find("Demo ending").GetComponentsInChildren<Text>(),
            label=>label.text==words),"missing result "+words);
    }

    IEnumerator ExpectReturn()
    {
        float limit = Time.realtimeSinceStartup + 15;
        while (SceneManager.GetActiveScene().name == "Run" && Time.realtimeSinceStartup < limit)
            yield return null;
        Assert.AreEqual("TrialHall", SceneManager.GetActiveScene().name);
    }

    [UnityTest]
    public IEnumerator SpiritRisesFromBladeNodsAndReturnsToOriginalHeroInArena()
    {
        var camera=Camera.main;
        float zoom=camera.orthographicSize;
        boss.TakeHit(9999,Vector2.zero);
        yield return new WaitForSeconds(3.34f);
        var sword=GameObject.Find("Last weapon").GetComponent<SpriteRenderer>();
        var ghost=GameObject.Find("Silver remnant").GetComponent<SpriteRenderer>();
        Assert.IsNull(ghost.GetComponentInParent<Canvas>());
        Assert.IsTrue(sword.enabled && ghost.enabled);
        Assert.AreEqual("대검",sword.sprite.name);
        Assert.AreEqual(sword.transform.position.x,ghost.transform.position.x,.04f);
        Assert.Greater(ghost.transform.position.y,sword.transform.position.y);
        Assert.AreSame(player.BaseCharacter,player.Character);
        Assert.AreEqual(0,ghost.sprite.rect.x);
        yield return new WaitForSeconds(1.42f);
        Assert.GreaterOrEqual(ghost.sprite.rect.x,128*9);
        Assert.IsFalse(sword.enabled);
        Assert.AreSame(camera,Camera.main);
        Assert.AreEqual(zoom,camera.orthographicSize,.001f);
        Assert.IsFalse(zone.ResultsOpen);
        yield return new WaitForSeconds(.8f);
        Assert.AreEqual(0,ghost.sprite.rect.x);
        yield return new WaitForSeconds(.8f);
        Assert.Less(Mathf.Abs(player.transform.position.x-ghost.transform.position.x),.8f);
        Assert.IsFalse(player.SelectSlot(1));
        yield return Results();
        Shown("빨간 망토");
    }

    [UnityTest]
    public IEnumerator DelayedSwordStrikeStillUsesSwordAfterDaggerSwap()
    {
        const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
        var echo=typeof(Player).GetMethod("Echo",flags);
        var type=echo.GetParameters()[0].ParameterType;
        var ring=System.Activator.CreateInstance(type,flags,null,
            new object[]{(Vector2)boss.transform.position,Vector2.up,RSkillKind.Ring,5f,0f},null);
        echo.Invoke(player,new object[]{ring,9999f,.15f,0f,null,false});
        Assert.IsTrue(player.SelectSlot(0,true));
        Assert.IsFalse(player.Transformed);
        yield return new WaitForSeconds(3.4f);
        Assert.AreEqual("대검",GameObject.Find("Last weapon").GetComponent<SpriteRenderer>().sprite.name);
        yield return Results();
        Shown("빨간 망토");
    }

    [UnityTest]
    public IEnumerator Victory_WaitsForReleaseAndExplicitRetry()
    {
        Assert.IsTrue(saves.RecordClear());
        boss.TakeHit(9999, Vector2.zero);
        yield return null;
        Assert.AreEqual(2, saves.Load().zoneClears);
        Assert.IsFalse(player.SelectSlot(0));
        player.TakeHit(9999, Vector2.zero);
        Assert.IsFalse(player.Dead);
        InputSystem.QueueStateEvent(keys,new KeyboardState(Key.Enter));
        yield return new WaitForSeconds(5.3f);
        Assert.AreEqual("Run",SceneManager.GetActiveScene().name);
        Assert.IsNotNull(GameObject.Find("Silver remnant"));
        yield return new WaitForSeconds(10);
        Assert.IsFalse(zone.ResultsOpen);
        InputSystem.QueueStateEvent(keys,new KeyboardState());
        yield return Results();
        Shown("대검");Shown("빨간 망토");Shown("1개");Shown("2회");
        InputSystem.QueueStateEvent(keys,new KeyboardState(Key.LeftAlt,Key.Enter));
        yield return null;
        InputSystem.QueueStateEvent(keys,new KeyboardState());
        yield return null;
        Assert.IsTrue(zone && zone.ResultsOpen);
        yield return new WaitForSeconds(6);
        Assert.AreEqual(2,new SaveStore(directory).Load().zoneClears);
        yield return Tap(Key.Enter);
        yield return ExpectReturn();
        var hall=Object.FindFirstObjectByType<TrialHall>();
        Assert.AreEqual(TrialHall.Moment.Choose,hall.State);
        Assert.AreEqual(0,hall.Deck.Order.Count);
        for(int i=0;i<TrialDeck.Cards;i++)Assert.IsTrue(hall.Deck.Available(i));
        Assert.IsNull(TrialJourney.Current);
        Assert.AreEqual(2, saves.Load().zoneClears);
    }

    [UnityTest]
    public IEnumerator BossKilledFirst_DeathInSameFrameCancelsVictory()
    {
        boss.TakeHit(9999, Vector2.zero);
        player.TakeHit(9999, Vector2.zero);
        Assert.IsTrue(player.Dead);
        yield return ExpectReturn();
        Assert.IsNull(saves.Load());
    }

    [UnityTest]
    public IEnumerator Death_IgnoresLateKill()
    {
        player.TakeHit(9999,Vector2.zero);
        Assert.IsTrue(player.Dead);
        boss.TakeHit(9999,Vector2.zero);
        yield return ExpectReturn();
        Assert.IsNull(saves.Load());
    }

    [UnityTest]
    public IEnumerator FailedWrite_ShowsWarningAndAllowsRetry()
    {
        Assert.IsTrue(saves.RecordClear());
        Directory.CreateDirectory(Path.Combine(directory, "save.json.tmp"));
        boss.TakeHit(9999, Vector2.zero);
        yield return Results();
        Shown("저장 실패");
        yield return Tap(Key.Enter);
        yield return ExpectReturn();
        Assert.AreEqual(1, saves.Load().zoneClears);
    }

    [UnityTest]
    public IEnumerator DaggerClear_GamepadCancelsQuitAndGoesToTitle()
    {
        pad=InputSystem.AddDevice<Gamepad>();
        Assert.IsTrue(player.SelectSlot(0));
        yield return new WaitForSeconds(1);
        Assert.IsFalse(player.Transformed);
        boss.TakeHit(9999,Vector2.zero);
        yield return new WaitForSeconds(3.2f);
        var dagger=GameObject.Find("Last weapon").GetComponent<SpriteRenderer>();
        Assert.AreEqual("단검",dagger.sprite.name);
        Assert.AreEqual(0,dagger.sprite.rect.x);
        yield return Results();
        Shown("대검");Shown("단검");
        yield return Pad(GamepadButton.DpadLeft);
        Assert.AreEqual(2,zone.ResultFocus);
        yield return Pad(GamepadButton.South);
        Assert.IsTrue(zone.ConfirmingExit);
        Assert.AreEqual(4,zone.ResultFocus);
        yield return Pad(GamepadButton.DpadLeft);
        Assert.AreEqual(3,zone.ResultFocus);
        yield return Pad(GamepadButton.East);
        Assert.IsFalse(zone.ConfirmingExit);
        yield return Pad(GamepadButton.DpadLeft);
        Assert.AreEqual(1,zone.ResultFocus);
        yield return Pad(GamepadButton.South);
        for(int i=0;i<90 && zone;i++)yield return null;
        Assert.AreEqual("Title",SceneManager.GetActiveScene().name);
        Assert.IsNull(TrialJourney.Current);
        Assert.IsNotNull(Object.FindFirstObjectByType<TitleFolio>());
        Assert.AreEqual(1,saves.Load().zoneClears);
    }

    [UnityTest]
    public IEnumerator MouseExitCanBeCancelledBeforeRetry()
    {
        mouse=InputSystem.AddDevice<Mouse>();
        boss.TakeHit(9999,Vector2.zero);
        yield return Results();
        yield return Click(2);
        Assert.IsTrue(zone.ConfirmingExit);
        yield return Click(4);
        Assert.IsFalse(zone.ConfirmingExit);
        yield return Click(0);
        yield return ExpectReturn();
        Assert.AreEqual(1,saves.Load().zoneClears);
    }

    [UnityTest]
    public IEnumerator ResultUsesLethalContactAndFitsNarrowAndWideWindows()
    {
        boss.TakeHit(9999,Vector2.zero);
        // Change before LateUpdate commits the victory. The killing form is already known.
        Assert.IsTrue(player.SelectSlot(0,true));
        Assert.IsFalse(player.Transformed);
        yield return Results();
        Shown("빨간 망토");
        Assert.IsFalse(System.Array.Exists(GameObject.Find("Demo ending").GetComponentsInChildren<Text>(),
            label=>label.text=="단검"));
        var page=GameObject.Find("Demo ending").GetComponent<RectTransform>();
        var frame=page.parent.GetComponent<RectTransform>();
        var holder=new GameObject("Test viewport",typeof(RectTransform)).GetComponent<RectTransform>();
        holder.SetParent(frame,false);
        page.SetParent(holder,false);
        // Vary the visible canvas rectangle exactly as the overlay scaler would.
        try
        {
            foreach(var size in new[]{new Vector2(960,720),new Vector2(1280,800),new Vector2(2560,1080),new Vector2(1920,1080)})
            {
                holder.sizeDelta=size;
                yield return null;
                yield return null;
                Assert.AreEqual(Mathf.Min(size.x/1280,size.y/720),page.localScale.x,.001f);
                for(int id=0;id<3;id++)
                {
                    var corners=new Vector3[4];
                    GameObject.Find("Option "+id).GetComponent<RectTransform>().GetWorldCorners(corners);
                    foreach(var point in corners)
                        Assert.IsTrue(holder.rect.Contains(holder.InverseTransformPoint(point)));
                }
            }
        }
        finally
        {
            page.SetParent(frame,false);
            Object.Destroy(holder.gameObject);
        }
    }
}
