using System;
using System.Collections.Generic;
using UnityEngine;
using DongHwa.Common;

namespace DongHwa.Zone
{
    public partial class Enemy : Unit
    {
        public static readonly List<Enemy> Alive = new();
        [SerializeField] float speed = 1.6f;
        [SerializeField] float range = 1f;
        [SerializeField] float windup = .5f;
        [SerializeField] float cooldown = 1.2f;
        [SerializeField] Color windupColor = new(1f, .85f, .2f);

        public event Action<Enemy> Killed;
        Player target;
        KingBattle king;
        bool retired;
        float retiredAt, arrivedAt = -1, hesitateUntil;
        public bool King => king != null;
        public int RoyalPhase => king?.RoyalPhase ?? 0;
        public string RoyalCue => king?.RoyalCue;
        public float? IncomingRift => king?.IncomingRift;
        public bool BreakingCrown => king?.BreakingCrown == true;
        public bool RoyalScenePlaying => king?.RoyalScenePlaying == true;
        public bool TryBeginRoyalScene() => king?.TryBeginRoyalScene() == true;
        public bool TickRoyalScene() => king?.TickRoyalScene() == true;
        internal Vector2? SpearTip => king?.SpearTip;
        public bool Staggered => king?.Staggered == true || Field!=null && Time.time<stunUntil;
        public bool FinishedOpening { get; private set; }

        public void SetKing(Func<Vector2,Enemy> summon, bool entrance = false)
        {
            boss = true;
            fur = body.sharedMaterial; // Atlas lighting is applied after the hit flash.
            hitLight = Resources.Load<Material>("WoundFlash");
            baseColor = body.color = Color.white;
            king = new KingBattle(this, body, target, summon, entrance);
        }

        internal void JoinPack()
        {
            windup = .80f;
            speed = 3.15f;
            cooldown = 2.1f;
        }

        // Once a warning is on the ground, keep the next attacker circling.
        internal static bool OtherAttacking(Enemy unit)
        {
            foreach (var other in Alive)
                if (other && other != unit && other.enabled && (other.WindingUp || other.Leaping ||
                    other.Calling || (!unit.Leader && other.target == unit.target && other.HornReady)))
                    return true;
            return false;
        }

        internal void EndEncounter()
        {
            if (retired) return;
            retired = true;
            retiredAt = Time.time;
            StopKnockback();
            king?.Halt();
            if (approach) approach.enabled = false;
            packView?.Warning(false, false, aim, 0, 0);
            campView?.Hide();
            if (claw != null) foreach (var line in claw) line.enabled = false;
            body.sharedMaterial = fur;
            body.color = baseColor;
            if (!King)
            {
                Enter(State.Watch);
                aim = ((Vector2)transform.position - (Vector2)target.transform.position).normalized;
                heading = aim;
                body.flipX = aim.x > 0;
            }
        }
        ForestHunt hunt;
        internal void ActivateScout(ForestHunt owner,Player hero)
        {
            hunt=owner;
            Init(hero,ZoneRules.MonsterHp(0),ZoneRules.MonsterDamage(0));
        }
        internal void Patrol(Vector2 step)
        {
            Move(step);
            stride=(stride+step.magnitude*3.7f)%4;
            state=State.Chase;
        }
        internal void LookEast(bool east,bool stopped)
        {
            body.flipX=east;
            if(stopped) state=State.Watch;
        }
        float damage, nextAttack, stunUntil, recoilUntil, began, stride, travel;
<<<<<<< HEAD
        bool struck, boss, warned;
        Vector2 aim, uncheckedStart;
        Sprite[] poses;
=======
        bool struck, boss;
        Vector2 aim;
        PackArt pack;
        public PackRank Rank { get; private set; }
        Vector2 look = Vector2.down;
        Enemy leader;
        Vector2 muster;
        float nextCall, callingUntil, gatherUntil, rushUntil;
        public bool Calling => !Dead && Time.time < callingUntil;
        public bool FollowingOrder => leader && leader.isActiveAndEnabled && !leader.Dead && Time.time < rushUntil;
<<<<<<< Updated upstream
=======
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
>>>>>>> Stashed changes
        SpriteRenderer[] claw;
        SpriteRenderer approach;
        const float Behind = .2f;
        float ClawRadius => Field!=null && Role==PackRole.Elite ? LandingRadius : range*.85f;
        Vector3 rest;
        Material fur, hitLight;
        float lightUntil;
        float leapFraction, kickStart = -1f, kickHeight;
        const float LiftDuration = .36f;

