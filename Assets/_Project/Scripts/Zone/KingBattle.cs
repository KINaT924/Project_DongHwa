using System;
using DongHwa.Common;
using UnityEngine;
using Act = DongHwa.Zone.KingView.Act;

namespace DongHwa.Zone
{
    // Keep a single pivot and a locked facing for both the telegraph and the swept hit.
    sealed partial class KingBattle : IDisposable
    {
        public const float Health = 2100f;
        readonly Enemy self;
        readonly Player hero;
        readonly Func<Vector2, Enemy> summon;
        readonly KingTell tell = new();
        readonly KingView view;
        Act act;
        Vector2 pivot, aim = Vector2.down;
        float start, duration, travel, progress, walked;
        bool sweep, locked, spent, called, second, followThrough, warned;
        int repeats;
        Enemy firstWolf, secondWolf;
        float lastHunt;
        readonly bool entrance;
        bool lifted;
        const float WideSweep = 3.65f;
        float thrustReach = KingTell.ThrustLength;
        float absorbStart = -1;
        float recoilTime=.16f,lastSplinter=-1;
        int kingStep;
        Vector2 recoil;
        Vector2 flankStart, flankEnd;
        int closeExchanges, flankSide = -1;
        bool circling;
        bool Royal => self.Field?.Royal == true;
        float Radius => Royal ? WideSweep : KingTell.SweepRadius;
        float StartFraction => Mathf.Min(.98f,1.65f/thrustReach);
        public bool HoldsOpening => WindingUp || Striking || Staggered || ReservesOpening ||
            (act==Act.Recover && (Age<.25f || followThrough));
        public bool WindingUp => act is Act.ThrustWindup or Act.SweepWindup or Act.RiftWindup;
        public bool Striking => act is Act.Thrust or Act.Sweep or Act.Rift;
        internal Vector2? SpearTip => WindingUp || Striking ? view.Tip : (Vector2?)null;
        public bool Staggered => act == Act.Stagger;
        bool Furious => Royal ? RoyalPhase==3 : self.Hp <= self.MaxHp * .25f;
        Vector2 Position => self.transform.position;
        Vector2 Delta => (Vector2)hero.transform.position - Position;
        float Age => Time.time - start;
        float Phase => Mathf.Clamp01(Age / duration);

        public KingBattle(Enemy owner, SpriteRenderer body, Player target, Func<Vector2,Enemy> spawn, bool entrance)
        {
            self = owner;
            hero = target;
            summon = spawn;
            view = new KingView(body);
            if (Royal) PrepareThrone();
            this.entrance = entrance;
            Enter(Act.Idle, entrance ? 1.55f : .95f);
            if (!entrance) GameSound.Play("Step", .65f, .72f);
        }

        void Enter(Act next, float seconds)
        {
            act = next;
            start = Time.time;
            duration = seconds;
            if (!WindingUp && !Striking) tell.Hide();
            if (next is not (Act.Rift or Act.RiftWindup)) rift?.Hide();
        }

        void FaceHero()
        {
            if (Delta.sqrMagnitude > .001f) aim = Delta.normalized;
        }

        // Keep the king rooted: flinching must not delay a tell, displace
        // the spear point or reset the time earned by a successful parry.
        public void Absorb(Vector2 direction,float damage)
        {
            if (!Royal || self.Dead) return;
            ReadHealth();
            absorbStart=Time.time;
            float distance = Mathf.Lerp(.055f,.115f,Mathf.InverseLerp(10,72,damage));
            int style=hero.Transformed?hero.BladeStyle:-1;
            recoilTime=style==0?.19f:style==1?.126f:.10f;
            Vector2 force=direction.normalized;
            if(style==2)force+=Vector2.Perpendicular(force)*((Time.frameCount&1)==0?.42f:-.42f);
            recoil=force*(distance*(style==0?1.18f:.87f)*(Striking || WindingUp ? .46f : 1));
            if(damage>=18 && Time.time-lastSplinter>.18f)
            {
                lastSplinter=Time.time;
                hero.Fx.ArmourChip(Position+Vector2.up*1.06f-force*.35f,force,style,RoyalPhase==3);
            }
        }

