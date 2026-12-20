using System;
using System.Collections.Generic;
using UnityEngine;

namespace DongHwa.Zone
{
    public class Enemy : Unit
    {
        public static readonly List<Enemy> Alive = new();
        [SerializeField] float speed = 1.6f;
        [SerializeField] float range = 1f;
        [SerializeField] float windup = .5f;
        [SerializeField] float cooldown = 1.2f;
        [SerializeField] Color windupColor = new(1f, .85f, .2f);

        public event Action<Enemy> Killed;
        Player target;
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
        bool struck, boss;
        Vector2 aim;
        Sprite[] poses;
        SpriteRenderer[] claw;
        Vector3 rest;
        float leapFraction;
        enum State { Watch, Chase, Crouch, Leap, Recover, Fall }
        State state;
        public bool WindingUp => state == State.Crouch;
        public bool Leaping => state == State.Leap;

        public void Init(Player player, float health, float power)
        {
            target = player;
            damage = power;
            MaxHp = Hp = health;
            Alive.Add(this);
        }

        public void SetWolf(Sprite[] frames, bool isBoss, Player owner=null)
        {
            if(owner) target=owner;
            poses = frames;
            rest = body.transform.localPosition;
            claw = new SpriteRenderer[3];
            for (int i=0;i<3;i++)
            {
                var line = new GameObject("Claw warning").AddComponent<SpriteRenderer>();
                line.transform.SetParent(transform,false);
                line.sprite = target.Fx.Pixel;
                line.sortingOrder = -6900;
                line.enabled = false;
                claw[i]=line;
            }
            boss = isBoss;
            body.sprite = poses[0];
            body.transform.localScale = Vector3.one * (boss ? 2.5f : 1f);
            baseColor = body.color = boss ? new Color(1f, .73f, .65f) : Color.white;
            if (InForest) speed = 3.1f;
        }

        void Enter(State next)
        {
            state = next;
            began = Time.time;
        }

        public void Deflect(Vector2 away)
        {
            Stun(.52f);
            Push(away.normalized*(boss?5f:9f));
        }

        public void Stun(float seconds)
        {
            if (Dead || seconds <= 0) return;
            stunUntil = Mathf.Max(stunUntil, Time.time + seconds);
            Enter(State.Watch);
        }

        public override void TakeHit(float amount, Vector2 dir)
        {
            if (Dead) return;
            hunt?.Alarm();
            base.TakeHit(amount, dir);
            if (!Dead && !Leaping && !WindingUp) recoilUntil = Time.time + .105f;
        }

