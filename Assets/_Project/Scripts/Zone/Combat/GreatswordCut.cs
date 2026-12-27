using UnityEngine;

namespace DongHwa.Zone
{
    // Frame numbers are local to each 96-frame greatsword row in the two Crimson atlases.
    public readonly struct GreatswordCut
    {
        public const float TwinFollowUp = .73f;
        public const float HeavyLink = .087f;
        public const int Guard = 70, Deflect = 75, Charge = 78, Hold = 6, Slam = 10;
        public readonly int First, Contact, Last;
        public readonly float Windup, Recovery, HoldTime;
        public readonly float Travel, Range, Arc, Power;

        GreatswordCut(int first, int contact, int last, float windup, float recovery, float hold,
                      float travel, float range, float arc, float power)
        {
            First = first;
            Contact = first + contact;
            Last = last;
            Windup = windup;
            Recovery = recovery;
            HoldTime = hold;
            Travel = travel;
            Range = range;
            Arc = arc;
            Power = power;
        }

        public GreatswordCut ForBlade(int style,int step,bool forest=false)
        {
            // Keep both bookend swings and their hit stops. The upswing carries the combo.
            if(style==0) return forest ? new GreatswordCut(First,Contact-First,Last,step==2?Windup*.75f:Windup,
                Recovery*(step==3?.72f:.80f),HoldTime,Travel,Range,Arc,Power) : this;
            bool light=style==1;
            // In the woods 26 x .79 x (1 + 1.12) clears a 43 HP hunter,
            // as does a single timed counter. Keep the finisher's old power.
            float strength=light ? (step==3 ? forest?.84f:.88f : forest?.79f:.77f) : .51f;
            return new GreatswordCut(First,Contact-First,Last,Windup*(light?.64f:.75f),
                Recovery*(light?.65f:.73f),HoldTime*.64f,Travel*(light?1.55f:1.22f),
                Range*(light?.87f:.79f),Arc*(light?.73f:.96f),Power*strength);
        }

        public static GreatswordCut At(int step, CharacterData weapon, bool woods=false)
        {
            float timeScale = Mathf.Max(.3f, weapon.attackCooldown) / .77f;
            float r = weapon.attackRange, a = weapon.attackArc;
            // Keep the original contact cells. The wide return cut opens the
            // flanks, then the overhead finisher reaches the next rank.
            if (woods) return step switch
            {
                1 => new(0, 9, 19, .20f*timeScale, .205f*timeScale, .039f, .44f, r+.90f, a+45, 1),
                2 => new(20, 10, 41, .22f*timeScale, .215f*timeScale, .044f, .39f, r+1.16f, a+70, 1.12f),
                3 => new(42, 14, 69, .31f*timeScale, .255f*timeScale, .063f, .52f, r+1.58f, a+30, 1.60f),
                _ => throw new System.ArgumentOutOfRangeException(nameof(step))
            };
            return step switch
            {
                1 => new(0, 9, 19, .32f*timeScale, .35f*timeScale, .10f, .54f, r, a, 1),
                2 => new(20, 10, 41, .34f*timeScale, .33f*timeScale, .10f, .45f, r+.16f, a+20, 1.12f),
                3 => new(42, 14, 69, .49f*timeScale, .42f*timeScale, .16f, .54f, r+.53f, a-50, 1.60f),
                _ => throw new System.ArgumentOutOfRangeException(nameof(step))
            };
        }

        // Indices 4, 5 and 6 are alternatives. A low charge must never flash the next color.
        public static int HoldPose(int tier) => Hold - 3 + Mathf.Clamp(tier, 1, 3);
        public static int ReleasePose(int start, int tier, float progress)
        {
            int frame = start + (int)((Slam - start) * Mathf.Clamp01(progress));
            return Charge + (frame <= Hold ? Mathf.Min(frame, HoldPose(tier)) : frame);
        }

        public int Prepare(float t) => Mathf.Min(Contact-1, First + (int)(Mathf.Clamp01(t) * (Contact-First)));
        public int Return(float t) => Mathf.Min(Last, Contact+1 + (int)(Mathf.Clamp01(t) * (Last-Contact)));
    }
}
