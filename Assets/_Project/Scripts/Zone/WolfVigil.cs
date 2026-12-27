using UnityEngine;

namespace DongHwa.Zone
{
    public partial class ZoneRun
    {
        // The resident group is already here when the curtain parts. Later
        // reinforcements keep their rustle and do not reset the encounter.
        void StationResidents()
        {
            if(encounter==null || toSpawn==0 || InBossRoom)return;
            int count=Mathf.Min(4,encounter.WaveBreak>0?encounter.WaveBreak:toSpawn);
            while(spawned<count && Enemy.Alive.Count<ZoneRules.MaxAlive)
            {
                var point=Formation(encounter.Pack[spawned],true);
                if(ArrivalBlocked(point))break;
                SpawnPack(point,encounter.Pack[spawned],Map.Rooms[RoomIndex].Depth,resident:true);
                spawned++;
            }
            if(spawned>0)nextSpawn=Time.time+1.59f;
        }
    }

    public partial class Enemy
    {
        float watchFrom,watchTo,offBalanceUntil;
        Vector2 patrol;
        public bool Unaware=>!Dead && watchTo>Time.time;
        public bool OffGuard=>!Dead && offBalanceUntil>Time.time;
        internal void SetVigil()
        {
            arrivedAt=-1;
            watchFrom=Time.time;
            watchTo=watchFrom+1.28f+packSeat*.094f;
            patrol=Vector2.Perpendicular((Hero-Feet).normalized)*((packSeat&1)==0?1:-1);
            if(!Field.Stand(Feet+patrol*.65f,.55f))patrol=-patrol;
            heading=patrol;
            previousHero=Hero;
        }

        void AlertResidents()
        {
            if(!Unaware)return;
            foreach(var e in Alive)
            {
                if(!e || e.Field!=Field || !e.Unaware)continue;
                e.watchTo=0;
                e.nextAttack=Mathf.Max(e.nextAttack,Time.time+.18f);
                e.closeAfter=Time.time+.10f*(e.packSeat%4);
                e.previousHero=Hero;
            }
        }

        bool Watching()
        {
            if(!Unaware)return false;
            var gap=Hero-Feet;
            if(gap.sqrMagnitude<4.84f && Field.Clear(Feet,Hero))
            {
                AlertResidents();
                return false;
            }
            var phase=Mathf.InverseLerp(watchFrom,watchTo,Time.time);
            var toHero=gap.normalized;
            bool pacing=Leader || Role==PackRole.Flanker;
            heading=Vector2.Lerp(patrol,toHero,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.63f,1,phase))).normalized;
            if(pacing && phase<.64f && Field.Stand(Feet+patrol*.14f,.42f))
            {
                Move(patrol*(Time.deltaTime*.56f));
                stride=Mathf.Repeat(stride+Time.deltaTime*6,4);
            }
            if(!Leader && !Shooter && Mathf.Abs(heading.x)>.10f)body.flipX=heading.x>0;
            previousHero=Hero;
            return true;
        }

        int WatchFrame()
        {
            float t=Mathf.InverseLerp(watchFrom,watchTo,Time.time);
            if(Leader)return t<.64f?4+(int)stride:0;
            if(Shooter)return t<.38f?1:t<.69f?2:0;
            if(!facesEast || poses.Length<20)return t<.68f?2:0;
            if(Role==PackRole.Flanker)return t<.64f ? (stride<1?0:15+(int)stride) : t<.82f?16:0;
            if(Role==PackRole.Brute)return t<.52f?8:t<.79f?16:0;
            if(TwoLunges)return t<.38f?0:t<.78f?19:1;
            // The low resting pose and the muzzle lift use the original
            // weight-bearing feet, not the airborne frames from the lunge.
            float age=t+packSeat*.08f;
            return t>.81f?0:Mathf.Repeat(age,.46f)<.30f?8:16;
        }

        Vector2 committedAt;
        internal bool ReturningLeap=>TwoLunges && followUp;

        // Estimate first contact against the current feet, not the art's
        // centre. A side step outside the locked lane removes the cue.
        internal const float ContactWindow=.206f;
        internal bool ContactClose => IncomingContact is float eta && eta<=ContactWindow;
        public float? IncomingContact
        {
            get
            {
                if(Field?.Woods!=true || King || Dead || !target || struck || (!WindingUp && !Leaping))return null;
                float wait=WindingUp?Preparation:0;
                float elapsed=Time.time-began;
                if(TwoLunges)
                    return (Hero-landing).sqrMagnitude>LandingRadius*LandingRadius ? null :
                        Mathf.Max(0,wait+LeapTime-elapsed);
                var gap=Hero-committedAt;
                float along=Vector2.Dot(gap,aim);
                float lateral=Vector2.Dot(gap,Vector2.Perpendicular(aim));
                float room=ClawRadius*ClawRadius-lateral*lateral;
                if(room<0 || along< -Behind || travel<.001f)return null;
                float contact=along-Mathf.Sqrt(room);
                if(contact>travel)return null;
                float fraction=Mathf.Clamp01(contact/travel);
                // Invert smoothstep for a body charge. Bolts fly linearly.
                if(!Shooter)fraction=.5f-Mathf.Sin(Mathf.Asin(1-2*fraction)/3);
                float eta=wait+LeapTime*fraction-elapsed;
                return eta<-.035f?null:Mathf.Max(0,eta);
            }
        }

        void ShowIntent(float load)
        {
            if(Dead || Field?.Woods!=true || Field.Royal)return;
            if(Unaware)
            {
                if(Leader || Shooter || Role==PackRole.Flanker)return;
                float dip=.5f+.5f*Mathf.Sin((Time.time-watchFrom)*12+packSeat);
                body.transform.localPosition+=Vector3.down*(.055f*dip);
                body.transform.localRotation=Quaternion.Euler(0,0,(body.flipX?-1:1)*6*dip);
            }
            else if(OffGuard)
            {
                float fade=Mathf.Clamp01((offBalanceUntil-Time.time)*6);
                body.transform.localPosition+=Vector3.down*(.11f*fade);
                body.color=Color.Lerp(body.color,new Color(1,.71f,.46f,body.color.a),.44f*fade);
            }
            else if(WindingUp)
            {
                float brace=Mathf.Sin(load*Mathf.PI);
                if(Role==PackRole.Brute)
                    body.transform.localPosition-=(Vector3)aim*(.23f*brace);
                if(Role==PackRole.Flanker)
                    body.transform.localPosition+=(Vector3)Vector2.Perpendicular(aim)*(.18f*flankSign*brace);
                if(warned && Field.Flashes)body.color=Color.Lerp(body.color,new Color(1,.90f,.72f,body.color.a),.32f);
            }
        }

        void OffBalance(float duration)
        {
            if(Field?.Woods!=true || Field.Royal)return;
            offBalanceUntil=Time.time+duration;
            nextAttack=Mathf.Max(nextAttack,offBalanceUntil+.18f);
            target.Fx.Dust(Feet,-aim);
        }
    }
}