        void Update()
        {
            if (Dead || !target || target.Dead || Time.time < stunUntil || Time.time < recoilUntil) return;
            if(hunt!=null && !hunt.Alert) return;
            float age = Time.time - began;
            if (state == State.Recover && age < .38f) return;
            if (WindingUp)
            {
                if (age < windup) return;
                Enter(State.Leap);
                leapFraction = 0;
                target.Fx.Dust(transform.position,-aim);
                struck = false;
                age = 0;
            }
            if (Leaping)
            {
                // 예고 때 정한 방향을 유지한다. 한 프레임 이동이 길어도 실제 이동 구간을 검사한다.
                const float duration = .22f;
                float u = Mathf.Clamp01(age / duration);
                float next = u*u*(3-2*u);
                Vector2 start = transform.position;
                Move(aim * (travel * (next - leapFraction)));
                leapFraction = next;
                Vector2 step = (Vector2)transform.position - start;
                Vector2 delta = (Vector2)target.transform.position - start;
                float along = Mathf.Clamp01(Vector2.Dot(delta, step) / Mathf.Max(.00001f, step.sqrMagnitude));
                if (!struck && u >= .24f && (delta - step * along).magnitude < range * .85f &&
                    Vector2.Dot(delta, aim) >= -.2f && (!InForest || ForestRoutes.Clear(transform.position,target.transform.position)))
                {
                    struck = true;
                    target.ReceiveStrike(this,damage,aim);
                    if (!Leaping) return;
                }
                if (u >= 1)
                {
                    Enter(State.Recover);
                    target.Fx.Dust(transform.position,aim);
                    nextAttack = Time.time + cooldown;
                }
                return;
            }

            Vector2 d = target.transform.position - transform.position;
            float distance = d.magnitude;
            bool blocked=hunt!=null && (distance>5f || !ForestRoutes.Clear(transform.position,target.transform.position));
            if (Mathf.Abs(d.x) > .05f) body.flipX = d.x > 0;
            if (!blocked && distance <= range + (boss ? 1f : 1.65f) && Time.time >= nextAttack)
            {
                aim = distance > .001f ? d / distance : Vector2.left;
                travel = distance + .36f;
                Enter(State.Crouch);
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
            foreach (var other in Alive)
            {
                if (other == this) continue;
                Vector2 gap = before-(Vector2)other.transform.position;
                if (gap.sqrMagnitude < 2.25f)
                    pursuit += gap.normalized * (1.5f-gap.magnitude)*(blocked ? .38f : 1);
            }
            float pace = hunt!=null && distance>4 ? 4.45f : speed;
            Move(pursuit.normalized * Mathf.Min(Mathf.Max(.1f,distance-range*.8f),pace*Time.deltaTime));
            float moved = Vector2.Distance(before, transform.position);
            stride = (stride + moved * 3.7f) % 4f;
            state = moved > .00001f ? State.Chase : State.Watch;
        }

        int Frame(float age)
        {
            if (Dead) return 12 + Mathf.Min(3, (int)(age * 10f));
            if (Time.time < recoilUntil || Time.time < stunUntil) return 12;
            switch (state)
            {
                case State.Crouch: return age < windup * .35f ? 2 : age < windup * .8f ? 3 : 8;
                case State.Leap: return age < .125f ? 9 : 10;
                case State.Recover: return age < .22f ? 11 : 2;
                case State.Chase: return 4 + (int)stride;
                default: return Mathf.Repeat(Time.time + GetInstanceID() % 7 * .3f, 2.6f) < .58f ? 1 : 0;
            }
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (poses == null) return;
            float age = Time.time - began;
            body.sprite = poses[Frame(age)];
            float load = WindingUp ? Mathf.Clamp01(age/Mathf.Max(.01f,windup)) : 0;
            float lift = Leaping ? Mathf.Sin(Mathf.PI*Mathf.Clamp01(age/.22f)) : 0;
            float land = state == State.Recover ? Mathf.Clamp01(1-age/.12f) : 0;
            body.transform.localPosition = rest + Vector3.up*(lift*.39f) - (Vector3)aim*(load*.13f);
            float squash = load*.12f+land*.2f;
            body.transform.localScale = new Vector3(1+squash*.6f+lift*.08f,1-squash,1)*(boss?2.5f:1);
            for (int i=0;i<claw.Length;i++)
            {
                var line = claw[i];
                line.enabled = WindingUp;
                if (!WindingUp) continue;
                float length = travel*(.35f+load*.65f)*(i==1?1:.78f);
                line.transform.right = aim;
                line.transform.localPosition = aim*(travel-length*.5f) + Vector2.Perpendicular(aim)*((i-1)*.17f);
                line.transform.localScale = new Vector3(length,.037f+.04f*load,1);
                line.color = Color.Lerp(new Color(.7f,.035f,.025f,.45f),new Color(1,.38f,.12f,1),load*load);
            }
            if (Dead) body.color = new Color(.78f,.67f,.73f,1 - Mathf.InverseLerp(.42f,.68f,age));
        }

        protected override Color CurrentColor => Time.time < stunUntil ? Color.gray :
            WindingUp ? Color.Lerp(baseColor, windupColor, Mathf.Clamp01((Time.time-began)/Mathf.Max(.01f,windup))) : baseColor;

        protected override void OnDeath()
        {
            Enter(State.Fall);
            Alive.Remove(this);
            Killed?.Invoke(this);
            Destroy(gameObject, poses != null ? .7f : 0);
        }

        void OnDestroy() => Alive.Remove(this);
    }
}
