using System.Collections;
using DongHwa.Zone;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class DaggerPlayTests
{
    [TestCase(false, false, "Heroine")]
    [TestCase(true, true, "RedHoodDown")]
    [TestCase(true, false, "RedHoodUp")]
    public void Stride_JitterAtBoundaryKeepsEyesStable(bool hood, bool lowered, string form)
    {
        var body=new GameObject("Stride check").AddComponent<SpriteRenderer>();
        var view=new DongHwa.Common.StrideView(body,hood) { HoodDown = lowered };
        int Look(float degrees)
        {
            float a=degrees*Mathf.Deg2Rad;
            view.Draw(new Vector2(Mathf.Cos(a),Mathf.Sin(a)),Vector2.zero,.1f);
            return view.Row;
        }
        try
        {
            Assert.AreEqual(0,Look(0));
            Assert.AreEqual(0,Look(24));
            Assert.AreEqual(1,Look(26));
            Assert.AreEqual(1,Look(21));
            Assert.AreEqual(0,Look(19));
            Assert.AreEqual(0,Look(-24));
            Assert.AreEqual(7,Look(-26));
            Assert.AreEqual(7,Look(-21));
            Assert.AreEqual(0,Look(-19));
            Assert.AreEqual(64,body.sprite.pixelsPerUnit/(hood?1f:1.3f),.001f);
            Assert.AreEqual(0, body.transform.childCount, "boots are integrated into the pose");
            view.ActionPose(Vector2.up,1);
            Assert.AreEqual(2, view.Row);

            string[] directions = { "E", "NE", "N", "NW", "W", "SW", "S", "SE" };
            for (int row = 0; row < directions.Length; row++)
            {
                float angle = row * Mathf.PI / 4;
                var look = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                view.Reset(look);
                for (int step = 0; step < 12; step++)
                {
                    float distance = 1.3f / 12 * (step == 0 ? .5f : 1f);
                    view.Draw(look, look * distance, 1f / 60);
                    Assert.AreEqual($"DH_{form}_Walk152_{directions[row]}_{step:00}", body.sprite.name);
                    Assert.IsFalse(body.flipX);
                }
                view.Draw(look, Vector2.zero, 1f / 60);
                Assert.AreEqual($"{form}_Idle152_{directions[row]}", body.sprite.name);
            }
        }
        finally
        {
            view.Dispose();
            Object.Destroy(body.gameObject);
        }
    }

    [UnityTest]
    public IEnumerator Run_AimIsIndependentOfStrafeAttackAndDodge()
    {
        var previous = InputSystem.settings;
        var settings = Object.Instantiate(previous);
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        InputSystem.settings = settings;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        var pad = InputSystem.AddDevice<Gamepad>();
        float delta = Time.captureDeltaTime;
        try
        {
            Time.captureDeltaTime = 1f/60;
            yield return SceneManager.LoadSceneAsync("Run");
            yield return new WaitForSeconds(.8f);
            yield return CottageFixture.Equip();
            var player = Object.FindFirstObjectByType<Player>();
            Assert.IsTrue(player.SelectSlot(0,true));
            var start = player.transform.position;
            Vector2 Center() => Camera.main.WorldToScreenPoint(player.transform.position + Vector3.up*.6f);
            var aim = Center()+Vector2.left*120;
            InputSystem.QueueStateEvent(mouse,new MouseState {position=aim}.WithButton(MouseButton.Left));
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.D));
            for(int i=0;i<8;i++) yield return null;
            Assert.AreEqual(Player.ActionState.Combo,player.State);
            Assert.Less(player.Facing.x,-.95f);
            Assert.Greater(player.transform.position.x-start.x,.38f,"backstep during cut");
            var beforeDodge=player.transform.position;
            InputSystem.QueueStateEvent(mouse,new MouseState {position=aim}.WithButton(MouseButton.Right));
            yield return null;
            yield return null;
            Assert.AreEqual(Player.ActionState.Dodge,player.State);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            InputSystem.QueueStateEvent(mouse,new MouseState {position=aim});
            yield return new WaitForSeconds(.28f);
            Assert.AreEqual(3f,player.transform.position.x-beforeDodge.x,.08f);
            Assert.Less(player.Facing.x,-.95f);
            InputSystem.QueueStateEvent(pad,new GamepadState {rightStick=Vector2.up,leftStick=Vector2.left});
            var pos=player.transform.position;
            yield return null;
            yield return null;
            Assert.Less(player.transform.position.x,pos.x);
            InputSystem.QueueStateEvent(pad,new GamepadState());
            yield return null;
            yield return null;
            Assert.Greater(player.Facing.y,.99f,"stick release must ignore parked mouse");
            InputSystem.QueueStateEvent(mouse,new MouseState {position=Center()+Vector2.right*150});
            yield return null;
            yield return null;
            Assert.Greater(player.Facing.x,.99f);
            InputSystem.QueueStateEvent(mouse,new MouseState {position=Center()+Vector2.left*2});
            yield return null;
            yield return null;
            Assert.Greater(player.Facing.x,.99f,"cursor crossing the pivot");
            // The actual aim stays at 15° even though the pose still looks east.
            float yaw=Mathf.PI/12;
            var diagonal=new GamepadState {rightStick=new Vector2(Mathf.Cos(yaw),Mathf.Sin(yaw))};
            InputSystem.QueueStateEvent(pad,diagonal);
            yield return new WaitForSeconds(.16f);
            Assert.AreEqual(Mathf.Sin(yaw),player.Facing.y,.01f);
            Assert.AreEqual(0,player.VisualHeading);
            InputSystem.QueueStateEvent(pad,diagonal.WithButton(GamepadButton.West));
            yield return null;
            InputSystem.QueueStateEvent(pad,new GamepadState());
            yield return new WaitForSeconds(.09f);
            Assert.AreEqual(Player.ActionState.Combo,player.State);
            Assert.AreEqual(0,player.VisualHeading);
            var sprite=player.transform.Find("Body").GetComponent<SpriteRenderer>().sprite;
            Assert.AreEqual("Dagger_E",sprite.texture.name);
            Assert.AreEqual(83.2f,sprite.pixelsPerUnit,.001f);
            Assert.That(int.Parse(sprite.name.Split('_')[2]),Is.InRange(0,19));
            yield return new WaitForSeconds(.25f);
            Assert.AreEqual(0,player.VisualHeading);

            // Face northwest and retreat southeast, tap attack once, then aim right before landing.
            player.CancelActions();
            var evade=new GamepadState {leftStick=Vector2.up,rightStick=new Vector2(-1,1).normalized};
            InputSystem.QueueStateEvent(pad,evade.WithButton(GamepadButton.East));
            for(int i=0;i<7;i++) yield return null;
            Assert.AreEqual(Player.ActionState.Dodge,player.State);
            Assert.AreEqual(3,player.VisualHeading);
            var dodgePose=player.transform.Find("Body").GetComponent<SpriteRenderer>().sprite;
            Assert.AreEqual("Dagger_NW",dodgePose.texture.name);
            int localIndex=int.Parse(dodgePose.name.Split('_')[2])-3*117;
            Assert.That(localIndex,Is.InRange(96,107));
            InputSystem.QueueStateEvent(pad,new GamepadState {rightStick=Vector2.down}.WithButton(GamepadButton.West));
            yield return null;
            InputSystem.QueueStateEvent(pad,new GamepadState {rightStick=Vector2.right});
            for(int i=0;i<10 && player.State==Player.ActionState.Dodge;i++) yield return null;
            Assert.AreEqual(Player.ActionState.Combo,player.State,"no idle frame on landing");
            for(int i=0;i<6;i++) yield return null;
            Assert.AreEqual(0,player.VisualHeading,"use the latest aim");
            yield return new WaitForSeconds(.23f);
            Assert.AreEqual(Player.ActionState.Free,player.State,"one tap must not queue another strike");
        }
        finally
        {
            Time.captureDeltaTime = delta;
            InputSystem.RemoveDevice(pad);
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings = previous;
            Object.Destroy(settings);
        }
    }

    [UnityTest]
    public IEnumerator Run_ComboDodgeAndTransform()
    {
        float oldDelta = Time.captureDeltaTime;
        var original = InputSystem.settings;
        var settings = Object.Instantiate(original);
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        InputSystem.settings = settings;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse=InputSystem.AddDevice<Mouse>();
        try
        {
            Time.captureDeltaTime = 1f / 60;
            yield return SceneManager.LoadSceneAsync("Run");
            yield return null;
            yield return CottageFixture.Equip();
            var player = Object.FindFirstObjectByType<Player>();
            Assert.IsNotNull(player);
            var body = player.transform.Find("Body").GetComponent<SpriteRenderer>();
            void Point(Vector2 dir, int button=-1)
            {
                var center=(Vector2)Camera.main.WorldToScreenPoint(player.transform.position+Vector3.up*.6f);
                var m=new MouseState {position=center+dir*90};
                if(button>=0) m=m.WithButton((MouseButton)button);
                InputSystem.QueueStateEvent(mouse,m);
            }

            IEnumerator CheckHoodAttack(bool lowered)
            {
                Assert.IsTrue(player.Transformed);
                Assert.AreEqual(lowered, player.HoodDown);
                Assert.AreEqual(lowered ? "Gait40" : "Gait10", body.sprite.texture.name);
                Assert.AreEqual(Vector3.one, body.transform.localScale);
                Point(Vector2.right, 0);
                yield return null;
                yield return null;
                Assert.AreEqual(Player.ActionState.Windup, player.State);
                Assert.AreEqual(lowered ? "CrimsonDown" : "Crimson", body.sprite.texture.name);
                Assert.AreEqual(64f, body.sprite.pixelsPerUnit);
                int first = 8 * 117 + (lowered ? 8 * 96 : 0) + player.VisualHeading * 96;
                Assert.That(int.Parse(body.sprite.name.Split('_')[1]), Is.InRange(first, first + 8));
                Point(Vector2.right);
                yield return null;
            }

            yield return CheckHoodAttack(true);
            player.transform.position = ZoneRun.CottageExit;
            yield return null;
            yield return null;
            yield return CheckHoodAttack(false);
            player.ResetRun();
            yield return new WaitForSeconds(1);
            Assert.IsNotEmpty(Enemy.Alive);

            // 고정 표적 하나로 각 타격이 한 번씩만 적용되는지 확인한다.
            Enemy.Alive[0].enabled=false;
            Enemy.Alive[0].transform.position=new Vector2(-7,3);
            var target = Object.Instantiate(Enemy.Alive[0]);
            target.enabled = false;
            target.Init(player, 100, 0);
            var start = player.transform.position;
            target.transform.position = start + Vector3.right * 1.55f;
            Point(Vector2.right,0);
            const int slash = 13; // The forest scales only the heroine's three basic hits.
            int hits = 0;
            for (int frame = 0; frame < 150 && hits < 3; frame++)
            {
                yield return null;
                if (target.Hp >= 100 - slash * hits) continue;
                hits++;
                Assert.AreEqual(100 - slash * hits, target.Hp);
                Assert.AreEqual("Dagger_E", body.sprite.texture.name);
                Assert.AreEqual(.77f,player.transform.position.x-start.x,.001f);
                if(hits<3) Point(Vector2.right,0);
            }
            Assert.AreEqual(3, hits, $"pos={player.transform.position} frame={body.sprite.texture.name} target={target.transform.position} pressed={mouse.leftButton.isPressed}");
            Assert.AreEqual(.77f, player.transform.position.x - start.x, 0.001f);

            Point(Vector2.right,1);
            yield return null;
            yield return null;
            Assert.Less(body.color.a, 1);
            // Track the moving pivot through the retreat.
            for(int i=0;i<18;i++)
            {
                Point(new Vector2(-1,1));
                yield return null;
            }
            Assert.AreEqual(-2.23f, player.transform.position.x - start.x, 0.001f);
            Assert.AreEqual("Gait00_3",body.sprite.name);
            Assert.AreEqual(3,player.VisualHeading);
            Assert.AreEqual(100 - 3 * slash, target.Hp);

            // 대각선으로 한 번만 입력한 뒤 도중에 변신하면 예약이나 단검 그림이 남지 않는다.
            Point(new Vector2(-1,1),0);
            yield return null;
            yield return null;
            Assert.AreEqual("Dagger_NW", body.sprite.texture.name);
            Point(new Vector2(-1,1));
            var taleHero = ScriptableObject.CreateInstance<CharacterData>();
            Assert.IsTrue(player.Slots.Join(taleHero));
            Assert.IsTrue(player.SelectSlot(0));
            yield return new WaitForSeconds(1.1f);
            Assert.IsTrue(player.Transformed);
            Assert.IsFalse(body.sprite.texture.name.StartsWith("Dagger_"));

            target.transform.position = player.transform.position + new Vector3(0.8f, 0);
            Point(Vector2.right,0);
            yield return null;
            yield return null;
            Point(new Vector2(-1,1));
            Assert.AreEqual(100 - 3 * slash - 10, target.Hp);
            Assert.IsTrue(player.SelectSlot(0));
            yield return new WaitForSeconds(1.1f);
            Assert.IsFalse(player.Transformed);
            Assert.AreEqual("Gait00_3",body.sprite.name);
            Assert.AreEqual(3,player.VisualHeading);
            Object.Destroy(taleHero);
            // 회수 베기는 먼저 베고, 칼을 거두면서 겨눈 방향의 반대로 물러난다.
            var before=player.transform.position;
            Point(Vector2.right);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.A,Key.R));
            yield return null;
            yield return null;
            Assert.AreEqual(Player.ActionState.Reap,player.State);
            Assert.Greater(player.Facing.x,.95f);
            yield return new WaitForSeconds(.1f); // allow the three intermediate turning poses
            Assert.AreEqual("Dagger_E",body.sprite.texture.name);
            yield return new WaitForSeconds(.45f);
            Assert.Less(player.transform.position.x,before.x-.74f);
            Assert.AreEqual(0,player.VisualHeading);
            Assert.Greater(player.SkillCooldown01(0),0);
            Assert.AreEqual(Player.ActionState.Free,player.State);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return null;
            yield return null;
            int headings=0;
            int previous=player.VisualHeading;
            for(int i=0;i<=192;i++)
            {
                float angle=i*Mathf.PI/96;
                Point(new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)));
                yield return null;
                int row=player.VisualHeading;
                Assert.LessOrEqual((row-previous+8)%8,1,"turn skipped a pose");
                headings|=1<<row;
                previous=row;
            }
            Assert.AreEqual(255,headings,"expected all 8 poses");
        }
        finally
        {
            Time.captureDeltaTime = oldDelta;
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings = original;
            Object.Destroy(settings);
        }
    }
    [UnityTest]
    public IEnumerator HomeAfterBinding_ExitOpensFirstEncounter_VisitedRoomsStayClear()
    {
        yield return SceneManager.LoadSceneAsync("Run");
        yield return null;
        yield return CottageFixture.Equip();
        var p=Object.FindFirstObjectByType<Player>();
        var run=Object.FindFirstObjectByType<ZoneRun>();
        Assert.IsTrue(run.InCottage);
        Assert.IsTrue(p.Transformed);
        Assert.IsFalse(p.InStory||p.InForest);
        Assert.AreEqual("Cottage",GameObject.Find("Ground").GetComponent<SpriteRenderer>().sprite.name);
        Assert.IsNull(Object.FindFirstObjectByType<ForestHud>());
        Assert.IsEmpty(Enemy.Alive);
        p.Move(Vector2.up*3);
        yield return null;
        Assert.IsFalse(run.InCottage);
        Assert.AreEqual(0,run.RoomIndex);
        yield return new WaitForSeconds(.8f);
        Assert.AreEqual(1,Enemy.Alive.Count);
        p.transform.position=run.Openings[0];
        yield return null;
        Assert.AreEqual(0,run.RoomIndex);
        Enemy.Alive[0].TakeHit(999,Vector2.zero);
        yield return new WaitForSeconds(.45f);
        // Standing against the locked exit during the last kill is no longer
        // consent to leave. Cross the threshold again once the path opens.
        Assert.IsTrue(run.Open);
        Assert.AreEqual(0,run.RoomIndex);
        p.transform.position=run.Openings[0]-Vector2.up*2;
        yield return null;
        p.transform.position=run.Openings[0];
        yield return null;
        Assert.AreEqual(1,run.RoomIndex);
        float deadline=Time.time+10;
        while(!run.Open&&Time.time<deadline)
        {
            foreach(var e in Enemy.Alive.ToArray())e.TakeHit(999,Vector2.zero);
            yield return null;
        }
        Assert.IsTrue(run.Open);
        p.transform.position=run.Openings[2];
        yield return new WaitForSeconds(1);
        Assert.AreEqual(0,run.RoomIndex);
        Assert.IsTrue(run.Open);
        Assert.IsEmpty(Enemy.Alive);
    }

    [UnityTest]
    public IEnumerator WolfLocksDirectionAndHitsOnlyOnce()
    {
        yield return SceneManager.LoadSceneAsync("Run");
        yield return null;
        yield return CottageFixture.Equip();
        var player = Object.FindFirstObjectByType<Player>();
        player.transform.position=ZoneRun.CottageExit;
        yield return new WaitForSeconds(.7f);
        var wolf = Enemy.Alive[0];
        var pos = player.transform.position;
        wolf.transform.position = pos + Vector3.up * 2f;
        wolf.TakeHit(0,Vector2.zero);
        foreach(var other in Enemy.Alive) if(other!=wolf) other.enabled=false;
        float health = player.Hp;
        // The hunter now gives the player a safe opening after it appears.
        float deadline=Time.time+1.2f;
        while(!wolf.WindingUp && Time.time<deadline) yield return null;
        Assert.IsTrue(wolf.WindingUp);
        Assert.AreEqual(health,player.Hp);
        player.transform.position = pos + Vector3.right * 2f;
        deadline=Time.time+1.1f;
        while((wolf.WindingUp || wolf.Leaping) && Time.time<deadline) yield return null;
        Assert.IsFalse(wolf.WindingUp || wolf.Leaping);
        Assert.AreEqual(health,player.Hp);
        Assert.AreEqual(pos.x,wolf.transform.position.x,.01f);
        deadline=Time.time+3f;
        while(player.Hp==health && Time.time<deadline) yield return null;
        yield return new WaitForSeconds(.35f);
        Assert.AreEqual(health - WoodsEncounter.Power(PackRole.Hunter,0),player.Hp);
        wolf.TakeHit(999,Vector2.zero);
        Assert.IsFalse(Enemy.Alive.Contains(wolf));
        yield return new WaitForSeconds(.37f);
        Assert.AreEqual("Bramble_0_15",wolf.GetComponentInChildren<SpriteRenderer>().sprite.name);
        yield return new WaitForSeconds(.5f);
        Assert.IsTrue(wolf && wolf.Dead);
        Assert.IsFalse(Enemy.Alive.Contains(wolf));
        Assert.Less(wolf.GetComponentInChildren<SpriteRenderer>().sortingOrder,-8000);
        yield return new WaitForSeconds(1.55f);
        Assert.IsTrue(!wolf);
    }
}
