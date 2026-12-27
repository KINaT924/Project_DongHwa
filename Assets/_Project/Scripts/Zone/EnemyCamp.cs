using DongHwa.Common;
using UnityEngine;

namespace DongHwa.Zone
{
    public partial class Enemy
    {
        const float LandingRadius = 1.48f;
        float ImpactGap => Field.Woods ? .65f : .48f;
        CampThreatView campView;
        Vector2 landing, previousHero, retreat, missile;
        float predictedHit, protectedUntil, nextIntercept, firstSight = -1, breakAway, pawReach;
        bool hitsWall, positioned, activated;
        int packSeat;
        internal int PursuitSeat { get; set; } = -1;
        public bool Pursuing => PursuitSeat>=0;
        float closeAfter;

        Vector2 Feet => transform.position;
        Vector2 Hero => target.transform.position;
        bool Shooter => Role == PackRole.Archer;
        // Hold a different ring while waiting for the attack opening.
        // The bite is the only move which needs to start at arm's length.
        float Stance => Role switch
        {
            PackRole.Hunter => 1.34f,
            PackRole.Flanker => 2.43f,
            PackRole.Brute => 4.28f,
            PackRole.Elite => 3.72f,
            PackRole.Archer => 5.7f,
            _ => 3.13f
        };
        float CampReach => Role switch
        {
            PackRole.Hunter => 1.45f,
            PackRole.Flanker => 2.65f,
            PackRole.Brute => 5.4f,
            PackRole.Elite => 4.65f,
            PackRole.Archer => 7.5f,
            _ => 3.65f
        };

        void PrepareCamp(PackRole role)
        {
            previousHero = Hero;
            retreat = -target.Facing;
            nextAttack = Time.time + .6f;
            if (Field.Woods)
            {
                if(Pursuing) packSeat=PursuitSeat;
                else foreach (var wolf in Alive)
                    if (wolf && wolf!=this && wolf.Field==Field && !wolf.retired) packSeat++;
                // A second rank moves up between openings. Do not send a whole
                // wave to the same point the instant its spawn effects disappear.
                closeAfter = Time.time + (Pursuing ? (packSeat%4)*.11f : Mathf.Min(1.2f,packSeat*.19f));
                nextAttack = Mathf.Max(nextAttack,closeAfter+.38f);
            }
            if (role == PackRole.Hunter)
            {
                speed = 2.8f;
                windup = .39f;
                cooldown = 1.06f;
                range = .86f;
            }
            if (role == PackRole.Archer || role == PackRole.Elite)
                campView = new CampThreatView(transform, role, target.Fx.Pixel);
        }

        // Only reserve a contact, never the whole wind-up. A wolf can run
        // interference while the archer draws, but the two cannot hit together.
        bool ReserveAttack(float contact)
        {
            int busy = 0;
            foreach (var ally in Alive)
            {
                if (!ally || ally == this || ally.Field != Field || ally.retired || ally.target != target) continue;
                if (ally.Calling || (ally.HornReady && ally.ReadyToSignal)) return false;
                if (ally.King && ally.king.HoldsOpening) return false;
                if (!ally.WindingUp && !ally.Leaping) continue;
                // In the woods a heavy approach or an aimed shot gets its
                // own clear lane. At most one close bite may overlap it.
                if (Field.Woods && (Field.Royal ||
                    (Role!=PackRole.Hunter && ally.Role!=PackRole.Hunter))) return false;
                if (++busy >= 2 || Mathf.Abs(ally.predictedHit - contact) < ImpactGap) return false;
            }
            return contact >= protectedUntil;
        }

        // Leave two places at the front. The next pair waits in sword reach,
        // avoiding both an unbroken dogpile and a queue of isolated targets.
        bool WaitAtFlank(float distance)
        {
            if (!Field.Woods || (Role!=PackRole.Hunter && Role!=PackRole.Flanker)) return false;
            if (Time.time < closeAfter) return true;
            if (distance > 5.2f) return false;
            int closer=0;
            foreach (var other in Alive)
            {
                if (!other || other==this || other.Field!=Field || other.retired ||
                    other.King || other.Shooter || Time.time < other.breakAway) continue;
                float d=(other.Feet-Hero).sqrMagnitude;
                if (d>10.24f || d>=distance*distance || !Field.Clear(other.Feet,Hero)) continue;
                if (++closer>=2) return true;
            }
            return false;
        }

