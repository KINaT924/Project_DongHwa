using DongHwa.Common;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace DongHwa.Zone
{
    public partial class ZoneRun
    {
        [SerializeField] bool huntingCamp;
        public CampField Camp { get; private set; }
        public bool CampWon => huntingCamp && ending && !player.Dead;
        public bool CampFinished => huntingCamp && ending;
        public bool CampStarted { get; private set; }
        public bool CampMenuOpen => campMenu!=null && campMenu.Open;
        public int CampKills { get; private set; }
        public float CampSeconds => (ending?campFinish:Time.time)-campStart;
        CampScenery scenery;
        CampHud campHud;
        CampMenu campMenu;
        CampOptions options;
        CampTrails trails;
        float campStart,campFinish,oldScale;
        bool reloading,wasCursorVisible,resuming;
        Vector2 track,focus,cameraSpeed,lead;
        int hurt;
        float dealt;

        void StartCamp()
        {
            // The arena never opens a journey, calls Finish or writes the demo save.
            gameObject.AddComponent<CampInputPhase>().Owner=this;
            oldScale=Time.timeScale;
            wasCursorVisible=Cursor.visible;
            var canvas=hud.GetComponentInParent<Canvas>();
            hud.Cinematic(true);
            hud.enabled=false;
            foreach(Transform rect in canvas.transform) rect.gameObject.SetActive(false);
            viewport=new StoryViewport(canvas);
            viewport.Apply(follow);
            exit.enabled=false;
            follow.orthographicSize=6.75f;
            follow.clearFlags=CameraClearFlags.SolidColor;
            follow.backgroundColor=new Color32(15,11,23,255);
            ground.sharedMaterial=normalMaterial;
            ground.color=Color.white;
            Camp=new CampField { View=follow,Paused=true };
            player.Field=Camp;
            player.WalkBounds=CampField.Bounds;
            player.transform.position=new Vector2(-.5f,-3.34f);
            player.StoryPose(Vector2.up,false);
            options=new CampOptions(controls, Camp);
            scenery=new CampScenery(transform,ground,Camp);
            trails=new CampTrails(player,Camp);
            track=focus=new Vector2(0,-.60f);
            follow.transform.position=new Vector3(0,track.y,-10);
            campHud=new CampHud(canvas,player,Camp,options);
            campMenu=new CampMenu(campHud,options,controls);
            Camp.Wounded+=OnCampHit;
            campStart=Time.time;
            SpawnCamper(PackRole.Commander,new Vector2(.1f,3.34f));
            SpawnCamper(PackRole.Hunter,new Vector2(-2.14f,.28f));
            SpawnCamper(PackRole.Flanker,new Vector2(5.83f,-4.93f));
            SpawnCamper(PackRole.Brute,new Vector2(-7.92f,-1.18f));
            SpawnCamper(PackRole.Archer,new Vector2(6.8f,1.6f));
            SpawnCamper(PackRole.Elite,new Vector2(-4.35f,3.97f));
        }

        Enemy SpawnCamper(PackRole role,Vector2 point)
        {
            var enemy=Instantiate(enemyPrefab,point,Quaternion.identity);
            (float hp,float power,float shadow)=role switch {
                PackRole.Commander=>(228,12,2.15f),
                PackRole.Archer=>(62,8,1.4f),
                PackRole.Flanker=>(54,7,1.25f),
                PackRole.Brute=>(116,14,1.68f),
                PackRole.Elite=>(132,11,1.68f),
                _=>(48,7,1.4f)
            };
            enemy.Init(player,hp,power);
            enemy.Field=Camp;
            enemy.WalkBounds=CampField.Bounds;
            enemy.SetWolf(BeastFrames(role),false);
            enemy.SetShadow(footShadow,shadow);
            enemy.SetPackRole(role,BringHunter);
            enemy.Killed+=CampKill;
            if(role==PackRole.Commander) commander=enemy;
            return enemy;
        }

        Enemy BringHunter(Vector2 point)
        {
            if(ending || Camp.Paused || !commander || commander.Dead || Enemy.Alive.Count>=7) return null;
            for(int i=0;i<=16;i++)
            {
                var p=point+new Vector2(Mathf.Cos(i*2.4f),Mathf.Sin(i*2.4f))*(i*.28f);
                if(!Camp.Stand(p,.58f) || Vector2.Distance(p,player.transform.position)<2.5f) continue;
                player.Fx.Rustle(p,.35f);
                var wolf=SpawnCamper(PackRole.Hunter,p);
                wolf.Stun(.42f);
                return wolf;
            }
            return null;
        }

        void CampKill(Enemy unit)
        {
            fallenAt=unit.transform.position;
            CampKills++;
            if(unit==commander) commander=null;
        }

        void OnCampHit(Unit who,float damage,Vector2 dir)
        {
            if(who==player) hurt++;
            else dealt+=damage;
            campHud.Hit(who,damage,dir);
        }

        void RestartCamp()
        {
            if(reloading) return;
            reloading=true;
            Time.timeScale=oldScale;
            SceneManager.LoadScene(gameObject.scene.name);
        }

        void CottagePause()
        {
            bool pause=Keyboard.current?.escapeKey.wasPressedThisFrame==true ||
                Gamepad.current?.startButton.wasPressedThisFrame==true;
            if(campMenu.Open)
            {
                var result=campMenu.Tick(pause);
                if(result==CampMenu.Decision.None)return;
                Time.timeScale=oldScale;
                if(result==CampMenu.Decision.Quit)
                {
                    SceneManager.LoadScene("Title");
                    return;
                }
                player.RoomCleared();
                resuming=true;
                return;
            }
            if(resuming){resuming=false;player.InStory=false;}
            if(!pause)return;
            // TickArmory restores the chosen blade on the first unpaused frame.
            if(armory)armory.parent.gameObject.SetActive(false);
            player.InStory=true;
            campMenu.Show();
            Time.timeScale=0;
        }

        internal void TickCamp()
        {
            if(InCottage && campMenu!=null){CottagePause();return;}
            if(Camp==null || reloading) return;
            if(!huntingCamp) { TickWoodsInput(); return; }
            var key=Keyboard.current;
            var pad=Gamepad.current;
            bool pause=key?.escapeKey.wasPressedThisFrame==true || pad?.startButton.wasPressedThisFrame==true;
            bool retry=key?.f5Key.wasPressedThisFrame==true;
            if(campMenu.Open)
            {
                switch(campMenu.Tick(pause))
                {
                    case CampMenu.Decision.Close:
                        Time.timeScale=oldScale;
                        campHud.RefreshControls();
                        // Consume the resume click or pad confirm before reading it as a strike or roll.
                        resuming=true;
                        player.RoomCleared();
                        break;
                    case CampMenu.Decision.Retry: RestartCamp(); break;
                    case CampMenu.Decision.Quit:
#if UNITY_EDITOR
                        UnityEditor.EditorApplication.isPlaying=false;
#else
                        Application.Quit();
#endif
                        break;
                }
                return;
            }
            if(pause)
            {
                campMenu.Show();
                Camp.Paused=true;
                Time.timeScale=0;
                return;
            }
            if(retry) { RestartCamp(); return; }
            if(resuming)
            {
                resuming=false;
                Camp.Paused=!CampStarted || ending;
            }
            if(ending)
            {
                if(Time.time>campFinish+.65f && (controls["Interact"].WasPressedThisFrame() ||
                    key?.spaceKey.wasPressedThisFrame==true)) RestartCamp();
                return;
            }
            if(!CampStarted)
            {
                campStart=Time.time;
                if(controls.Movement.sqrMagnitude<.01f && !controls["Guard"].IsPressed() &&
                    !controls["Attack"].IsPressed() && !controls["Skill"].IsPressed() &&
                    !controls["Slot1"].WasPressedThisFrame() && !controls["CampRoll"].WasPressedThisFrame() &&
                    !controls["Interact"].WasPressedThisFrame()) return;
                CampStarted=true;
                Camp.Paused=false;
            }
            if(!player.Dead && controls["Slot1"].WasPressedThisFrame())
            {
                player.UsingGamepad=controls["Slot1"].activeControl?.device is Gamepad;
                player.SelectSlot(0);
            }
            if(!player.Dead && Enemy.Alive.Count>0) return;
            campFinish=Time.time;
            ending=Camp.Paused=true;
            player.StopKnockback();
            if(!player.Dead)
            {
                player.RoomCleared();
                player.FinishStrike(fallenAt);
            }
            else foreach(var foe in Enemy.Alive) if(foe) foe.EndEncounter();
            GameSound.Play(player.Dead?"Fall":"Draw",.52f,player.Dead?.78f:.92f);
        }

        static float FollowAxis(float anchor,float at,float zone) =>
            Mathf.Clamp(anchor,at-zone,at+zone);

        Vector2 ClampView(Vector2 point)
        {
            var extra=(Camp.PlayArea.size-CampField.Bounds.size)*.5f;
            return new Vector2(Mathf.Clamp(point.x,-4-extra.x,4+extra.x),
                Mathf.Clamp(point.y,-2.5f-extra.y,3.5f+extra.y));
        }

        void TrackCamp()
        {
            Vector2 target=(Vector2)player.transform.position+Vector2.up*.82f;
            float dt=Time.deltaTime;
            focus.x=FollowAxis(focus.x,target.x,.92f);
            focus.y=FollowAxis(focus.y,target.y,.56f);
            var aim=player.Facing;
            // Ease out near the mouse origin so that camera lead cannot reverse the aim.
            float scale=1;
            if(!player.UsingGamepad && Mouse.current!=null)
            {
                var diff=Mouse.current.position.ReadValue()-(Vector2)follow.WorldToScreenPoint(target);
                scale=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.06f,.26f,diff.magnitude/Mathf.Max(1,follow.pixelHeight)));
            }
            lead=Vector2.Lerp(lead,aim*scale*options.LookAhead*(player.ChargeTier>0?1.48f:1.12f),
                1-Mathf.Exp(-dt*8));
            Vector2 desired=focus+lead;
            if(Camp.Royal && wildKing && !wildKing.Dead)
            {
                // Keep the head and spear clear of the life bar during the king's sidestep.
                var king=(Vector2)wildKing.transform.position;
                var middle=(target+king+Vector2.up*1.42f)*.5f;
                desired=Vector2.Lerp(desired,middle,.56f);
                desired.x=Mathf.Clamp(desired.x,target.x-9,target.x+9);
                desired.y=Mathf.Clamp(desired.y,target.y-4.9f,target.y+4.4f);
                if(Mathf.Abs(king.x-desired.x)<4.55f)
                    desired.y=Mathf.Max(desired.y,Mathf.Min(king.y-1.97f,target.y+4.4f));
            }
            desired=ClampView(desired);
            if(dt>0) track=Vector2.SmoothDamp(track,desired,ref cameraSpeed,.14f,32,dt);
            var shake=(Vector2)player.CameraOffset*options.Shake;
            Vector2 snapped=track+shake;
            float unit=13.5f/Mathf.Max(1,follow.pixelHeight);
            snapped.x=Mathf.Round(snapped.x/unit)*unit;
            snapped.y=Mathf.Round(snapped.y/unit)*unit;
            follow.transform.position=new Vector3(snapped.x,snapped.y,-10);
            player.CampCameraKick=snapped-track;
        }

        void DrawCamp()
        {
            if(Camp==null || !follow || reloading) return;
            viewport.Apply(follow);
            if(CampStarted && !campMenu.Open) TrackCamp();
            scenery.Draw(player.transform.position);
            trails.Draw();
            campHud.Draw(this,commander,campMenu.Open,ending?Time.time-campFinish:0,hurt,dealt);
        }

        void DisposeCamp()
        {
            if(Camp==null) return;
            Camp.Wounded-=OnCampHit;
            Time.timeScale=oldScale;
            Cursor.visible=wasCursorVisible;
            scenery?.Dispose();
            trails?.Dispose();
            campHud?.Dispose();
        }
    }
}
