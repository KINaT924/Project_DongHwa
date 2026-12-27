using System.Collections.Generic;
using UnityEngine;

namespace DongHwa.Zone
{
    public enum Reach { Clearing, Ford, Abbey, Eldertree, HuntingPath, Garden }

    public sealed partial class CampField
    {
        public Rect PlayArea { get; private set; }=Bounds;
        public Vector2[] Exits { get; private set; }=ZoneRun.Thresholds;
        public Reach Terrain {get;private set;}

        internal static bool CrossesStream(TrialMap.Node node) => node.Kind==RoomKind.Crossing ||
            node.RiverBend ||
            node.Kind==RoomKind.Patrol && node.Site==ForestSite.None && !node.FinalApproach;

        // Stepping stones are farther from the centre on the churchyard painting.
        // Use the same openings for the current, collision and approach routes.
        internal bool IsCrossing(float y) => Site==ForestSite.Churchyard ?
            Mathf.Abs(y-.24f)<1.52f || Mathf.Abs(y-9.02f)<1.42f || Mathf.Abs(y+8.65f)<1.36f :
            Mathf.Abs(y)<1.7f || Mathf.Abs(y-8.4f)<1.18f || Mathf.Abs(y+8.1f)<1.18f;

        void LayReach(TrialMap.Node node)
        {
            Terrain=Kind switch
            {
                _ when node.Site==ForestSite.Cottage=>Reach.Garden,
                _ when CrossesStream(node) => Reach.Ford,
                RoomKind.Ambush or RoomKind.Patrol=>Reach.HuntingPath,
                RoomKind.Armor or RoomKind.Elite or RoomKind.Vanguard or RoomKind.Rally => Reach.Abbey,
                RoomKind.Hunt or RoomKind.Fork => Reach.Eldertree,
                _=>Reach.Clearing
            };
            if(Terrain==Reach.Clearing)return;
            float w=Terrain switch { Reach.Garden=>16.5f,Reach.Abbey=>19,Reach.HuntingPath=>22,_=>21 };
            float h=Terrain switch { Reach.Garden=>9.25f,Reach.Ford=>11.5f,Reach.HuntingPath=>9.5f,_=>10.5f };
            PlayArea=new Rect(-w,-h,w*2,h*2);
            int side=(Variant&1)==0?1:-1;
            float offset=Terrain==Reach.Ford?5*side:0;
            Exits=new Vector2[]{new(offset,h-.95f),new(w-1,0),new(-offset,.95f-h),new(1-w,0)};
            var plan=new List<CampProp>(props);
            void Put(CampKind kind,float x,float y,float width,float height)
            {
                plan.RemoveAll(p=>p!=GrowthBox && Mathf.Abs(p.Center.x-x)<(width+p.Size.x)*.5f+1.05f &&
                    Mathf.Abs(p.Center.y-y)<(height+p.Size.y)*.5f+1.05f);
                plan.Add(new CampProp(kind,x,y,width,height));
            }
            // Painted 48 x 30 ford. Movement and pursuit cross at three gaps.
            // Arrows and sword waves can pass over open water.
            if(node.Site is ForestSite.Cottage or ForestSite.Churchyard or ForestSite.Abattoir)
                plan.RemoveAll(p=>p!=GrowthBox);
            if(Terrain==Reach.Garden)
            {
                // An orchard lane down the centre, a second way behind the rose fences.
                Put(CampKind.RoseGate,10.6f,-3.95f,5.45f,.84f);
                Put(CampKind.RoseGate,-10.6f,-3.95f,5.45f,.84f);
                Put(CampKind.Well,-10*side,4.24f,2.02f,1.28f);
                Put(CampKind.Stump,3.55f*side,-3.85f,1.45f,.93f);
                Put(CampKind.Willow,-13.72f*side,3f,1.87f,1.25f);
            }
            else if(Terrain==Reach.Ford)
            {
                plan.RemoveAll(p=>p!=GrowthBox && Mathf.Abs(p.Center.x)<6.7f);
                if(GrowthBox!=null && Mathf.Abs(GrowthBox.Center.x)<5.1f)
                {
                    plan.Remove(GrowthBox);
                    Put(CampKind.CacheBox,10.5f*side,-6.35f,GrowthBox.Size.x,GrowthBox.Size.y);
                    GrowthBox=plan[plan.Count-1];
                }
                bool graves=node.Site==ForestSite.Churchyard;
                void Channel(float low,float high)=>Put(CampKind.Stream,0,(low+high)*.5f,graves?3.32f:3.96f,high-low);
                if(graves)
                {
                    Channel(-12,-10.01f);
                    Channel(-7.29f,-1.28f);
                    Channel(1.76f,7.60f);
                    Channel(10.44f,12);
                }
                else
                {
                    Channel(-12,-9.21f);
                    Channel(-6.95f,-1.67f);
                    Channel(1.67f,7.23f);
                    Channel(9.58f,12);
                }
                if(node.Site==ForestSite.Churchyard)
                {
                    // Keep each of the three bridgeheads open.
                    for(int bank=-1;bank<=1;bank+=2)
                    {
                        Put(CampKind.Headstones,12.75f*bank,4.17f,3.82f,1.14f);
                        Put(CampKind.Headstones,9.65f*bank,-4.65f,3.34f,1.06f);
                        Put(CampKind.Saint,16.31f*bank,-4.86f,2.14f,1.14f);
                    }
                }
                else
                {
                Put(CampKind.Pennon,-14*side,4,1.3f,1);
                Put(CampKind.Willow,14*side,-4,2.7f,1.2f);
                }
            }
            else if(Terrain==Reach.HuntingPath)
            {
                Put(CampKind.Cart,14.9f*side,3.6f,3.8f,1.42f);
                Put(CampKind.Tent,-15.2f*side,-4.6f,4.47f,2);
                Put(CampKind.Fence,-14.15f*side,2.75f,4.28f,.65f);
                Put(CampKind.Fence,14.25f*side,-3.35f,4.42f,.65f);
                Put(CampKind.Pennon,-17.21f*side,3.25f,1.5f,1.15f);
                Put(CampKind.Barrel,12.06f*side,2.72f,.82f,.79f);
            }
            else if(node.Site==ForestSite.Abattoir)
            {
                // A loading lane divided by breakable pens, open at both ends.
                for(int bank=-1;bank<=1;bank+=2)
                {
                    Put(CampKind.Fence,6.45f*bank,-3.24f,4.15f,.6f);
                    Put(CampKind.Barrel,9.55f*bank,-3.24f,.86f,.81f);
                    Put(CampKind.Cart,13.63f*bank,4.34f,4.08f,1.35f);
                    Put(CampKind.Fire,14.35f*bank,-5.61f,1.33f,1.06f);
                }
            }
            else if(Terrain==Reach.Abbey)
            {
                Put(CampKind.Arcade,12.6f*side,5.25f,7.25f,1.25f);
                Put(CampKind.Tomb,-13.7f*side,-4.85f,4.45f,1.45f);
                Put(CampKind.Saint,-14*side,4.6f,2.87f,1.4f);
                Put(CampKind.Pennon,14*side,-5.5f,1.73f,1.1f);
            }
            else
            {
                int bank=GrowthBox!=null && GrowthBox.Center.x>0?-1:1;
                if(Kind==RoomKind.Fork)
                    Put(CampKind.HollowOak,0,1.08f,4.45f,2);
                else Put(CampKind.HollowOak,13*bank,-2.95f,5.85f,2.21f);
                Put(CampKind.Willow,-15*bank,3.55f,2.45f,1.3f);
                Put(CampKind.Cairn,-14*bank,-4.4f,2.65f,1.1f);
                Put(CampKind.Stump,13*bank,5,1.91f,1.1f);
            }
            if(GrowthBox!=null && plan.Exists(prop=>prop!=GrowthBox &&
                Mathf.Abs(prop.Center.x-GrowthBox.Center.x)<(prop.Size.x+GrowthBox.Size.x)*.5f+.86f &&
                Mathf.Abs(prop.Center.y-GrowthBox.Center.y)<(prop.Size.y+GrowthBox.Size.y)*.5f+.86f))
            {
                plan.Remove(GrowthBox);
                GrowthBox=PlaceCacheBox(plan,new System.Random(Variant));
                plan.Add(GrowthBox);
            }
            props=plan.ToArray();
        }
    }