        // A kick lifts only the drawing. The foot shadow and the next stab keep the
        // same ground contact. The king cannot be juggled out of a committed attack.
        public void Recoil(Vector2 direction, float speed, float stun, float lift = 0f)
        {
            if (Dead || King || Committed) return;
            if (stun > 0) Stun(stun);
            Push(direction.normalized * (boss || Plated ? speed * .35f : speed));
            if (lift <= 0 || boss || Plated) return;
            kickStart = Time.time;
            kickHeight = lift;
        }
        enum State { Watch, Chase, Crouch, Leap, Recover, Rally, Fall }
        State state;
        public bool WindingUp => king?.WindingUp ?? (state == State.Crouch);
        public bool Leaping => king?.Striking ?? (state == State.Leap);

        public void Init(Player player, float health, float power)
        {
            target = player;
            damage = power;
            MaxHp = Hp = health;
            nextCall = Time.time + 1.1f;
            Alive.Add(this);
        }

<<<<<<< Updated upstream
        internal void SetPack(PackArt art, PackRank rank, Player owner, Sprite shadow)
        {
=======
<<<<<<< HEAD
        bool facesEast;
        public void SetWolf(Sprite[] frames, bool isBoss, Player owner=null)
        {
            if(owner) target=owner;
            poses = frames;
            facesEast = frames.Length>0 && frames[0] && HuntAtlas.Native(frames[0].texture.name);
=======
        internal void SetPack(PackArt art, PackRank rank, Player owner, Sprite shadow)
        {
>>>>>>> Stashed changes
            pack = art;
            Rank = rank;
            target = owner;
            SetShadow(shadow, rank==PackRank.Wolf ? .675f : rank==PackRank.King ? 1.76f : 1.14f);
<<<<<<< Updated upstream
=======
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
>>>>>>> Stashed changes
            rest = body.transform.localPosition;
            if (!isBoss && target && !target.InForest)
            {
                arrivedAt = Time.time;
                body.flipX = transform.position.x < target.transform.position.x;
            }
            fur = body.sharedMaterial;
            hitLight = Resources.Load<Material>("WoundFlash");
            approach = new GameObject("Claw reach").AddComponent<SpriteRenderer>();
            approach.transform.SetParent(transform,false);
            approach.sprite = target.Fx.ClawReach;
            approach.drawMode = SpriteDrawMode.Sliced;
            approach.sortingOrder = -5901;
            approach.enabled = false;
            claw = new SpriteRenderer[3];
            for (int i=0;i<3;i++)
            {
                var line = new GameObject("Claw warning").AddComponent<SpriteRenderer>();
                line.transform.SetParent(transform,false);
                line.sprite = target.Fx.Pixel;
                line.sortingOrder = -5900; // Enemy warnings above the player's ground guides.
                line.enabled = false;
                claw[i]=line;
            }
            boss = rank == PackRank.King;
            body.sprite = pack.Frame(rank,0,look);
            body.transform.localScale = Vector3.one * PackArt.Scale(rank);
            baseColor = body.color = Color.white;
            if (InForest) speed = 3.1f;
        }

        // Only idle/chasing wolves answer. Committed leaps keep their original target.
        bool CallPack()
        {
            if (Rank != PackRank.Commander || Time.time < nextCall) return false;
            nextCall = Time.time + .45f;
            int count = 0;
            Vector2 side = Vector2.Perpendicular(look);
            foreach (var wolf in Alive)
            {
                if (wolf.Rank != PackRank.Wolf || wolf.target != target || wolf.InForest != InForest ||
                    !wolf.isActiveAndEnabled || wolf.FollowingOrder || wolf.state != State.Watch && wolf.state != State.Chase ||
                    (wolf.transform.position-transform.position).sqrMagnitude > 81) continue;
                Vector2 point = (Vector2)transform.position + side * (count%2==0 ? .91f : -.91f)
                    + look * (.56f - count/2*.84f);
                if (InForest && (!ForestMap.CanStand(point) || !ForestRoutes.Clear(wolf.transform.position,point))) continue;
                wolf.leader = this;
                wolf.muster = point;
                wolf.gatherUntil = Time.time + .66f;
                wolf.rushUntil = wolf.gatherUntil + 1.75f;
                if (++count == 4) break;
            }
            if (count == 0) return false;
            callingUntil = Time.time + .66f;
            nextCall = Time.time + 5.2f;
            Enter(State.Watch);
            return true;
        }

        void Enter(State next)
        {
            state = next;
            began = Time.time;
        }

        public void Deflect(Vector2 away)
        {
            if (Dead) return;
            if (King) { king.Deflect(); return; }
            FinishedOpening = true;
            Interrupt(Leader ? .94f : Plated ? .78f : .52f);
            nextAttack=Time.time+cooldown;
            // Let the parry read and the counter begin before another nearby
            // wolf crouches. Don't rewind any attack already under way.
            if (!boss && target && !InForest)
            {
                foreach (var other in Alive)
                    if (other && other!=this && !other.boss && other.target==target &&
                        Vector2.Distance(target.transform.position,other.transform.position)<3.6f)
                        other.hesitateUntil=Time.time+.32f;
            }
            // Avoid pushing the parried wolf beyond the counter's reach.
            Push(away.normalized*(Leader?2.4f:boss?5f:5.65f));
        }

        public void Stun(float seconds)
        {
            // A committed boss leap can still be parried, but cannot be cancelled by holding attack.
            if (Dead || King || seconds <= 0 || Committed) return;
            if (Calling) { BreakCall(); return; }
            Interrupt(Plated ? .40f * seconds : seconds);
        }

        void Interrupt(float seconds)
        {
            stunUntil = Mathf.Max(stunUntil, Time.time + seconds);
            Enter(State.Watch);
        }

        public override void TakeHit(float amount, Vector2 dir)
        {
            // A delayed impact must not finish the trial while its combat
            // clock is suspended. The first resumed frame accepts damage.
            if (Dead || (RoyalScenePlaying && Field?.Paused==true)) return;
            hunt?.Alarm();
            CatchBlade(amount,dir);
            if(amount>0)
            {
                AlertResidents();
                if(OffGuard)amount*=1.25f;
            }
            if (hitLight && amount > 0 && (Field==null || Field.Flashes))
            {
                lightUntil = Time.time + (Field?.Woods==true ? (King ? .03f : .038f) : .067f);
                body.sharedMaterial = hitLight;
            }
            if (Calling && amount > 0) BreakCall();
            base.TakeHit(amount, King || Committed || Plated ? Vector2.zero : dir);
            if (King)
            {
                // The king's upper body reacts to damage independently of
                // normal wolf knockback and player hit-pause calculations.
                if (amount>0 && !Dead) king.Absorb(dir,amount);
                return;
            }
            if (!Dead && !Leaping && !WindingUp) recoilUntil = Time.time + (Field?.Woods==true ? .065f : .105f);
        }

        void Update()
        {
            if (Field!=null && Field.Paused) return;
            if (retired || Dead || !target || target.Dead || Time.time < stunUntil || Time.time < recoilUntil) return;
            if (King) { king.Tick(); return; }
            if (Field!=null) { TickCamp(); return; }
            if(hunt!=null && !hunt.Alert) return;
            if (Calling) return;
            float age = Time.time - began;
            if (Calling)
            {
                Gather();
                if (age >= CallDuration) CompleteCall();
                return;
            }
            if (state == State.Recover && age < .38f) return;
            if (WindingUp)
            {
                if (!warned && age>=Preparation-.10f && poses!=null)
                {
                    warned=true;
                    Vector2 offset = Leader ? new Vector2(aim.x*.38f,1.43f) :
                        new Vector2(body.flipX ? .49f : -.49f,.57f) * size;
                    Vector2 eye = (Vector2)transform.position + offset;
                    target.Fx.ReadyGlint(eye,false);
                }
                if (age < Preparation) return;
                Enter(State.Leap);
                GameSound.Play("Air", Plated ? .54f : .29f, Plated ? .74f : 1.16f);
                leapFraction = 0;
                uncheckedStart = transform.position;
                target.Fx.Dust(transform.position,-aim);
                struck = false;
                age = 0;
            }
            if (Leaping)
            {
                // 예고 때 정한 방향을 유지한다. 한 프레임 이동이 길어도 실제 이동 구간을 검사한다.
                float u = Mathf.Clamp01(age / LeapTime);
                float next = u*u*(3-2*u);
                // Leave the parry lead-in intact. A long charge can cross an
                // adjacent player during it, so sweep the unchecked first steps
                // together on the first contact frame instead of losing them.
                Vector2 start = Role == PackRole.Hunter ? (Vector2)transform.position : uncheckedStart;
                Move(aim * (travel * (next - leapFraction)));
                if (u >= .24f) uncheckedStart = transform.position;
                leapFraction = next;
                Vector2 step = (Vector2)transform.position - start;
                Vector2 delta = (Vector2)target.transform.position - start;
                float along = Mathf.Clamp01(Vector2.Dot(delta, step) / Mathf.Max(.00001f, step.sqrMagnitude));
                if (!struck && u >= .24f && (delta - step * along).magnitude < ClawRadius &&
                    Vector2.Dot(delta, aim) >= -Behind && (!InForest || ForestRoutes.Clear(transform.position,target.transform.position)))
                {
                    struck = true;
                    target.ReceiveStrike(this,damage,aim);
                    if (!Leaping) return;
                }
                if (u >= 1) FinishLeap();
                return;
            }

            Vector2 d = target.transform.position - transform.position;
            float distance = d.magnitude;
            bool blocked=hunt!=null && (distance>5f || !ForestRoutes.Clear(transform.position,target.transform.position));
<<<<<<< Updated upstream
            if (distance > .01f) look = d/distance;
            if (Rank == PackRank.Wolf)
            {
                if (Mathf.Abs(d.x) > .05f) body.flipX = d.x > 0;
            }
            else
            {
                body.flipX = d.x < 0;
                if (CallPack()) return;
            }
            if (FollowingOrder && Time.time < gatherUntil)
            {
                Vector2 offset = muster-(Vector2)transform.position;
                if (Mathf.Abs(offset.x) > .05f) body.flipX = offset.x > 0;
                Patrol(Vector2.ClampMagnitude(offset,Time.deltaTime*5.6f));
                return;
            }
            if (!blocked && distance <= range + (boss ? 1f : 1.65f) && Time.time >= nextAttack)
=======
<<<<<<< HEAD
            if (distance > .001f) heading = d / distance;
            if (!Leader && Mathf.Abs(d.x) > .05f) body.flipX = d.x > 0;
            if (StartCall() || FormPincer()) return;
            bool waiting = !blocked && distance <= AggroRange && (Time.time<hesitateUntil || OtherAttacking(this));
            if (!blocked && !waiting && distance <= AggroRange && Time.time >= nextAttack && !Flanking(distance))
=======
            if (distance > .01f) look = d/distance;
            if (Rank == PackRank.Wolf)
>>>>>>> Stashed changes
            {
                if (Mathf.Abs(d.x) > .05f) body.flipX = d.x > 0;
            }
            else
            {
                body.flipX = d.x < 0;
                if (CallPack()) return;
            }
            if (FollowingOrder && Time.time < gatherUntil)
            {
                Vector2 offset = muster-(Vector2)transform.position;
                if (Mathf.Abs(offset.x) > .05f) body.flipX = offset.x > 0;
                Patrol(Vector2.ClampMagnitude(offset,Time.deltaTime*5.6f));
                return;
            }
            if (!blocked && distance <= range + (boss ? 1f : 1.65f) && Time.time >= nextAttack)
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
            {
                BeginCharge(d, false);
                return;
            }
            if (waiting && distance < 2.1f)
            {
                // Spread the pack instead of piling bodies directly over the hero.
                Vector2 radial = distance > .01f ? -d/distance : Vector2.up;
                Vector2 tangent = Vector2.Perpendicular(radial) * (GetInstanceID() % 2 == 0 ? 1 : -1);
                Vector2 away = Vector2.zero;
                foreach (var other in Alive)
                {
                    if (!other || other == this) continue;
                    Vector2 gap = transform.position - other.transform.position;
                    if (gap.sqrMagnitude < 2.25f) away += gap.normalized*(1.5f - gap.magnitude);
                }
                Vector2 side = radial * (1.67f - distance) + tangent * .34f + away;
                Vector2 start = transform.position;
                Move(Vector2.ClampMagnitude(side,1) * (speed * Time.deltaTime));
                stride = (stride + Vector2.Distance(start, transform.position) * 3.7f) % 4f;
                state = State.Chase;
                return;
            }
            if (!blocked && distance <= range)
            {
                // 착지 후 겹친 채 다음 공격을 준비하지 않도록 한 발 물러난다.
                if (distance < range*.9f)
                {
                    Vector2 back = distance > .01f ? -d/distance : aim;
                    Move(back * Mathf.Min(range*.9f-distance,Time.deltaTime*speed));
                }
                state = State.Watch;
                return;
            }
            Vector2 before = transform.position;
            Vector2 pursuit = blocked ? hunt.Track(before) : d.normalized;
            if (Flanking(distance))
                pursuit = pursuit * .43f + Vector2.Perpendicular(pursuit) * flankSign;
            foreach (var other in Alive)
            {
                if (other == this) continue;
                Vector2 gap = before-(Vector2)other.transform.position;
                if (gap.sqrMagnitude < 2.25f)
                    pursuit += gap.normalized * (1.5f-gap.magnitude)*(blocked ? .38f : 1);
            }
            float pace = hunt!=null && distance>4 ? 4.45f : speed;
<<<<<<< Updated upstream
            if (FollowingOrder) pace *= 1.4f;
=======
<<<<<<< HEAD
            if (FollowingOrder) pace *= 1.45f;
=======
            if (FollowingOrder) pace *= 1.4f;
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
>>>>>>> Stashed changes
            Move(pursuit.normalized * Mathf.Min(Mathf.Max(.1f,distance-range*.8f),pace*Time.deltaTime));
            float moved = Vector2.Distance(before, transform.position);
            stride = (stride + moved * 3.7f) % 4f;
            state = moved > .00001f ? State.Chase : State.Watch;
        }

        int Frame(float age)
        {
            if (Dead) return 12 + Mathf.Min(3, (int)(age * 10f));
            if (Time.time < recoilUntil || Time.time < stunUntil) return 12;
<<<<<<< Updated upstream
            if (Calling) return 16;
=======
<<<<<<< HEAD
            if (Calling) return CallProgress < .18f ? 16 : CallProgress < .4f ? 17 : 18;
=======
            if (Calling) return 16;
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
>>>>>>> Stashed changes
            switch (state)
            {
                case State.Crouch: return age < Preparation * .35f ? 2 : age < Preparation * .8f ? 3 : 8;
                case State.Leap: return age < LeapTime*.56f ? 9 : 10;
                case State.Recover: return age < .22f ? 11 : 2;
                case State.Chase: return 4 + (int)stride;
                default: return Mathf.Repeat(Time.time + GetInstanceID() % 7 * .3f, 2.6f) < .58f ? 1 : 0;
            }
        }

        protected override void LateUpdate()
        {
            if (Field!=null && (!Field.Paused || Dead)) SlideAfterImpact();
            base.LateUpdate();
<<<<<<< Updated upstream
=======
<<<<<<< HEAD
            if (lightUntil > 0 && Time.time >= lightUntil)
            {
                body.sharedMaterial = fur;
                lightUntil = 0;
            }
            if (King) { king.Draw(); return; }
            if (Leader) packView.Call(Calling, CallProgress, muster, CanReinforce);
            if (retired && poses != null)
            {
                float t = Time.time - retiredAt;
                float run = Mathf.Max(0, t - .18f);
                if (run > 0) Move(aim * (Time.deltaTime * 3.8f));
                body.transform.localPosition=rest;
                body.transform.localScale=Vector3.one * (boss ? 2.5f : size);
                int retreat = run<=0 ? 2 : 4+(int)(run*13)%4;
                if (!Leader && Role!=PackRole.Archer) body.sprite = poses[retreat];
                body.color = new Color(.78f,.67f,.73f,1-Mathf.InverseLerp(.26f,.68f,run));
                packView?.Pose(retreat, heading, false);
                OrientWolf();
                if (t>1) gameObject.SetActive(false);
                return;
            }
            if (poses == null) return;
            float age = Mathf.Max(0,Time.time - began);
            int frame = HasCycle ? ReadPack(age) : Unaware ? WatchFrame() : OffGuard ? 8 : Frame(age);
            if (!Leader && Role!=PackRole.Archer) body.sprite = poses[frame];
            float load = WindingUp ? Mathf.Clamp01(age/Mathf.Max(.01f,Preparation)) : 0;
            float arrival = Mathf.Clamp01(1 - (Time.time - arrivedAt)/.16f);
            float lift = Leaping ? Mathf.Sin(Mathf.PI*Mathf.Clamp01(age/LeapTime)) : 0;
            if (Field!=null) lift *= Role==PackRole.Elite ? 3 : Role==PackRole.Archer ? 0 : .45f;
            float land = state == State.Recover ? Mathf.Clamp01(1-age/.12f) : 0;
            float kickPhase = Mathf.Clamp01((Time.time - kickStart) / LiftDuration);
            float airborne = kickHeight * 4 * kickPhase * (1 - kickPhase);
            if (arrival > 0 && !Dead)
            {
                // Feet settle onto the preannounced shadow; never hide an active attacker.
                body.color = Color.Lerp(body.color,new Color(.24f,.13f,.21f,.65f),arrival);
                land = Mathf.Max(land,1-Mathf.Abs(2*arrival-1));
            }
            body.transform.localPosition = rest + Vector3.up*(lift*.39f + airborne + arrival*arrival*.19f) - (Vector3)aim*(load*.13f);
            float squash = load*.12f+land*.2f - airborne*.14f;
            body.transform.localScale = new Vector3(1+squash*.6f+lift*.08f,1-squash,1)*(boss?2.5f:size);
            // Claw marks indicate direction. The outer edge includes the collision
            // radius at the sides and landing, then recedes behind the leaping wolf.
            bool lane = Field==null || !(TwoLunges || Role==PackRole.Archer);
            approach.enabled = lane && (WindingUp || (Leaping && !struck));
            if (approach.enabled)
            {
                float pending = Field==null && Leaping && Role != PackRole.Hunter
                    ? Vector2.Dot((Vector2)transform.position - uncheckedStart, aim) : 0;
                float left = WindingUp ? travel : travel*(1-leapFraction)+pending;
                float radius = ClawRadius;
                float offset = Field!=null && Leaping ? pawReach*leapFraction : 0;
                approach.transform.localPosition = aim*(offset-Behind-pending);
                approach.transform.right = aim;
                approach.transform.localScale = new Vector3(radius,radius,1);
                approach.size = new Vector2((left+Behind)/radius+1,2);
                approach.color = new Color(1,1,1,WindingUp ? .65f+.35f*load : 1-leapFraction*.65f);
            }
=======
>>>>>>> Stashed changes
            if (pack == null) return;
            float age = Time.time - began;
            body.sprite = pack.Frame(Rank,Frame(age),look);
            float load = WindingUp ? Mathf.Clamp01(age/Mathf.Max(.01f,windup)) : 0;
            float lift = Leaping ? Mathf.Sin(Mathf.PI*Mathf.Clamp01(age/.22f)) : 0;
            float land = state == State.Recover ? Mathf.Clamp01(1-age/.12f) : 0;
            body.transform.localPosition = rest + Vector3.up*(lift*.39f) - (Vector3)aim*(load*.13f);
            float squash = load*.12f+land*.2f;
            body.transform.localScale = new Vector3(1+squash*.6f+lift*.08f,1-squash,1)*PackArt.Scale(Rank);
<<<<<<< Updated upstream
=======
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
>>>>>>> Stashed changes
            for (int i=0;i<claw.Length;i++)
            {
                var line = claw[i];
                line.enabled = lane && WindingUp;
                if (!line.enabled) continue;
                float tip = travel+ClawRadius*(i==1?.74f:.53f);
                float length = tip*(.35f+load*.65f);
                line.transform.right = aim;
                line.transform.localPosition = aim*(tip-length*.5f) + Vector2.Perpendicular(aim)*((i-1)*.17f);
                line.transform.localScale = new Vector3(length,.037f+.04f*load,1);
                line.color = Color.Lerp(new Color(.7f,.035f,.025f,.45f),new Color(1,.38f,.12f,1),load*load);
            }
            if (Dead) body.color = new Color(.78f,.67f,.73f,1 - Mathf.InverseLerp(.42f,.68f,age));
            packView?.Warning(WindingUp, TwoLunges && !followUp, aim, travel + ClawRadius, load);
            if (Field!=null) DrawCamp(load);
            ShowIntent(load);
            FinishPackPose(frame,age);
            packView?.Pose(frame, heading, Dead);
            OrientWolf();
        }

        void OrientWolf()
        {
            if(!facesEast) return;
            if(!Dead && Time.time>=lightUntil && !WindingUp)
            {
                var c=body.color;
                body.color=new Color(c.r*1.16f,c.g*1.15f,c.b*1.18f,c.a);
            }
            if(Leader || Role==PackRole.Archer) return;
            var scale=body.transform.localScale;
            scale.x=-Mathf.Abs(scale.x);
            body.transform.localScale=scale;
        }

        protected override Color CurrentColor => King ? baseColor : Time.time < stunUntil ? Color.gray :
            WindingUp ? Color.Lerp(baseColor, windupColor, Mathf.Clamp01((Time.time-began)/Mathf.Max(.01f,Preparation))) : baseColor;

        protected override void OnDeath()
        {
            king?.Fall();
            Enter(State.Fall);
            Alive.Remove(this);
            Killed?.Invoke(this);
<<<<<<< Updated upstream
            Destroy(gameObject, pack != null ? .7f : 0);
=======
<<<<<<< HEAD
            Destroy(gameObject, King ? 4.48f : HasCycle ? BodyLife+.09f : poses != null ? .7f : 0);
=======
            Destroy(gameObject, pack != null ? .7f : 0);
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
>>>>>>> Stashed changes
        }

        void OnDestroy()
        {
            king?.Dispose();
            packView?.Dispose();
            campView?.Dispose();
            Alive.Remove(this);
        }
    }
}
