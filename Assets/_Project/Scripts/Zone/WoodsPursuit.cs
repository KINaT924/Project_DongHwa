using UnityEngine;

namespace DongHwa.Zone
{
    // A chest's trap is independent of the map generator, the loot roll,
    // the order of visits and the angle from which it was struck.
    public sealed class WoodsPursuit
    {
        public static int Roll(int seed,int room)
        {
            var rng=new System.Random(unchecked(seed*73856093 ^ room*19349663 ^ 0x6D2B79F5));
            return rng.Next(100)<40 ? rng.Next(15,21) : 0;
        }

        public const int Waves=3;
        public readonly int Total;
        public int Entered { get; private set; }
        public int Living { get; private set; }
        public int Remaining => Total-Entered+Living;
        public int Wave { get; private set; }=1;
        public int WaveEnd => (Total*Wave+Waves-1)/Waves;
        public Vector2 Anchor { get; }
        readonly float side;

        public WoodsPursuit(int size,Vector2 feet)
        {
            Total=size;
            side=feet.x>0 ? -1 : 1;
            Anchor=new Vector2(side*Mathf.Clamp(8.65f-Mathf.Abs(feet.x),4.45f,8.65f),0);
        }

        public bool CanJoin(int alive) => Entered<WaveEnd && alive<ZoneRules.MaxAlive;
        public bool Advance()
        {
            if(Entered<WaveEnd || Wave>=Waves || Living>3) return false;
            Wave++;
            return true;
        }
        internal void Joined() { Entered++; Living++; }
        internal void Lost() => Living--;

        // The entrance stays on the same flank even when the hero charges
        // straight at the warning. Leave room for ordinary packs already here.
        public bool TrySlot(CampField field,Vector2 player,Vector2[] occupied,int living,out Vector2 point)
        {
            int rank=Entered-(Total*(Wave-1)+Waves-1)/Waves;
            float row=rank/3;
            float wing=(rank%3) switch { 0=>0,1=>-1.42f,_=>1.42f };
            var desired=Anchor+new Vector2(side*1.41f*row,wing+.34f*row);
            point=default;
            float cost=float.PositiveInfinity;
            for(int i=0;i<600 && i*.36f<cost;i++)
            {
                float a=i*2.39996f;
                var p=desired+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*(.6f*Mathf.Sqrt(i));
                if(side*p.x<2.95f || Mathf.Abs(p.x)>12.65f || Mathf.Abs(p.y)>5.95f ||
                    !field.Stand(p,.55f) || (player-p).sqrMagnitude<14.44f) continue;
                bool taken=false;
                for(int j=0;j<living;j++)
                    if((occupied[j]-p).sqrMagnitude<1.69f) {taken=true;break;}
                if(taken) continue;
                float next=i*.36f+(field.InView(p,.95f)?0:9)+(field.Clear(player,p)?0:5);
                if(next>=cost) continue;
                point=p;
                cost=next;
            }
            return !float.IsPositiveInfinity(cost);
        }
    }
}