        void PlanThrust()
        {
            if (!Royal || sweep) return;
            var field=self.Field;
            // A long dash should use the space in the new arena. At close
            // range keep the last two units as visible shaft, not body travel.
            float target=Mathf.Clamp(Delta.magnitude+.95f,3.55f,7.4f);
            // A player standing flush with the boundary must not become
            // immune just because the previous discrete sample ended short.
            var bounds=CampField.Bounds;
            if (Mathf.Abs(aim.x)>.0001f)
                target=Mathf.Min(target,((aim.x>0 ? bounds.xMax : bounds.xMin)-pivot.x)/aim.x);
            if (Mathf.Abs(aim.y)>.0001f)
                target=Mathf.Min(target,((aim.y>0 ? bounds.yMax : bounds.yMin)-pivot.y)/aim.y);
            if (!field.Clear(pivot,pivot+aim*target))
            {
                float lo=0,hi=target;
                for(int i=0;i<10;i++)
                {
                    float mid=(lo+hi)*.5f;
                    if (field.Clear(pivot,pivot+aim*mid)) lo=mid;
                    else hi=mid;
                }
                target=lo;
            }
            thrustReach=Mathf.Max(.1f,target);
            float dash=Mathf.Clamp(Delta.magnitude-1.35f,0,Mathf.Max(0,thrustReach-1.8f));
            int n=Mathf.CeilToInt(dash/.10f);
            travel=0;
            for (int i=1;i<=n;i++)
            {
                float distance=dash*i/n;
                if (!field.Stand(pivot+aim*distance,.3f)) break;
                travel=distance;
            }
        }

        void CountExchange()
        {
            if (!Royal) return;
            closeExchanges=Delta.sqrMagnitude<=16f ? closeExchanges+1 : 0;
        }

        // A full recovery or the entire parry punish always happens first.
        // Pick one visible destination and commit to it so a pursuing player
        // can intercept the moving king. This step itself never deals damage.
        bool BeginFlank(bool charge=false)
        {
            if (!Royal || (!charge && (closeExchanges<2 || followThrough))) return false;
            closeExchanges=0;
            Vector2 center=hero.transform.position;
            Vector2 radial=-aim;
            if (Delta.sqrMagnitude>(charge ? 36 : 16)) return false;
            for (int i=0;i<16;i++)
            {
                int side=(i&1)==0 ? flankSide : -flankSide;
                float angle=((i/2)%4) switch { 0=>67, 1=>88, 2=>46, _=>106 };
                var point=center+Rotate(radial,angle*side)*(i<8 ? 5.95f : 4.85f);
                if (Mathf.Abs(point.x)>13 || Mathf.Abs(point.y)>6.5f ||
                    !self.Field.InView(point,.85f) || !self.Field.Stand(point,.55f) ||
                    !self.Field.Clear(Position,point) || !self.Field.Clear(point,center)) continue;
                flankSide=-side;
                flankStart=Position;
                flankEnd=point;
                circling=true;
                repeats=0;
                float distance=Vector2.Distance(flankStart,point);
                Enter(Act.Walk,charge ? Mathf.Clamp(distance/10.8f,.46f,.76f) :
                    Mathf.Clamp(distance/7.8f,.52f,.89f));
                hero.Fx.Dust(Position,(Position-point).normalized);
                GameSound.Play("Step",.36f,.94f);
                return true;
            }
            return false;
        }

