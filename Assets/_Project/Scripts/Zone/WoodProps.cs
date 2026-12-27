using System;
using System.Collections.Generic;
using static DongHwa.Zone.CampKind;

namespace DongHwa.Zone
{
    // The ground and actors use the same world frame. Keep the middle of
    // every edge clear, regardless of which doors the expedition connects.
    public sealed partial class CampField
    {
        // Atlas order in Tools/BakeWoods.mjs
        internal int Landscape => Kind switch
        {
            RoomKind.Hunt or RoomKind.Fork or RoomKind.Patrol => 1,
            RoomKind.Crossing or RoomKind.Ambush => 2,
            RoomKind.Rally or RoomKind.Armor or RoomKind.Vanguard => 3,
            RoomKind.Elite or RoomKind.Shrine => 4,
            RoomKind.Crown => 5,
            RoomKind.Camp or RoomKind.Shop => 6,
            _ => 0
        };

        // Each point is a ground contact, never the top edge of its art.
        // Mirror and drift vary a room without moving cover into a gateway
        // or blocking the player's opening swing. A revisit reproduces it.
        CampProp[] WoodProps()
        {
            var pieces=new List<CampProp>(12);
            var rng=new Random(Variant);
            var sign=Royal || Kind==RoomKind.Shop || (Variant&1)==0 ? 1 : -1;
            // Repeated rooms can share a biome. Vary the two sides independently
            // so the long cover, destructible route and sight line change.
            bool branching=Kind is RoomKind.Ambush or RoomKind.Hunt or RoomKind.Patrol
                or RoomKind.Armor or RoomKind.Cache or RoomKind.Elite;
            int pattern=branching?rng.Next(32):0;
            float Drift() => (float)(rng.NextDouble()-.5)*.22f;
            void Add(CampKind kind,float x,float y,float scale=1)
            {
                if((pattern&(x<0?1:2))!=0) y=-y;
                if((pattern&4)!=0) kind=kind switch
                {
                    Rock=>Stump, Stump=>Cairn, Tree=>Willow, Marker=>Rune, _=>kind
                };
                if((pattern&8)!=0 && kind is Cart or Wall)
                {
                    // A fragile alternative to the wagon or the ruined wall.
                    kind=Fence;
                    scale=1.05f;
                }
                if(!Royal && Kind!=RoomKind.Shop) { x+=Drift(); y+=Drift(); }
                if((pattern&16)!=0 && kind==Fence)
                {
                    // Open a narrow firing slit between the two barrels.
                    pieces.Add(new CampProp(Barrel,sign*(x-1),y,.8f,.76f));
                    pieces.Add(new CampProp(Barrel,sign*(x+1),y,.8f,.76f));
                    return;
                }
                var (w,h)=GroundSize(kind);
                pieces.Add(new CampProp(kind,sign*x,y,w*scale,h*scale));
            }
            switch(Kind)
            {
                case RoomKind.Glade:
                    Add(ShrineTree,-9,3.8f); Add(Stump,6,3.4f); Add(Briar,10,-4);
                    Add(Tree,-11,-5,.91f); Add(Fence,-5.6f,-2.9f); Add(Marker,10,5.1f);
                    break;
                case RoomKind.Hunt:
                    Add(Tree,10.6f,4.4f); Add(Cart,-7,3.1f); Add(Stump,4.7f,-3.7f);
                    Add(Barrel,-3.8f,2.4f); Add(Briar,-8.1f,-4); Add(Marker,6.6f,3.2f);
                    Add(Fence,-3.4f,-4.6f); Add(Rock,11.7f,-4,.78f);
                    break;
                case RoomKind.Fork:
                    Add(Fence,-4.7f,2.1f); Add(Fence,5,2.6f); Add(Marker,-3.3f,4.5f);
                    Add(Rock,8.6f,-3.6f); Add(Stump,4,-3.2f); Add(Barrel,-8.1f,2.2f);
                    Add(Willow,10.4f,4); Add(Cart,-8.5f,-4.4f); Add(Barrel,-5.2f,-4);
                    break;
                case RoomKind.Ambush:
                    Add(Willow,6.1f,3.4f); Add(Willow,-10.4f,-3.6f,.88f);
                    Add(Rock,-5.1f,-2.3f); Add(Fence,6.8f,-3.6f);
                    Add(Briar,-8.2f,4); Add(Stump,11.5f,-2.7f);
                    Add(Marker,11.3f,4.9f); Add(Barrel,-4.3f,4.7f);
                    break;
                case RoomKind.Armor:
                    Add(Wall,-6,3.1f); Add(Wall,6.9f,-3.4f); Add(Pillar,-10.5f,3.15f);
                    Add(Pillar,10.8f,-3.4f,.8f); Add(Barrel,-2.7f,3.2f); Add(Barrel,3.6f,-3.25f);
                    Add(Rock,5.4f,3.9f); Add(Standard,9.4f,3.4f); Add(Fence,-7.5f,-3.6f);
                    break;
                case RoomKind.Elite:
                    Add(Cairn,-5.4f,3.2f); Add(Cairn,5.3f,3.2f); Add(ShrineTree,11.4f,4.6f,.86f);
                    Add(Briar,-10.3f,2.8f); Add(Stump,-8.8f,-4.3f); Add(Fence,-4.1f,-4.1f);
                    Add(Rune,10.7f,-4.6f,.9f); Add(Barrel,5.8f,-3.45f);
                    break;
                case RoomKind.Cache:
                    Add(Tent,-8.3f,3.5f); Add(Barrel,-4.5f,2.6f); Add(Well,5.7f,3);
                    Add(Briar,10.7f,4.3f); Add(Fire,-4.9f,-3.3f);
                    Add(Stump,-10.8f,-3.8f); Add(Fence,8.2f,-4f); Add(Barrel,5.05f,-4.4f);
                    break;
                case RoomKind.Rally:
                    Add(Standard,-5.3f,3.1f); Add(Standard,5.3f,3.1f); Add(Cart,-10.1f,4.2f);
                    Add(Wall,10.1f,3.8f); Add(Fence,-6.5f,-3); Add(Fence,6.5f,-3);
                    Add(Barrel,-3.3f,-3.2f); Add(Rock,-11.5f,-5); Add(Barrel,10.5f,-4.4f);
                    break;
                case RoomKind.Camp:
                    Add(Cart,-5.2f,2.4f); Add(Fence,4.8f,-2.3f);
                    Add(Tent,-10.3f,4.9f); Add(Tent,10,3.5f,.88f);
                    Add(Rock,4.15f,3.8f); Add(Barrel,6.7f,1.95f); Add(Barrel,-8.45f,2.1f);
                    Add(Fire,-8.4f,-3.9f); Add(Fence,-3.8f,-4.3f); Add(Tree,10.6f,-4.7f,.82f);
                    break;
                case RoomKind.Shop:
                    Add(Tent,-8.4f,4.25f); Add(Barrel,-4.75f,3.35f); Add(Cart,7.1f,3.7f);
                    Add(Barrel,10.3f,3.3f); Add(Fire,5.8f,-3.65f); Add(Well,-7.9f,-3.1f);
                    break;
                case RoomKind.Crossing:
                    Add(Rock,-8.5f,3.3f); Add(Rock,8.5f,-3.3f); Add(Willow,-11.6f,5f);
                    Add(Willow,10.6f,4); Add(Stump,-4.7f,-3.5f);
                    Add(Fence,5.7f,4.5f); Add(Barrel,2.5f,4.8f); Add(Marker,-9.8f,-4.4f);
                    break;
                case RoomKind.Patrol:
                    Add(Standard,-7.7f,3.5f); Add(Willow,10,4.5f); Add(Cart,-7.6f,-3.1f);
                    Add(Fence,4.4f,2.7f); Add(Rock,-3.6f,3.9f); Add(Barrel,-10.95f,-2.9f);
                    Add(Marker,4.5f,-4.35f); Add(Briar,9.7f,-3.3f);
                    break;
                case RoomKind.Shrine:
                    Add(Altar,-5,3.2f); Add(Rune,5.1f,3.2f); Add(Cairn,-10.7f,3.65f);
                    Add(Cairn,10.7f,3.65f); Add(Fence,7.6f,-4);
                    Add(Barrel,4.35f,-4); Add(ShrineTree,-10.5f,-4.4f,.83f); Add(Fire,-5.4f,-3.6f);
                    break;
                case RoomKind.Vanguard:
                    Add(Pillar,-8.6f,3.7f); Add(Pillar,8.6f,3.7f); Add(Wall,4.15f,3.85f,.83f);
                    Add(Standard,-4.2f,3.65f); Add(Barrel,3.6f,-3.3f); Add(Barrel,-3.6f,-3.3f);
                    Add(Fence,-7,-3.3f); Add(Fence,7,-3.3f); Add(Cairn,11.1f,-4.8f);
                    break;
                case RoomKind.Crown:
                    // The throne, its standards and the columns are outside the fighting floor.
                    // Keep every spear lane and the second-phase summons clear.
                    break;
                default:
                    Add(Marker,5.5f,3); Add(Tree,-11,4.3f); Add(Rock,-6.3f,-3.3f);
                    Add(Barrel,-5.1f,2.1f); Add(Fence,6.8f,-3); Add(Tree,11.4f,-4.9f,.8f);
                    break;
            }
            if(Kind is not (RoomKind.Glade or RoomKind.Shop or RoomKind.Crown or RoomKind.Passage))
            {
                GrowthBox=PlaceCacheBox(pieces,rng);
                pieces.Add(GrowthBox);
            }
            return pieces.ToArray();
        }