    public sealed partial class CampScenery
    {
        SpriteRenderer Ruin(CampProp prop)
        {
            if(prop.Kind is CampKind.RoseGate or CampKind.Headstones)
            {
                var part=prop.Kind==CampKind.RoseGate ? YardCut("BrambleHearth",590,701,654,490,.093f) : FlowerBed(3);
                float span=prop.Size.x*1.09f/part.bounds.size.x;
                var decor=Place(prop.Kind.ToString(),part,prop.Center,-Mathf.RoundToInt(prop.Center.y*100),span,span);
                decor.flipX=prop.Center.x<0;
                return decor;
            }
            bool oak=prop.Kind==CampKind.HollowOak;
            var sheet=Resources.Load<Texture2D>(oak?"GloamRoot":"GloamArches");
            var (x,y,w,h,pivot)=prop.Kind switch
            {
                CampKind.Arcade=>(5,114,775,429,.10f),
                CampKind.Pennon=>(800,4,392,587,.145f),
                CampKind.Tomb=>(3,758,693,468,.13f),
                CampKind.Saint=>(700,596,548,641,.12f),
                _=>(0,0,sheet.width,sheet.height,.155f)
            };
            var art=Sprite.Create(sheet,new Rect(x,sheet.height-y-h,w,h),new Vector2(.5f,pivot),Ppu,0,SpriteMeshType.FullRect);
            cuts.Add(art);
            float size=prop.Size.x*(oak?1.48f:1.21f)/art.bounds.size.x;
            var baseShadow=Place("Moss",glow,prop.Center,-13300,prop.Size.x*.81f,prop.Size.y);
            baseShadow.color=new Color(.026f,.016f,.034f,.92f);
            return Place(prop.Kind.ToString(),art,prop.Center,-Mathf.RoundToInt(prop.Center.y*100),size,size);
        }
    }
}