        bool Circle()
        {
            float t=Phase;
            var at=Position;
            var goal=Vector2.Lerp(flankStart,flankEnd,Mathf.SmoothStep(0,1,t));
            self.Move(goal-at);
            walked+=(Position-at).magnitude;
            // Turn back toward the hero while planting the outside foot.
            var heading=(flankEnd-flankStart).normalized;
            float turn=Vector2.SignedAngle(heading,Delta);
            aim=Rotate(heading,turn*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.46f,.94f,t)));
            if (t<1) return true;
            circling=false;
            hero.Fx.Dust(Position,(flankStart-Position).normalized);
            return false;
        }

        public void Tick()
        {
            if (Royal)
            {
                ReadHealth();
                if (act is Act.RiftWindup or Act.Rift) { TickRift(); return; }
            }
            if (entrance && act==Act.Idle && !lifted && Age>=.42f)
            {
                lifted = true;
                hero.Fx.Dust(view.Tip,Vector2.right);
                GameSound.Play("Step", .65f, .72f);
            }
            if (WindingUp)
            {
                if (Royal && !self.Field.InView(Position,.22f))
                {
                    Enter(Act.Recover,.32f);
                    return;
                }
                if (!locked)
                {
                    FaceHero();
                    PlanThrust();
                    if (Age >= (paired ? duration-.43f : sweep ? .50f : .55f))
                    {
                        locked = true;
                        if (!Royal) travel = Mathf.Clamp(Delta.magnitude - 1.15f, 0, 3.6f);
                        GameSound.Play("Blade", .49f, sweep ? .88f : 1.13f);
                    }
                }
                if (!warned && Age>=duration-(sweep ? .105f : .155f))
                {
                    warned = true;
                    hero.Fx.ReadyGlint(view.Tip,true);
                }
                if (Phase < 1) return;
                Enter(sweep ? Act.Sweep : Act.Thrust, sweep ? .24f : Royal && thrustReach>6 ? .255f : .20f);
                progress = 0;
                spent = false;
                hero.Fx.Dust(Position, -aim);
                GameSound.Play("Air", .76f, sweep ? .66f : .85f);
            }
            if (Striking)
            {
                Strike();
                return;
            }
            if (act == Act.Call)
            {
                if (Phase < 1) return;
                if (Royal) { ReleaseHunt(); return; }
                // Give each wolf an opening. A dead or interrupted scout never blocks the other.
                if (!second && (!firstWolf || firstWolf.FinishedOpening || Age >= 4.2f))
                {
                    second = true;
                    secondWolf = CallWolf(1);
                    lastHunt = Time.time;
                }
                if (!second || (secondWolf && !secondWolf.FinishedOpening && Time.time - lastHunt < 3f)) return;
                Enter(Act.Recover, 1f);
                return;
            }
            if (act != Act.Walk && Phase < 1f) return;
            if (act == Act.Idle || act == Act.Recover || act == Act.Stagger)
                Enter(Act.Walk, 1f);

            if (circling && Circle()) return;
            FaceHero();
            if (Royal && ChooseRoyalAttack()) return;
            if (BeginFlank()) return;
            if (!Royal && !called && self.Hp <= self.MaxHp*.60f)
            {
                called = true;
                if (!Furious && summon!=null)
                {
                    Enter(Act.Call, 1.2f);
                    GameSound.Play("Call", .62f, .66f);
                    firstWolf = CallWolf(-1);
                    return;
                }
            }
            float distance = Delta.magnitude;
            bool nextSweep = followThrough || (repeats > 0 && !Furious &&
                (repeats >= 2 ? !sweep : distance < 2.8f));
            if (repeats >= 2 && !sweep) nextSweep = true;
            if (Royal && distance>4.95f) nextSweep=false;
            float trigger = Royal ? (nextSweep ? 3.25f : 6.6f) : (nextSweep ? 2.75f : 4.85f);
            bool approach = Royal && (!self.Field.Clear(Position,hero.transform.position) ||
                !self.Field.InView(Position,.65f));
            if (distance>trigger || approach)
            {
                float pace = Royal ? (distance>8 ? 4.9f : Furious ? 4.12f : 3.32f) : (Furious ? 3.65f : 2.74f);
                float step = pace * Time.deltaTime;
                if (Royal) aim = self.Field.Route(Position,hero.transform.position);
                Vector2 at = Position;
                self.Move(aim * step);
                walked += (Position-at).magnitude;
                return;
            }
            if (Enemy.OtherAttacking(self)) return;
            repeats = sweep == nextSweep ? repeats + 1 : 1;
            sweep = nextSweep;
            followThrough = false;
            pivot = Position;
            PlanThrust();
            warned = locked = false;
            Enter(sweep ? Act.SweepWindup : Act.ThrustWindup, sweep ? .95f : 1.05f);
            GameSound.Play("Step", .48f, .78f);
        }

        Enemy CallWolf(int side)
        {
            if (Royal)
            {
                // A hero in a corner can invalidate the intended flank. Move
                // along the same ring instead of dropping an ally on her feet.
                Vector2 heroAt=hero.transform.position;
                for(int i=0;i<16;i++)
                {
                    float offsetAngle = ((i+1)/2) * (i%2==0 ? -22.5f : 22.5f);
                    var point = heroAt + Rotate(new Vector2(side*3.95f,1.05f),offsetAngle);
                    if (!self.Field.InView(point,.45f) || !self.Field.Stand(point,.65f) ||
                        !self.Field.Clear(point,heroAt) || (Position-point).sqrMagnitude<4 ||
                        (firstWolf && !firstWolf.Dead && (point-(Vector2)firstWolf.transform.position).sqrMagnitude<3)) continue;
                    hero.Fx.Rustle(point,.15f);
                    return summon(point);
                }
                return null;
            }
            Vector2 offset = new(side * 3.9f, 1.15f);
            Vector2 at = ZoneRun.ClampToRoom((Vector2)hero.transform.position + offset, hero.WalkBounds);
            if ((at - (Vector2)hero.transform.position).sqrMagnitude < 8f)
                at = ZoneRun.ClampToRoom((Vector2)hero.transform.position - offset, hero.WalkBounds);
            hero.Fx.Dust(at, Vector2.up);
            return summon(at);
        }

        static Vector2 Rotate(Vector2 axis, float angle)
        {
            float rad = angle * Mathf.Deg2Rad;
            return axis * Mathf.Cos(rad) + Vector2.Perpendicular(axis) * Mathf.Sin(rad);
        }
        static float Angle(float t) => KingTell.SweepArc * (.5f - t);

        void Strike()
        {
            float previous = progress;
            float t = Phase;
            float step = Mathf.SmoothStep(0, 1, t);
            float startFraction = StartFraction;
            progress = sweep ? step : Mathf.Lerp(startFraction, 1, step);
            // First contact covers the entire shaft from the pivot. Only the body
            // interpolates from rest; the point was already drawn at the ready position.
            if (!sweep) self.Move(aim * (travel * (step - Mathf.InverseLerp(startFraction, 1, previous))));
            Vector2 point = (Vector2)hero.transform.position - pivot;
            float along = Vector2.Dot(point, aim);
            float side = Vector2.Dot(point, Vector2.Perpendicular(aim));
            float angle = Mathf.Atan2(side, along) * Mathf.Rad2Deg;
            bool hit = sweep
                ? point.sqrMagnitude <= Radius * Radius &&
                  angle <= Angle(previous) && angle >= Angle(progress)
                : Mathf.Abs(side) <= KingTell.HalfWidth &&
                  along >= previous * thrustReach && along <= progress * thrustReach + .00001f;
            if (Royal && hit) hit = self.Field.Clear(pivot,hero.transform.position);
            if (hit && !spent)
            {
                spent = true;
                hero.ReceiveStrike(self, sweep ? 14 : 18, sweep && point.sqrMagnitude > .001f ? point.normalized : aim);
                if (!Striking || hero.Dead) return; // The parry has already changed our pose.
            }
            if (t < 1) return;
            hero.Fx.Dust(Position, aim);
            GameSound.Play(sweep ? "Step" : "Hammer", .42f, .78f);
            CountExchange();
            if (Royal && FinishRoyalMove(false)) return;
            followThrough = Furious && !sweep;
            Enter(Act.Recover, followThrough ? .42f : sweep ? 1.05f : 1.20f);
        }

        public void Deflect()
        {
            if (!Striking) return;
            CountExchange();
            if (Royal) FinishRoyalMove(true);
            followThrough = false;
            Enter(Act.Stagger, 1.25f);
        }
        public void Fall()
        {
            // The crown bounces 1.72 units along the final sprite's local X.
            // Land on the open side of the carpet, clear of the hero's last step.
            float side = Mathf.Abs(Position.x)>7.38f ? -Mathf.Sign(Position.x)
                : Delta.x > 0 ? -1f : 1f;
            aim = new Vector2(side*Mathf.Max(.22f,Mathf.Abs(aim.x)),aim.y).normalized;
            Enter(Act.Death, 1.45f);
            tell.Dispose();
            rift?.Dispose();
            GameSound.Play("Fall", .76f, .69f);
        }
        public void Halt()
        {
            if (!self.Dead) Enter(Act.Recover, .78f);
            tell.Hide();
            if (Royal) retired=true;
        }
        public void Draw()
        {
            Vector2? tip = null;
            if (act is Act.RiftWindup or Act.Rift)
                rift.Draw(pivot,Phase,act==Act.Rift,self.Field.Flashes,warned && !spent);
            else if (WindingUp) tell.Windup(pivot, aim, sweep, Phase, locked, Furious,
                sweep ? Radius : thrustReach, self.Field,duration);
            else if (Striking)
            {
                tell.Strike(pivot, aim, sweep, progress, Furious, sweep ? Radius : thrustReach, self.Field);
                tip = pivot + (sweep ? Rotate(aim, Angle(progress)) * Radius
                                     : aim * (progress * thrustReach));
            }
            float phase = act == Act.Walk ? Mathf.Repeat(walked * .52f, 1) :
                act == Act.Thrust ? Mathf.InverseLerp(StartFraction, 1f, progress) :
                act == Act.Sweep ? progress : Phase;
            float raise = entrance && act==Act.Idle ? Mathf.InverseLerp(.42f,1.04f,Age) : 1;
            if (Royal)
            {
                var t=Mathf.Clamp01((Time.time-absorbStart)/recoilTime);
                var offset=recoil*(1-Mathf.SmoothStep(0,1,t)-.16f*Mathf.Sin(t*Mathf.PI));
                if(act==Act.Walk)
                {
                    int beat=Mathf.FloorToInt(walked*1.04f);
                    float stride=Mathf.Sin(phase*Mathf.PI*2);
                    offset+=Vector2.up*(Mathf.Abs(stride)*.072f)+Vector2.Perpendicular(aim)*(.036f*stride);
                    if(beat!=kingStep)
                    {
                        kingStep=beat;
                        Vector2 heel=Position+Vector2.Perpendicular(aim)*((beat&1)==0?.35f:-.35f);
                        hero.Fx.Dust(heel,-aim);
                    }
                }
                else if(act==Act.Idle && !entrance)
                    offset+=Vector2.up*(.029f*Mathf.Sin(Time.time*(Furious?4.65f:3.32f)));
                view.BodyOffset(offset);
            }
            view.Draw(act, aim, phase, self.Hp <= self.MaxHp*.60f, tip, raise, Radius);
            if (RoyalPhase==3) view.DrawCrown(Time.time-brokenAt,self.Field.Flashes);
        }

        public void Dispose()
        {
            tell.Dispose();
            rift?.Dispose();
            story?.Dispose();
            view.Dispose();
        }
    }
}
