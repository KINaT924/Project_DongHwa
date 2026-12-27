using UnityEngine;

namespace DongHwa.Zone
{
    // Charge tier belongs to this button press. The grade of the R slot
    // applies to the whole move and never edits a shared SkillData asset.
    internal readonly struct ChargePattern
    {
        public readonly RSkillKind Kind;
        public readonly int Tier;
        public readonly Vector2 Origin, Aim, First, Second;
        public readonly float Length, HalfWidth, Damage;
        public static float RangeScale(int level) => 1+.06f*level;
        public static float DamageScale(int level) => 1+.10f*level;

        internal ChargePattern(Vector2 at,Vector2 direction,RSkillKind kind,float reach,float width)
        {
            Origin=at; Aim=First=direction; Second=default;
            Tier=1; Kind=kind; Length=reach; HalfWidth=width; Damage=1;
        }

        public ChargePattern(SkillData skill,Vector2 origin,Vector2 aim,int tier,CampField field,
            RSkillKind kind=RSkillKind.Strike,int level=0,float dashReach=float.MaxValue)
        {
            Origin=origin;
            Aim=aim;
            Tier=tier;
            Kind=kind;
            First=aim;
            Second=default;
            var size=SkillCaster.ChargeSize(skill,tier,field);
            Length=size.length*RangeScale(level);
            HalfWidth=size.halfWidth*RangeScale(level);
            Damage=skill.MultiplierAt(tier)*DamageScale(level);
            if (kind==RSkillKind.Fork)
            {
                float angle=25*Mathf.Deg2Rad;
                var forward=aim*Mathf.Cos(angle);
                var spread=Vector2.Perpendicular(aim)*Mathf.Sin(angle);
                First=forward+spread;
                Second=forward-spread;
                Length*=.95f;
                HalfWidth*=.60f;
                Damage*=.85f;
            }
            else if (kind==RSkillKind.Ring)
            {
                Length=3.45f*RangeScale(level);
                HalfWidth=0;
                Damage=2.25f*DamageScale(level);
            }
            else if (kind==RSkillKind.Dash)
            {
                Length=Mathf.Min(dashReach,4.6f*RangeScale(level));
                HalfWidth=1.05f*RangeScale(level);
                Damage=2.50f*DamageScale(level);
            }
        }

        // The two arms of a fork are one attack. Each enemy participates
        // once in both the Thorn target count and the actual damage pass.
        public bool Contains(Vector2 point,CampField field)
        {
            if (Kind==RSkillKind.Ring)
                return (point-Origin).sqrMagnitude<=Length*Length && (field==null || field.Clear(Origin,point));
            return SkillCaster.InStrikeLane(Origin,First,Length,HalfWidth,point,field) ||
                Kind==RSkillKind.Fork && SkillCaster.InStrikeLane(Origin,Second,Length,HalfWidth,point,field);
        }

        public Vector2 Push(Vector2 point)
        {
            var delta=point-Origin;
            if (Kind==RSkillKind.Ring && delta.sqrMagnitude>.0001f) return delta.normalized;
            if (Kind==RSkillKind.Fork)
                return Vector2.Dot(delta,Vector2.Perpendicular(Aim))>=0 ? First : Second;
            return Aim;
        }
    }
}