        bool ReadyToSignal => firstSight >= 0 && Time.time >= firstSight + 2.15f &&
            Field.InView(Feet,1) && Field.Clear(Feet,Hero) && (Feet-Hero).sqrMagnitude <= 30.25f;

        bool CanCallHere()
        {
            if (!ReadyToSignal) return false;
            foreach (var wolf in Alive)
                if (wolf && wolf != this && wolf.Field == Field && !wolf.retired &&
                    (wolf.Calling || wolf.Leaping || wolf.WindingUp)) return false;
            return true;
        }

        bool MusterClear(Vector2 point)
        {
            if((point-Hero).sqrMagnitude<2.42f*2.42f) return false;
            foreach(var wolf in Alive)
                if(wolf && wolf.Field==Field && (point-wolf.Feet).sqrMagnitude<1f) return false;
            return true;
        }

        void FindMuster(Vector2 hero)
        {
            for (int i=0; i<8; i++)
            {
                float angle = (i + .5f) * Mathf.PI / 4;
                Vector2 p = hero + new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)) * 3.7f;
                if ((Feet-p).sqrMagnitude < 3 || !Field.Stand(p,.58f) || !Field.InView(p,.9f)) continue;
                if(Field.Woods && !MusterClear(p)) continue;
                muster = p;
                return;
            }
        }

        // A late arrival and a surviving archer take their own places during
        // the horn. Preserve collision and route around the tents while doing so.
        Vector2 Post()
        {
            Vector2 front = commander.heading;
            Vector2 wing = Vector2.Perpendicular(front);
            Vector2 side = formationSlot switch
            {
                0 => wing,
                1 => -wing,
                2 => front,
                3 => (wing+front).normalized,
                4 => (-wing+front).normalized,
                _ => -front
            };
            if(Field.Woods && formationSlot>=6)
            {
                float angle=(formationSlot-6+.5f)*Mathf.PI/3;
                side=front*Mathf.Cos(angle)+wing*Mathf.Sin(angle);
            }
            float spacing = Mathf.Max(Stance,formationSlot>=6 ? 4.72f : formationSlot>=3 ? 3.6f : 2.78f);
            Vector2 goal = Hero + side * spacing;
            if (!Field.Stand(goal)) goal = Hero - side * spacing;
            return Field.Stand(goal) ? goal : Hero;
        }

        void TrackEscape(Vector2 delta)
        {
            Vector2 motion = Hero - previousHero;
            previousHero = Hero;
            if (Time.time < nextIntercept) return;
            nextIntercept = Time.time + .23f;
            Vector2 lead = motion.sqrMagnitude > .000001f ? motion.normalized : -target.Facing;
            if (lead.sqrMagnitude < .01f) lead = -delta.normalized;
            retreat = lead;
        }

        void TickCamp()
        {
            if (Time.time < hitHold || Time.time < pushedUntil) return;
            if(Watching() || OffGuard)return;
            if (!activated)
            {
                activated = true;
                nextAttack = Mathf.Max(nextAttack, Time.time+.52f);
            }
            Vector2 delta = Hero - Feet;
            float distance = delta.magnitude;
            TrackEscape(delta);
            if (Calling)
            {
                Gather();
                if (CallProgress >= 1) CompleteCall();
                return;
            }
            if (WindingUp || Leaping)
            {
                TickCampAttack();
                return;
            }
            if (state == State.Recover && Time.time-began < .14f) return;

            bool sight = Field.InView(Feet,.86f) && (Shooter?Field.Clear(Feet,Hero):Field.DirectApproach(Feet,Hero));
            if (!sight) firstSight = -1;
            else if (firstSight < 0) firstSight = Time.time;
            if (distance > .001f) heading = delta / distance;
            if (!Leader && !Shooter && Mathf.Abs(delta.x) > .05f) body.flipX = delta.x > 0;
            if (StartCall()) return;
            if (HornReady && ReadyToSignal)
            {
                if (state != State.Watch) Enter(State.Watch);
                return;
            }
            if (FollowingOrder && commander.Calling)
            {
                CampStep(Post(),4.05f,.24f,true);
                return;
            }

            if (Role==PackRole.Flanker && !positioned && distance<4.9f)
            {
                positioned=true;
                flankUntil=Time.time+1.06f;
            }
            bool waiting = WaitAtFlank(distance);
            bool seekRear = !waiting && Role==PackRole.Flanker && Time.time < flankUntil && distance > 1.15f;
            bool ready = !waiting && sight && distance >= (Shooter ? 2.18f : 1.05f) &&
                (!Leader || signalled || reinforcement == null) &&
                Time.time >= firstSight+.22f && Time.time >= nextAttack &&
                Time.time >= hesitateUntil && !seekRear && distance <= CampReach;
            if (ready && BeginCampAttack(false)) return;

            Vector2 goal = Hero;
            float spacing = sight ? Stance : .2f;
            if (waiting && sight) spacing = Pursuing ? 2.36f+(packSeat%4)*.21f : 2.78f+(packSeat%3)*.38f;
            bool recovering = Time.time < breakAway;
            if (recovering || ready) spacing = Mathf.Max(2.42f,spacing);
            if (seekRear)
            {
                // Get between the hero and their escape route. Offset to
                // one side so the wolf never has to cross through the hero.
                Vector2 escape = Hero + retreat * 2.22f + Vector2.Perpendicular(retreat) * flankSign * .86f;
                if (Field.Stand(escape)) { goal = escape; spacing = .22f; }
            }
            // Stalkers cut across a retreat, while the second rank fans out
            // to either shoulder instead of stacking up on the same line.
            if(Field.Woods && waiting && sight && !recovering && distance>1.7f)
            {
                float wing=(packSeat&1)==0?1:-1;
                var arc=Hero-heading*1.78f+Vector2.Perpendicular(heading)*wing*2.12f;
                if(Field.Stand(arc) && Field.Clear(Feet,arc))
                {
                    goal=arc;
                    spacing=.38f;
                }
            }
            if(Field.Woods && Shooter && sight && distance<3.1f && !ready && Time.time<nextAttack)
            {
                // Sidestep once the player closes. Never back out of the camera.
                Vector2 side=Vector2.Perpendicular(heading)*((packSeat&1)==0?1:-1);
                var next=Feet-heading*.9f+side*1.12f;
                if(Field.InView(next,1) && Field.Stand(next) && Field.Clear(Feet,next))
                { goal=next; spacing=.25f; }
            }
            float pace = FollowingOrder ? speed * 1.45f : speed;
            // When a sweep clears one wing, the stragglers close the gap.
            // The final steps and attack telegraphs keep their normal speed.
            if(Pursuing && distance>4.5f)
                pace=Mathf.Max(pace,Mathf.Lerp(speed,Alive.Count<=3 ? 4.65f : 3.72f,
                    Mathf.InverseLerp(4.5f,7f,distance)));
            if (waiting && Time.time < closeAfter) pace*=.42f;
            if (recovering || distance<1.25f) pace = Mathf.Max(pace,4.2f);
            if (!sight && distance>6) pace = Mathf.Max(pace,3.15f);
            if(!sight && Field.Woods && !Field.InView(Feet,0) && distance>9)
                pace=Mathf.Max(pace,Mathf.Lerp(3.35f,5.55f,Mathf.InverseLerp(9,18,distance)));
            CampStep(goal,pace,spacing,seekRear);
        }

        void CampStep(Vector2 goal,float pace,float stop,bool circle)
        {
            Vector2 origin = Feet, gap = goal-origin;
            Vector2 radial = origin - Hero;
            Vector2 away = radial.sqrMagnitude > .0001f ? radial.normalized : -heading;
            Vector2 tangent = Vector2.Perpendicular(away);
            float side = flankSign!=0 ? flankSign : Field.Woods ? ((packSeat&1)==0 ? 1 : -1) :
                GetInstanceID()%4==0 ? -1 : 1;
            Vector2 path = gap.magnitude > stop ? Field.Route(origin,goal) : Vector2.zero;
            bool withdraw = !circle && gap.magnitude < stop-.24f && stop>1;
            if (withdraw) path = away * (Time.time<breakAway ? 1 : .62f);
            if (circle && radial.sqrMagnitude < 4.84f && Vector2.Dot(path,radial)<0)
                path = tangent * side;

            // A wolf is wider from nose to tail than it is tall. Yield
            // sideways to another attack lane before it crosses this body.
            foreach (var wolf in Alive)
            {
                if (!wolf || wolf==this || wolf.Field!=Field || wolf.retired) continue;
                Vector2 d = origin - wolf.Feet;
                if(d.sqrMagnitude>6f && !wolf.WindingUp && !wolf.Leaping) continue;
                float space = Mathf.Sqrt(d.x*d.x*.64f+d.y*d.y);
                bool light=Field.Woods && !wolf.King && !wolf.Plated && !Plated;
                float personal = Pursuing ? (light ? 1.19f : 1.67f) : light ? 1.44f : 1.87f;
                if (space < personal)
                {
                    Vector2 spread = d.sqrMagnitude>.0001f ? d.normalized :
                        tangent*(GetInstanceID()<wolf.GetInstanceID() ? 1 : -1);
                    path += spread * Mathf.Min(2.2f,(personal-space)*1.9f);
                    if (Vector2.Dot(spread,away)>.68f) path += tangent * side * .8f;
                }
                if (wolf.Shooter || (!wolf.WindingUp && !wolf.Leaping)) continue;
                float along=Vector2.Dot(d,wolf.aim);
                if (along<=0 || along>wolf.travel+.6f) continue;
                Vector2 lateral=Vector2.Perpendicular(wolf.aim);
                float cross=Vector2.Dot(d,lateral);
                if (Mathf.Abs(cross)<1.62f)
                    path+=lateral*(Mathf.Abs(cross)<.04f ? side : Mathf.Sign(cross))*(1.62f-Mathf.Abs(cross));
            }
            if (radial.sqrMagnitude < 1.55f)
                path += away * (2.8f - radial.magnitude);
            if (radial.sqrMagnitude < 1.1f && Vector2.Dot(path,away)<.4f) path=away + tangent*side*.6f;
            if ((withdraw || radial.sqrMagnitude<1.55f) && !Field.Stand(origin+path.normalized*.22f,.3f))
                path = Field.Stand(origin+tangent*side*.26f,.3f) ? tangent*side : -tangent*side;
            Move(Vector2.ClampMagnitude(path,1) * (pace * Time.deltaTime));
            float length = Vector2.Distance(origin,Feet);
            stride = (stride + length*3.7f)%4;
            state = length>.001f ? State.Chase : State.Watch;
        }

        // Clip both the warning and the action along the same ray. Sliding
        // around a tree is appropriate when chasing but never during a charge.
        float ClipLane(Vector2 origin, Vector2 along, float reach)
        {
            float last = 0;
            int steps = Mathf.CeilToInt(reach / .12f);
            for (int i=1; i<=steps; i++)
            {
                float distance = reach * i / steps;
                Vector2 p = origin + along * distance;
                if (Shooter ? !Field.Clear(origin,p) || !Field.PlayArea.Contains(p) : !Field.Stand(p,.3f)) break;
                last = distance;
            }
            return last;
        }

        // Yield to a charging brute even during recovery. Never slide an
        // ally off its already painted warning or dislodge a juggle target.
        void OpenLane()
        {
            Vector2 across = Vector2.Perpendicular(aim);
            foreach (var wolf in Alive)
            {
                if (!wolf || wolf==this || wolf.Field!=Field || wolf.retired || wolf.King ||
                    wolf.Leaping || wolf.WindingUp || wolf.Calling ||
                    Time.time<wolf.stunUntil || Time.time<wolf.pushedUntil) continue;
                Vector2 d = wolf.Feet - Feet;
                float along = Vector2.Dot(d,aim);
                float side = Vector2.Dot(d,across);
                if (along < -1.1f || along > 1.9f || Mathf.Abs(side) >= 1.45f) continue;
                Vector2 shift = across * (side<0 ? -1 : 1);
                if (Vector2.Dot(wolf.Feet-Hero,shift)<0 && (wolf.Feet-Hero).sqrMagnitude<2.6f)
                    shift = -shift;
                wolf.Move(shift*Mathf.Min(1.45f-Mathf.Abs(side),Time.deltaTime*5.4f));
            }
        }

        bool BeginCampAttack(bool second)
        {
            Vector2 delta = Hero - Feet;
            float distance = delta.magnitude;
            float delay = second ? .66f : windup;
            float flight = Shooter ? distance/15 : TwoLunges ? LeapTime : LeapTime*.48f;
            float contact = Time.time+delay+flight;
            if (!second && !ReserveAttack(contact)) return false;
            aim = distance > .0001f ? delta/distance : Vector2.left;
            float reach = Role switch
            {
                PackRole.Hunter => .89f,
                PackRole.Brute => 6.4f,
                PackRole.Elite => Mathf.Min(second ? 4.8f : 5f,distance),
                PackRole.Archer => 8.5f,
                _ => Mathf.Max(.1f,distance-.32f)
            };
            travel = ClipLane(Feet,aim,reach);
            // Locked travel is the reach of the jaws, forepaws or shock.
            // Only the brute commits its whole body through the victim.
            pawReach = Mathf.Min(travel, Role switch
            {
                PackRole.Hunter => .57f,
                PackRole.Flanker => .79f,
                PackRole.Commander => .94f,
                PackRole.Elite => 1.18f,
                _ => 0
            });
            hitsWall = travel < reach-.05f;
            followUp = second;
            warned = struck = false;
            committedAt=Feet;
            StopKnockback();
            heading = aim;
            landing = Feet + aim*travel;
            if (TwoLunges) campView.AnchorLanding(landing);
            predictedHit = contact;
            if (Role == PackRole.Brute) GameSound.Play("Steel",.38f,.68f);
            else if (second) GameSound.Play("Blade",.42f,1.19f);
            Enter(State.Crouch);
            return true;
        }

        void TickCampAttack()
        {
            float age = Time.time - began;
            if(!warned && Field.Woods && ContactClose)
            {
                warned=true;
                if(Field.Flashes)
                    target.Fx.ReadyGlint(Shooter && Leaping ? missile+Vector2.up*.53f :
                        TwoLunges && Leaping ? landing : Feet+Vector2.up*(Leader||Shooter?1.27f:.59f*size)+aim*.38f,Shooter);
            }
            if (WindingUp)
            {
                if (!Field.InView(Feet,.3f))
                {
                    nextAttack=Time.time+.32f;
                    Enter(State.Watch);
                    return;
                }
                if (TwoLunges && followUp && age<.28f && travel<2.6f)
                {
                    // Spring back for the return jump without shifting
                    // the already displayed impact point.
                    float stepBack=3.85f*Time.deltaTime;
                    if (Field.Stand(Feet-aim*stepBack,.3f))
                    {
                        Move(-aim*stepBack);
                        campView.AnchorLanding(landing);
                        travel=Vector2.Distance(Feet,landing);
                        pawReach=Mathf.Min(1.18f,travel);
                    }
                }
                if(Field.Woods && Role==PackRole.Brute && age<.44f && age+Time.deltaTime>=.44f)
                    target.Fx.Dust(Feet-aim*.44f,-aim);
                if (!Field.Woods && !warned && age >= Preparation-.13f)
                {
                    warned = true;
                    Vector2 eye = Feet + Vector2.up * (Leader || Shooter ? 1.27f : .59f * size);
                    target.Fx.ReadyGlint(eye + aim*.38f,Shooter);
                }
                if (age < Preparation) return;
                Enter(State.Leap);
                missile = Feet;
                leapFraction = 0;
                GameSound.Play("Air",Plated ? .58f : .36f,Shooter ? 1.46f : Plated ? .71f : 1.14f);
                if (!Shooter) target.Fx.Dust(Feet,-aim);
                return;
            }

            float u = Mathf.Clamp01(age/LeapTime);
            float step = Shooter ? u : Mathf.SmoothStep(0,1,u);
            Vector2 before = Shooter ? missile : Feet+aim*(pawReach*leapFraction);
            Vector2 after = before + aim * (travel*(step-leapFraction));
            float strideLength = (travel-pawReach)*(step-leapFraction);
            leapFraction = step;
            if (Shooter)
            {
                if (!Field.Clear(before,after)) { EndCampAttack(); return; }
                missile = after;
            }
            else
            {
                Move(aim*strideLength);
                if (Role==PackRole.Brute) OpenLane();
                Vector2 tip=Feet+aim*(pawReach*step);
                if ((tip-after).sqrMagnitude > .0001f) { u=1; hitsWall=true; }
                after = tip;
            }
            if (TwoLunges)
            {
                campView.AnchorLanding(landing);
                if (u < 1) return;
                target.Fx.Dust(landing,aim);
                if (Field.Flashes) target.Fx.Burst(landing,aim,true);
                GameSound.Play("Hammer",.54f,.89f);
                if ((Hero-landing).sqrMagnitude <= LandingRadius*LandingRadius && Field.Clear(Feet,landing))
                    AttemptContact(landing);
                if (!Leaping) return;
                if (!followUp && Field.DirectApproach(Feet,Hero) && Field.InView(Feet,.86f) && !target.Dead)
                {
                    BeginCampAttack(true);
                    return;
                }
            }
            else
            {
                Vector2 line = after - before;
                float t = Mathf.Clamp01(Vector2.Dot(Hero-before,line)/Mathf.Max(.000001f,line.sqrMagnitude));
                Vector2 nearest = before + line*t;
                if (!struck && Vector2.Dot(Hero-before,aim) >= -Behind &&
                    (Hero-nearest).sqrMagnitude <= ClawRadius*ClawRadius)
                    AttemptContact(nearest);
                if (!Leaping) return;
                if (Shooter && struck) u=1;
            }
            if (u >= 1) EndCampAttack();
        }

        void AttemptContact(Vector2 p)
        {
            if (!Field.InView(p,0) || !Field.Clear(p,Hero)) return;
            struck = true;
            // The target may dodge into another lane after the original
            // estimates. Protect the actual contact too, including a parry.
            if (Time.time < protectedUntil) return;
            foreach (var wolf in Alive)
                if (wolf && wolf!=this && wolf.Field==Field && wolf.target==target)
                    wolf.protectedUntil = Time.time + ImpactGap;
            target.ReceiveStrike(this,Field.Rallying ? damage*1.28f : damage,aim);
        }

        void EndCampAttack()
        {
            breakAway=Time.time+.69f;
            if (Role==PackRole.Brute && hitsWall)
            {
                WallShock(aim,.98f);
                OffBalance(1.12f);
                nextAttack = Time.time + 1.47f;
                FinishedOpening=true;
                return;
            }
            if (Shooter)
            {
                if (!struck) { target.Fx.Dust(missile,aim); OffBalance(.66f); }
                Enter(State.Recover);
                nextAttack = Time.time+cooldown;
                FinishedOpening=true;
                return;
            }
            // The elite has already attempted its return from the landing
            // point, with a fresh warning and line-of-sight check.
            if(!struck && !Pursuing)OffBalance(TwoLunges?.78f:Role==PackRole.Flanker?.57f:.48f);
            if (TwoLunges) followUp=true;
            FinishLeap();
        }
    }
}
