using DongHwa.Common;
using UnityEngine;

namespace DongHwa.Zone
{
    public partial class Enemy
    {
        float hitHold, pushedUntil, pushSpeed, reaction, reactionAt;
        Vector2 recoilDirection;
        bool slam, thrown;

        // Player resolves damage and weapon-specific stun first. Keep the
        // first two cuts close enough to connect and save travel for a finisher.
        public void CampImpact(Vector2 direction, int force, float pause)
        {
            if (Field == null || Field.Paused || retired) return;
            StopKnockback();
            if (King) return;
            recoilDirection = direction.sqrMagnitude > .0001f ? direction.normalized : -heading;
            reaction = force >= 3 ? 1 : force == 2 ? .65f : .42f;
            if (Field.Woods) reaction *= .65f;
            reactionAt = Time.time;
            if (Committed)
            {
                // Armour absorbs the displacement. Never stretch a displayed
                // charge by hitting the attacker repeatedly.
                reaction *= .42f;
                return;
            }
            if (!Dead && (Leaping || WindingUp)) Interrupt(.14f);
            float freeze = Field.Woods ? Mathf.Clamp(pause,.012f,.056f) : Mathf.Clamp(pause,.025f,.135f);
            hitHold = Time.time + freeze;
            if (Dead) began = hitHold;
            if (kickHeight>0 && Time.time-kickStart<.05f) kickStart += freeze;
            stunUntil = Mathf.Max(stunUntil, hitHold + .075f);
            recoilUntil = Mathf.Max(recoilUntil,hitHold+.09f);
            slam = force >= 3;
            // Speed tapers linearly. Light blows move 0.07 or 0.15 units.
            pushSpeed = (slam ? 11.2f : force==2 ? 3.2f : 2.2f) * (Plated ? .66f : 1f);
            if (Dead && Field.Woods)
            {
                // Survivors stay within reach of the next cut. Only a killing
                // blow sends bodies airborne, spreading them across the arc.
                thrown = true;
                Vector2 outwards = target ? (Feet-Hero).normalized : recoilDirection;
                recoilDirection = (recoilDirection + outwards*.55f).normalized;
                pushSpeed = (lastBlade switch { 0=>slam?12.2f:10.5f,1=>8.7f,2=>7.75f,_=>slam?10f:8f }) * (Plated ? .77f : 1f);
                kickHeight = (lastBlade switch {0=>slam?.59f:.39f,1=>.23f,2=>.165f,_=>.25f}) * (Plated ? .68f : 1f);
                kickStart = hitHold;
                if (target && !slam) target.Fx.Dust(Feet,-recoilDirection);
            }
            pushedUntil = hitHold + pushSpeed/34f;
            if (target && slam) target.Fx.Dust(Feet,-recoilDirection);
        }

        void SlideAfterImpact()
        {
            if (retired || King || pushSpeed<=0 || Time.time<=hitHold) return;
            // Integrate the same travel at 30 and 144 Hz, including the last
            // partial step and the frame the hit stop ends.
            float start = Mathf.Max(hitHold,Time.time-Time.deltaTime);
            float end = Mathf.Min(pushedUntil,Time.time);
            if (end>start)
            {
                float distance = (end-start)*34f*(pushedUntil-(start+end)*.5f);
                Vector2 from = Feet;
                Move(recoilDirection * distance);
                if ((slam || thrown) && distance>.001f && Vector2.Dot(Feet-from,recoilDirection)<distance*.87f)
                {
                    if (thrown && !slam)
                    {
                        // A light kill can bounce off cover but cannot break it.
                        pushSpeed=0;
                        if (target) target.Fx.Dust(Feet,-recoilDirection);
                        return;
                    }
                    WallShock(recoilDirection,.46f);
                    return;
                }
            }
            if (Time.time>=pushedUntil) pushSpeed=0;
        }

        void WallShock(Vector2 direction,float stun)
        {
            StopKnockback();
            pushSpeed=0;
            pushedUntil=0;
            if (!Dead) Interrupt(stun);
            reactionAt=Time.time;
            recoilDirection=-direction;
            reaction=1;
            Field.Strike(Feet,direction,.92f,1.25f,true,34,3);
            if (!thrown) GameSound.Play("Hammer",Field.Woods ? .36f : .64f,Field.Woods ? .91f : .68f);
            if (!target) return;
            target.Fx.Dust(Feet,-direction);
            if (Field.Flashes && !thrown) target.Fx.Burst(Feet + direction*.32f,-direction,true);
        }

        void DrawCamp(float load)
        {
            float age = Time.time - reactionAt;
            if (reaction>0 && age<.23f)
            {
                float pressure = reaction * (1-Mathf.SmoothStep(0,1,Mathf.Max(0,age-.045f)/.185f));
                float recoil = Field.Woods ? pressure : Mathf.Cos(age*33f) * pressure;
                body.transform.localPosition += new Vector3(recoilDirection.x*.16f*recoil,
                    recoilDirection.y*.10f*recoil+.05f*pressure,0);
                body.transform.localScale = Vector3.Scale(body.transform.localScale,
                    new Vector3(1+.12f*pressure,1-.17f*pressure,1));
                body.transform.localRotation = Quaternion.Euler(0,0,-12*recoilDirection.x*recoil);
            }
            else body.transform.localRotation = Quaternion.identity;
            if (thrown && Dead)
            {
                float t=Mathf.Clamp01((Time.time-kickStart)/LiftDuration);
                float tilt=Mathf.Sin(t*Mathf.PI)*(slam ? 26 : 16);
                body.transform.localRotation=Quaternion.Euler(0,0,-tilt*recoilDirection.x);
                // The next wave can already be crossing this spot.
                var tint=body.color;
                tint.a=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.24f,.55f,Time.time-hitHold));
                body.color=tint;
            }

            // Even a correctly spaced charge can cross the player during a
            // roll. Fade only the foreground silhouette, never its ground tell.
            if (target && !Dead)
            {
                Vector2 gap = Hero - Feet;
                if (gap.y>0 && gap.y<1.85f && Mathf.Abs(gap.x)<1.28f)
                {
                    Color tint=body.color;
                    float cover=(1-Mathf.InverseLerp(.48f,1.28f,Mathf.Abs(gap.x))) *
                        (1-Mathf.InverseLerp(.68f,1.85f,gap.y));
                    tint.a*=1-.54f*cover;
                    body.color=tint;
                }
            }
            if (campView==null) return;
            if (Dead) { campView.Hide(); return; }
            if (TwoLunges) campView.MarkLanding(LandingRadius, WindingUp, Leaping, load, leapFraction);
            if (Shooter) campView.AimBow(body,heading,WindingUp,Leaping,load,travel,missile,facesEast);
        }
    }
}
