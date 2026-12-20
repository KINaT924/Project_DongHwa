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
            var player = Object.FindFirstObjectByType<Player>();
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
            // A diagonal halfway between the old E and NE frames must stay at 22.5°.
            float yaw=Mathf.PI/8;
            var diagonal=new GamepadState {rightStick=new Vector2(Mathf.Cos(yaw),Mathf.Sin(yaw))};
            InputSystem.QueueStateEvent(pad,diagonal);
            yield return new WaitForSeconds(.16f);
            Assert.AreEqual(2,player.VisualHeading);
            InputSystem.QueueStateEvent(pad,diagonal.WithButton(GamepadButton.West));
            yield return null;
            InputSystem.QueueStateEvent(pad,new GamepadState());
            yield return new WaitForSeconds(.09f);
            Assert.AreEqual(Player.ActionState.Combo,player.State);
            Assert.AreEqual(2,player.VisualHeading);
            var sprite=player.transform.Find("Body").GetComponent<SpriteRenderer>().sprite;
            Assert.AreEqual("Dagger_E",sprite.texture.name);
            Assert.That(int.Parse(sprite.name.Split('_')[2]),Is.InRange(2*96,3*96-1));
            yield return new WaitForSeconds(.25f);
            Assert.AreEqual(2,player.VisualHeading);

            // Dodge at 157.5°, tap attack once, then aim right before landing.
            player.CancelActions();
            var evade=new GamepadState {leftStick=new Vector2(-Mathf.Cos(yaw),Mathf.Sin(yaw)),rightStick=Vector2.down};
            InputSystem.QueueStateEvent(pad,evade.WithButton(GamepadButton.East));
            for(int i=0;i<7;i++) yield return null;
            Assert.AreEqual(Player.ActionState.Dodge,player.State);
            Assert.AreEqual(14,player.VisualHeading);
            var dodgePose=player.transform.Find("Body").GetComponent<SpriteRenderer>().sprite;
            Assert.AreEqual("Dagger_NW",dodgePose.texture.name);
            int localIndex=int.Parse(dodgePose.name.Split('_')[2])-3*(4*111+6);
            Assert.That(localIndex,Is.InRange(384+2*12,384+3*12-1));
            InputSystem.QueueStateEvent(pad,new GamepadState {rightStick=Vector2.down}.WithButton(GamepadButton.West));
            yield return null;
            InputSystem.QueueStateEvent(pad,new GamepadState {rightStick=Vector2.right});
            for(int i=0;i<10 && player.State==Player.ActionState.Dodge;i++) yield return null;
            Assert.AreEqual(Player.ActionState.Combo,player.State,"no idle frame on landing");
            for(int i=0;i<6;i++) yield return null;
            Assert.AreEqual(0,player.VisualHeading,"use the latest aim");
            yield return new WaitForSeconds(.18f);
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
            var player = Object.FindFirstObjectByType<Player>();
            Assert.IsNotNull(player);
            var body = player.transform.Find("Body").GetComponent<SpriteRenderer>();
            yield return new WaitForSeconds(1);
            Assert.IsNotEmpty(Enemy.Alive);
            void Point(Vector2 dir, int button=-1)
            {
                var center=(Vector2)Camera.main.WorldToScreenPoint(player.transform.position+Vector3.up*.6f);
                var m=new MouseState {position=center+dir*90};
                if(button>=0) m=m.WithButton((MouseButton)button);
                InputSystem.QueueStateEvent(mouse,m);
            }

            // 고정 표적 하나로 각 타격이 한 번씩만 적용되는지 확인한다.
            var target = Object.Instantiate(Enemy.Alive[0]);
            target.enabled = false;
            target.Init(player, 100, 0);
            var start = player.transform.position;
            target.transform.position = start + Vector3.right * 1.55f;
            Point(Vector2.right,0);
            int hits = 0;
            for (int frame = 0; frame < 150 && hits < 5; frame++)
            {
                yield return null;
                if (target.Hp >= 100 - 10 * hits) continue;
                hits++;
                Assert.AreEqual(100 - 10 * hits, target.Hp);
                Assert.AreEqual(hits==1 ? "Dagger_E" : "Dagger_W", body.sprite.texture.name);
                Assert.AreEqual(2.75f,player.transform.position.x-start.x,.001f);
                if(hits<5) Point(Vector2.right,0); // keep aiming away from the enemy
            }
            Assert.AreEqual(5, hits, $"pos={player.transform.position} frame={body.sprite.texture.name} target={target.transform.position} pressed={mouse.leftButton.isPressed}");
            Assert.AreEqual(2.75f, player.transform.position.x - start.x, 0.001f);

            Point(Vector2.left,1);
            yield return null;
            yield return null;
            Assert.Less(body.color.a, 1);
            Point(new Vector2(-1,1));
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(-.25f, player.transform.position.x - start.x, 0.001f);
            Assert.AreEqual("HeroStride",body.sprite.texture.name);
            Assert.AreEqual(12,player.VisualHeading);
            Assert.AreEqual(50, target.Hp);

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
            Assert.AreEqual(40, target.Hp);
            Assert.IsTrue(player.SelectSlot(0));
            yield return new WaitForSeconds(1.1f);
            Assert.IsFalse(player.Transformed);
            Assert.AreEqual("HeroStride",body.sprite.texture.name);
            Assert.AreEqual(12,player.VisualHeading);
            Object.Destroy(taleHero);
            // 뒤로 걸으면서 마우스로 오른쪽을 겨냥하고 R로 스킬을 쓴다.
            var before=player.transform.position;
            Point(Vector2.right);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.A,Key.R));
            yield return null;
            yield return null;
            Assert.Less(player.transform.position.x,before.x);
            Assert.Greater(player.Facing.x,.95f);
            Assert.AreEqual("HeroStride",body.sprite.texture.name);
            yield return new WaitForSeconds(.22f);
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
                Assert.LessOrEqual((row-previous+32)%32,1,"turn skipped a pose");
                headings|=1<<row;
                previous=row;
            }
            Assert.AreEqual(-1,headings,"expected all 32 poses");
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
    [Test]
    public void ClearingsConnectWithoutCrossingTrunks()
    {
        foreach (var trail in WoodlandMask.Trails)
        {
            var p = WoodlandMask.World(trail[0]);
            foreach (var waypoint in trail)
            {
                var end = WoodlandMask.World(waypoint);
                p = ForestMap.Move(p,end-p);
                Assert.Less(Vector2.Distance(p,end),.01f,waypoint.ToString());
            }
        }
    }

    [Test]
    public void TrailAndObstacles()
    {
        var points = new Vector2[] {
            ForestMap.World(306,919),
            ForestMap.World(312,893),
            ForestMap.World(332,864),
            ForestMap.World(381,832),
            ForestMap.World(391,813),
            ForestMap.World(383,796),
            ForestMap.World(346,762),
            ForestMap.World(345,743),
            ForestMap.World(357,720),
            ForestMap.World(392,701),
            ForestMap.World(437,690),
            ForestMap.World(509,680),
            ForestMap.World(567,665),
            ForestMap.World(593,647),
            ForestMap.World(588,624),
            ForestMap.World(548,585),
            ForestMap.World(548,564),
            ForestMap.World(561,546),
            ForestMap.World(590,526),
            ForestMap.World(648,506),
            ForestMap.World(720,485),
            ForestMap.World(820,473),
            ForestMap.World(859,465),
            ForestMap.World(881,451),
            ForestMap.World(879,438),
            ForestMap.World(858,413),
            ForestMap.World(865,402),
            ForestMap.World(895,387),
            ForestMap.World(959,372),
            ForestMap.World(1023,368),
            ForestMap.World(1119,373),
            ForestMap.World(1162,367),
            ForestMap.World(1194,353),
            ForestMap.World(1193,341),
            ForestMap.World(1184,320),
            ForestMap.World(1198,305),
            ForestMap.World(1233,294),
            ForestMap.World(1325,288),
            ForestMap.World(1350,279),
            ForestMap.World(1367,256)
        };
        Vector2 p = ForestMap.Start;
        foreach (var dest in points)
        {
            p = ForestMap.Move(p, dest - p);
            Assert.Less(Vector2.Distance(p,dest), .01f, dest.ToString());
        }
        Assert.IsFalse(ForestMap.CanStand(ForestMap.World(137,469)));
        Assert.IsFalse(ForestMap.CanStand(ForestMap.World(769,403)));
        Assert.IsFalse(ForestMap.CanStand(ForestMap.World(1367,220)));
        Assert.Less(ForestMap.Move(ForestMap.World(665,403), Vector2.right * 10).x, ForestMap.World(769,403).x);
    }

    [UnityTest]
    public IEnumerator ForestAndCottage()
    {
        yield return SceneManager.LoadSceneAsync("Run");
        yield return null;
        var player = Object.FindFirstObjectByType<Player>();
        var zone = Object.FindFirstObjectByType<ZoneRun>();
        Assert.IsTrue(player.InForest);
        Assert.IsTrue(Enemy.Alive.Count > 0);
        Assert.AreEqual("Phase1Woods",GameObject.Find("Ground").GetComponent<SpriteRenderer>().sprite.texture.name);
        foreach (var wolf in Enemy.Alive) Assert.IsTrue(ForestMap.CanStand(wolf.transform.position));
        player.transform.position = ForestMap.Door;
        yield return null;
        yield return new WaitForSeconds(.5f);
        Assert.IsTrue(zone.InCottage);
        Assert.IsTrue(player.InStory);
        Assert.IsEmpty(Enemy.Alive);
        var oldScale = Time.timeScale;
        try
        {
            Time.timeScale = 8;
            bool walked = false;
            float deadline = Time.time + 22;
            while (zone.InCottage && Time.time < deadline)
            {
                if (zone.WalkingToGate) walked = true;
                yield return null;
            }
            Assert.IsTrue(walked);
            Assert.IsFalse(zone.InCottage);
            Assert.IsFalse(player.InStory);
            Assert.IsTrue(player.Transformed);
            Assert.AreEqual(1,player.Slots.Heroes.Count);
            Assert.IsFalse(player.InForest);
            yield return new WaitForSeconds(1);
            Assert.IsNotEmpty(Enemy.Alive);
        }
        finally { Time.timeScale = oldScale; }
    }
    [UnityTest]
    public IEnumerator TrialHallToForestAndSkip()
    {
        yield return SceneManager.LoadSceneAsync("TrialHall");
        yield return null;
        GameObject.Find("Hero").transform.position = new Vector3(0, 2.95f);
        float deadline = Time.realtimeSinceStartup + 15;
        while (SceneManager.GetActiveScene().name != "Run" && Time.realtimeSinceStartup < deadline)
            yield return null;
        yield return null;
        var player = Object.FindFirstObjectByType<Player>();
        Assert.IsNotNull(player);
        Assert.IsTrue(player.InForest);
        var zone = Object.FindFirstObjectByType<ZoneRun>();
        player.transform.position = ForestMap.Door;
        yield return new WaitForSeconds(.6f);
        Assert.IsTrue(zone.InCottage);
        var original = InputSystem.settings;
        var settings = Object.Instantiate(original);
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        InputSystem.settings = settings;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return new WaitForSeconds(.3f);
            Assert.IsTrue(zone.WalkingToGate);
            Assert.IsTrue(player.InStory);
            yield return new WaitForSeconds(2.5f);
            Assert.IsFalse(zone.InCottage);
            Assert.IsTrue(player.Transformed);
            Assert.AreEqual(1, player.Slots.Heroes.Count);
            var mouse=InputSystem.AddDevice<Mouse>();
            try
            {
                var center=(Vector2)Camera.main.WorldToScreenPoint(player.transform.position+Vector3.up*.6f);
                var aim=new MouseState {position=center+Vector2.right*90};
                InputSystem.QueueStateEvent(mouse,new MouseState {position=aim.position}.WithButton(MouseButton.Right));
                yield return null;
                yield return null;
                Assert.IsTrue(player.Parrying);
                var hp=player.Hp;
                var pos=player.transform.position;
                player.TakeHit(10,Vector2.left);
                Assert.AreEqual(hp,player.Hp);
                Assert.AreEqual(pos,player.transform.position);
                Assert.IsFalse(player.Parrying);
                InputSystem.QueueStateEvent(mouse,new MouseState {position=aim.position}.WithButton(MouseButton.Left));
                yield return new WaitForSeconds(.19f);
                Assert.AreEqual(Player.ActionState.Impact,player.State);
                InputSystem.QueueStateEvent(mouse,aim);
                yield return new WaitForSeconds(.45f);
                Assert.AreEqual(Player.ActionState.Free,player.State);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Digit1));
                yield return null;
                yield return null;
                Assert.IsFalse(player.Transformed);
            }
            finally {InputSystem.RemoveDevice(mouse);}
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings = original;
            Object.Destroy(settings);
        }
    }
    [UnityTest]
    public IEnumerator ForestCanBeCrossedWithoutCombat()
    {
        float original=Time.captureDeltaTime;
        try
        {
            Time.captureDeltaTime=1f/59.2f;
            yield return SceneManager.LoadSceneAsync("Run");
            yield return null;
            var p=Object.FindFirstObjectByType<Player>();
            var z=Object.FindFirstObjectByType<ZoneRun>();
            for(int j=0;j<42;j++)yield return null;
            Vector2 from=p.transform.position;
            Vector2 dest=WoodlandMask.World(new Vector2(215,640));
            // Approach the first route cell at walking speed.
            for(int tick=0;tick<4;tick++)
            {
                p.Move(Vector2.ClampMagnitude(dest-(Vector2)p.transform.position,4*Time.deltaTime));
                yield return null;
            }
            // Recorded movement at 4 units/s, in five-tick runs. A dot waits for a patrol.
            var steps=new (char key,int runs)[] {
                ('.',64),('E',8),('N',25),('E',1),('N',1),('E',1),('N',1),('E',1),
                ('N',1),('E',16),('S',1),('E',13),('N',1),('E',2),('N',1),('E',1),
                ('N',1),('E',1),('N',1),('E',1),('N',17),('E',3),('N',1),('E',2),
                ('N',1),('E',4),('N',1),('E',3),('N',1),('E',4),('N',1),('E',1),
                ('.',11),('E',5),('N',1),('E',8),('N',1),('E',3),('N',1),('E',4),
                ('N',1),('E',3),('N',1),('E',1),('N',1),('E',1),('N',1),('E',1),
                ('N',7),('E',3),('N',1),('E',5),('N',1),('E',28),('N',1),('E',3),
                ('N',1),('E',3),('N',1),('E',1),('N',1),('E',1),('N',6),('E',2),
                ('N',1),('E',12),('N',1),('E',2),('N',1),('E',2),('N',9)
            };
            int i=0;
            foreach(var (c,runs) in steps)
            {
                var d=c=='E'?Vector2.right:c=='W'?Vector2.left:c=='S'?Vector2.down:c=='N'?Vector2.up:Vector2.zero;
                for(int k=0;k<5*runs;k++)
                {
                    dest+=d/14.8f;
                    p.Move(d/14.8f);
                    yield return null;
                    if(z.InCottage)break;
                    Assert.Less(Vector2.Distance(p.transform.position,dest),.09f,"blocked "+i+" "+dest);
                    Assert.IsFalse(z.Detected,"alarm "+i+" "+dest);
                }
                i++;
                if(z.InCottage)break;
            }
            Assert.IsTrue(z.InCottage);
        }
        finally { Time.captureDeltaTime=original; }
    }

    [UnityTest]
    public IEnumerator PatrolExposureAndPursuit()
    {
        yield return SceneManager.LoadSceneAsync("Run");
        yield return null;
        var player=Object.FindFirstObjectByType<Player>();
        var zone=Object.FindFirstObjectByType<ZoneRun>();
        var scout=Enemy.Alive[0];
        var forestUI=Object.FindFirstObjectByType<ForestHud>();
        var gauge=forestUI.transform.Find("Alert").GetComponent<MonoBehaviour>();
        Assert.IsFalse(gauge.enabled);
        int count=Enemy.Alive.Count;
        var start=scout.transform.position;
        player.transform.position=start-Vector3.right*1.3f;
        yield return new WaitForSeconds(.65f);
        Assert.Greater(scout.transform.position.x,start.x);
        Assert.IsFalse(zone.Detected);
        player.transform.position=scout.transform.position+Vector3.right*2;
        yield return new WaitForSeconds(.17f);
        Assert.Greater(zone.Suspicion,0);
        Assert.IsTrue(gauge.enabled);
        Assert.IsFalse(zone.Detected);
        player.transform.position=scout.transform.position-Vector3.right*1.3f;
        yield return new WaitForSeconds(.4f);
        Assert.AreEqual(0,zone.Suspicion);
        Assert.IsFalse(gauge.enabled);
        player.transform.position=scout.transform.position+Vector3.right*2;
        yield return new WaitForSeconds(.56f);
        Assert.IsTrue(zone.Detected);
        Assert.IsFalse(gauge.enabled);
        Assert.Greater(forestUI.transform.Find("Voice").GetComponent<CanvasGroup>().alpha,0);
        Assert.GreaterOrEqual(zone.Reinforcements,3);
        var hunter=Enemy.Alive[count];
        Assert.AreEqual(PackRank.Commander,hunter.Rank);
        Assert.AreEqual(PackRank.Wolf,Enemy.Alive[count+1].Rank);
        Assert.AreEqual(.5f,Enemy.Alive[count+1].GetComponentInChildren<SpriteRenderer>().transform.localScale.y,.001f);
        for(int i=count;i<Enemy.Alive.Count;i++)
        {
            var offset=Enemy.Alive[i].transform.position-Camera.main.transform.position;
            Assert.IsTrue(Mathf.Abs(offset.x)>10 || Mathf.Abs(offset.y)>5.625f);
            Assert.IsTrue(ForestMap.CanStand(Enemy.Alive[i].transform.position));
        }
        var spawn=hunter.transform.position;
        yield return new WaitForSeconds(.45f);
        Assert.Greater((hunter.transform.position-spawn).magnitude,.3f);
        player.transform.position=ForestMap.Door;
        yield return new WaitForSeconds(.45f);
        Assert.IsTrue(zone.InCottage);
        Assert.IsFalse(forestUI.gameObject.activeSelf);
        Assert.IsEmpty(Enemy.Alive);
    }

    [UnityTest]
    public IEnumerator WolfLocksDirectionAndHitsOnlyOnce()
    {
        yield return SceneManager.LoadSceneAsync("Run");
        yield return null;
        var player = Object.FindFirstObjectByType<Player>();
        var wolf = Enemy.Alive[0];
        var pos = player.transform.position;
        wolf.transform.position = pos + Vector3.up * 2f;
        wolf.TakeHit(0,Vector2.zero); // Enter pursuit before checking the locked leap.
        // Isolate one attacker after the alarm has activated its pack.
        foreach(var other in Enemy.Alive) if(other!=wolf) other.enabled=false;
        float health = player.Hp;
        yield return new WaitForSeconds(.23f);
        Assert.IsTrue(wolf.WindingUp);
        Assert.AreEqual(health,player.Hp);
        player.transform.position = pos + Vector3.right * 2f;
        yield return new WaitForSeconds(.61f);
        Assert.AreEqual(health,player.Hp);
        Assert.AreEqual(pos.x,wolf.transform.position.x,.01f);
        yield return new WaitForSeconds(2f);
        Assert.AreEqual(health - ZoneRules.MonsterDamage(0),player.Hp);
        wolf.TakeHit(999,Vector2.zero);
        Assert.IsFalse(Enemy.Alive.Contains(wolf));
        yield return new WaitForSeconds(.37f);
        Assert.AreEqual("Wolf_15",wolf.GetComponentInChildren<SpriteRenderer>().sprite.name);
        yield return new WaitForSeconds(.5f);
        Assert.IsTrue(!wolf);
    }
}
