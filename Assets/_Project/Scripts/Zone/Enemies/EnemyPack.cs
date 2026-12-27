using System;
using DongHwa.Common;
using UnityEngine;

namespace DongHwa.Zone
{
    public enum PackRole { Hunter, Flanker, Brute, Elite, Commander, Archer }

    public partial class Enemy
    {
        public PackRole Role { get; private set; }
        public bool Calling => state == State.Rally;
        public float CallProgress => Calling ? Mathf.Clamp01((Time.time - began) / CallDuration) : 0;
        public bool FollowingUp => followUp && (WindingUp || Leaping);

        float CallDuration => Field!=null ? 2.05f : 1.55f;
        const float CommanderBreak = 1.05f;
        PackView packView;
        Func<Vector2,Enemy> reinforcement;
        float size = 1;
        internal static float PackSize(PackRole role) => role switch
        {
            PackRole.Archer => .81f,
            PackRole.Flanker => .94f,
            PackRole.Brute => 1.32f,
            PackRole.Elite => 1.15f,
            _ => 1
        };
        float flankUntil, flankSign, callAfter;
        int formationSlot, assigned;
        Enemy commander;
        float rushUntil;
        bool followUp, signalled;
        public bool FollowingOrder => commander && commander.isActiveAndEnabled && !commander.Dead &&
            !commander.retired && (commander.Calling || Time.time < rushUntil);
        Vector2 heading = Vector2.down, muster;

        bool Leader => Role == PackRole.Commander;
        bool Plated => Leader || Role == PackRole.Brute;
        bool TwoLunges => Role == PackRole.Elite;
        bool CanReinforce => reinforcement != null && Alive.Count < (Field==null ? 4 : Field.Woods ? ZoneRules.MaxAlive : 7) &&
            (Field == null || (Field.Stand(muster) && Field.InView(muster) && (!Field.Woods || MusterClear(muster))));
        bool HornReady => Leader && !signalled && !retired && !Dead &&
            Time.time >= callAfter && Time.time >= stunUntil && Time.time >= recoilUntil &&
            Time.time >= hesitateUntil && (reinforcement != null || Alive.Count > 1);
        bool Committed => (boss || Plated) && (WindingUp || Leaping);
        float LeapTime => Role switch
        {
            PackRole.Archer => Mathf.Max(.11f,travel / 15),
            PackRole.Elite when Field != null => .38f,
            PackRole.Hunter when Field != null => .14f,
            PackRole.Flanker => .20f,
            PackRole.Brute => .33f,
            PackRole.Commander => .28f,
            _ => .22f
        };
        float AggroRange => Role switch
        {
            PackRole.Flanker => 3.2f,
            PackRole.Brute => 4.65f,
            PackRole.Elite => 3.85f,
            PackRole.Commander => 4.1f,
            _ => range + (boss ? 1f : 1.65f)
        };