        // Keep the centre, both axes and a walkable approach on every side
        // clear. Pick a gap after all mirrored and destructible props are set.
        static CampProp PlaceCacheBox(List<CampProp> pieces,Random rng)
        {
            var (w,h)=GroundSize(CacheBox);
            float best=-1,x=0,y=0;
            for(int i=0;i<80;i++)
            {
                float u=(3.25f+1.7f*(i/4%5))*((i&1)==0 ? 1 : -1);
                float v=(2.15f+1.03f*(i/20))*((i&2)==0 ? 1 : -1);
                float gap=10;
                foreach(var other in pieces)
                    gap=Math.Min(gap,Math.Max(Math.Abs(u-other.Center.x)-(other.Size.x+w)*.5f,
                                               Math.Abs(v-other.Center.y)-(other.Size.y+h)*.5f));
                if(gap<1.15f) continue;
                float score=Math.Min(2,gap)+(float)rng.NextDouble()-.04f*Math.Abs(u);
                if(score<=best) continue;
                best=score;
                x=u;
                y=v;
            }
            if(best<0) throw new InvalidOperationException("The growth chest needs a clear flank.");
            return new CampProp(CacheBox,x,y,w,h);
        }

        // Dimensions in world units at the 32 px/unit bake scale.
        internal static (float width,float height) GroundSize(CampKind kind) => kind switch
        {
            Tree => (1.35f,1.1f), Rock => (2,1.5f), Cart => (3.15f,1.28f),
            Fence => (3,.5f), Tent => (4,2), Fire => (1.25f,.85f), Barrel => (.8f,.76f),
            Marker => (1.18f,.85f), Altar => (2.7f,1.45f), Standard => (.9f,.75f),
            Pillar => (1.66f,1.32f), Briar => (2.3f,1.18f), Willow => (1.5f,1.24f),
            Stump => (1.68f,1.15f), Cairn => (1.82f,1.18f), ShrineTree => (1.6f,1.2f),
            Rune => (1.48f,1), Well => (2.3f,1.56f), Wall => (3.3f,1.25f),
            CacheBox => (1.28f,.78f),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
    }
}