        // The encounter owns HP, damage, spawn limits and the summoned wolf.
        // These are one-time movement, posture and art bindings for an ordinary prefab.
        public void SetPackRole(PackRole role, Func<Vector2,Enemy> summon = null)
        {
            if (Field != null) PrepareCamp(role);
            if (role == PackRole.Hunter) return;
            if (poses == null || !target || boss || packView != null)
                throw new InvalidOperationException("Bind a new non-boss wolf before assigning its pack role.");

            Role = role;
            size = PackSize(role);
            Vector2 toHero = target.transform.position - transform.position;
            if (toHero.sqrMagnitude > .001f) heading = toHero.normalized;
            switch (role)
            {
                case PackRole.Archer:
                    speed = 2.25f;
                    windup = .88f;
                    cooldown = 1.72f;
                    range = .34f;
                    baseColor = new Color(.87f,1f,.98f);
                    break;
                case PackRole.Flanker:
                    speed = 3.45f;
                    windup = .49f;
                    cooldown = 1.22f;
                    Vector2 side = Vector2.Perpendicular(heading);
                    // Cut toward the room's open side instead of skating along the wall.
                    flankSign = Vector2.Dot(side, (Vector2)transform.position - RoomCenter) < 0 ? 1 : -1;
                    flankUntil = Time.time + .78f;
                    break;
                case PackRole.Brute:
                    speed = 1.48f;
                    windup = .96f;
                    cooldown = 1.64f;
                    range = 1.32f;
                    break;
                case PackRole.Elite:
                    speed = 2.55f;
                    windup = .71f;
                    cooldown = 1.56f;
                    break;
                case PackRole.Commander:
                    speed = 2.32f;
                    windup = .82f;
                    cooldown = 1.2f;
                    range = 1.2f;
                    // Open with the horn, before a short mixed skirmish can be over.
                    // If an ally already signalled an attack, let that lane finish.
                    callAfter = nextAttack = Time.time + (Field!=null ? 2.15f : .55f);
                    reinforcement = summon;
                    break;
            }
            packView = new PackView(role, body,facesEast && poses.Length>=20 ? poses:null);
            body.transform.localScale = Vector3.one * size;
            packView.Pose(0, heading, false);
        }

        Vector2 RoomCenter => (WalkBounds ?? ZoneRun.Room).center;

        bool Flanking(float distance) =>
            Role == PackRole.Flanker && Time.time < flankUntil && distance > 1.25f;

        // One straight committed line per tell. Passing the hero creates room
        // for the returning lunge, but a wall must never turn a dash sideways.
        void BeginCharge(Vector2 delta, bool second)
        {
            followUp = second;
            aim = delta.sqrMagnitude > .000001f ? delta.normalized : Vector2.left;
            heading = aim;
            if (Mathf.Abs(aim.x) > .05f) body.flipX = aim.x > 0;
            travel = Mathf.Max(.1f, delta.magnitude - .38f);
            if (Role != PackRole.Hunter)
            {
                if (!second && TwoLunges) travel = delta.magnitude + 1.64f;
                if (Role == PackRole.Brute) travel = 5.35f;
                if (second) travel = Mathf.Min(4.4f, travel);
                Rect bounds = WalkBounds ?? ZoneRun.Room;
                Vector2 start = transform.position;
                if (Mathf.Abs(aim.x) > .0001f)
                    travel = Mathf.Min(travel, ((aim.x > 0 ? bounds.xMax : bounds.xMin) - start.x) / aim.x);
                if (Mathf.Abs(aim.y) > .0001f)
                    travel = Mathf.Min(travel, ((aim.y > 0 ? bounds.yMax : bounds.yMin) - start.y) / aim.y);
                travel = Mathf.Max(0, travel);
                if (Role == PackRole.Brute) GameSound.Play("Steel", .29f, .69f);
                else if (second) GameSound.Play("Blade", .40f, 1.27f);
            }
            warned = false;
            Enter(State.Crouch);
        }

        float Preparation => followUp ? .66f : windup;

        void FinishLeap()
        {
            target.Fx.Dust(transform.position,aim);
            if (Plated) GameSound.Play("Hammer", .43f, .75f);
            if (Role == PackRole.Flanker)
            {
                flankSign *= -1;
                flankUntil = Time.time + cooldown;
            }
            if (!followUp && TwoLunges && !target.Dead)
            {
                // No instant hit after a change of direction. The player gets
                // another full tell, with the enemy still holding the pack's turn.
                BeginCharge(target.transform.position - transform.position, true);
                return;
            }
            FinishedOpening = true;
            Enter(State.Recover);
            nextAttack = Time.time + cooldown;
        }

        bool StartCall()
        {
            if (!HornReady || (Field == null ? OtherAttacking(this) : !CanCallHere())) return false;
            signalled = true;
            Vector2 hero = target.transform.position;
            Vector2 offset = new Vector2(hero.x > RoomCenter.x ? -4 : 4, hero.y > RoomCenter.y ? -1 : 1);
            muster = ZoneRun.ClampToRoom(hero + offset, WalkBounds);
            if ((muster - (Vector2)transform.position).sqrMagnitude < 2.25f)
                muster = ZoneRun.ClampToRoom(muster + Vector2.up * (offset.y * 1.85f), WalkBounds);
            if (Field != null) FindMuster(hero);
            StopKnockback();
            Enter(State.Rally);
            Gather();
            GameSound.Play("Charge", .39f, .67f);
            return true;
        }

        // Enlist late arrivals as well as the wolves already in the room.
        // A full pack can still obey the order without another reinforcement.
        void Gather()
        {
            foreach (var wolf in Alive)
            {
                if (!wolf || !wolf.isActiveAndEnabled || wolf.boss || wolf.Leader || wolf.Pursuing || wolf.retired || wolf.Field != Field ||
                    wolf.target != target || wolf.WindingUp || wolf.Leaping || wolf.commander == this) continue;
                wolf.commander = this;
                wolf.formationSlot = assigned++ % (Field==null ? 3 : Field.Woods ? ZoneRules.MaxAlive : 6);
                wolf.rushUntil = 0;
            }
        }

        bool FormPincer()
        {
            if (!FollowingOrder || !commander.Calling) return false;
            Vector2 front = commander.heading;
            Vector2 wing = Vector2.Perpendicular(front);
            Vector2 offset = formationSlot switch
            {
                0 => wing*2.35f,
                1 => -wing*2.35f,
                _ => front*2.7f
            };
            Vector2 hero = target.transform.position;
            Vector2 post = ZoneRun.ClampToRoom(hero+offset,WalkBounds);
            if ((post-hero).sqrMagnitude < 1.6f)
                post = ZoneRun.ClampToRoom(post+(RoomCenter-hero).normalized*2.2f,WalkBounds);

            Vector2 start = transform.position;
            Vector2 step = post-start;
            // If our route would cross the hero, circle around the near side.
            Vector2 radial = start-hero;
            if (radial.sqrMagnitude < 2.25f && Vector2.Dot(step,radial) < 0)
                step += Vector2.Perpendicular(radial.normalized) * (formationSlot == 1 ? -3 : 3);
            Move(Vector2.ClampMagnitude(step,Mathf.Max(3.6f,speed)*Time.deltaTime));
            float moved = Vector2.Distance(start,transform.position);
            stride = (stride+moved*3.7f)%4;
            state = moved > .001f ? State.Chase : State.Watch;
            return true;
        }

        void CompleteCall()
        {
            Enter(State.Recover);
            nextAttack = Time.time + 1.24f;
            // Stagger departures, never the warnings. OtherAttacking still
            // protects each ally's full windup and attack from overlapping.
            foreach (var wolf in Alive)
            {
                if (!wolf || wolf.commander != this) continue;
                wolf.hesitateUntil = Mathf.Max(wolf.hesitateUntil, Time.time+.22f+.18f*wolf.formationSlot);
                wolf.rushUntil = Time.time+2.1f;
                wolf.flankUntil = 0;
            }
            GameSound.Play("Call", .50f, .67f);
            if (!CanReinforce) return;
            target.Fx.Dust(muster, Vector2.up);
            var guard = reinforcement(muster);
            if (guard) guard.hesitateUntil = Time.time + .65f;
        }

        void BreakCall()
        {
            // The window for approaching the leader is earned even on a killing blow.
            foreach (var wolf in Alive)
            {
                if (!wolf || wolf.commander != this) continue;
                wolf.commander = null;
                wolf.hesitateUntil = Mathf.Max(wolf.hesitateUntil,Time.time+.48f);
            }
            Interrupt(CommanderBreak);
            nextAttack = Time.time + CommanderBreak;
            GameSound.Play("Steel", .58f, .71f);
            target.Fx.Burst((Vector2)transform.position + Vector2.up*.62f, -heading, true);
        }
    }
}
