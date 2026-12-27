using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace DongHwa.Zone
{
    // Tools/BakeCamp.mjs and BakeWoods.mjs paint at 32 pixels per world unit.
    // Only the prop's footprint belongs to the field. Higher branches may
    // overlap a fighter and must reveal them without moving the collider.
    public sealed partial class CampScenery : System.IDisposable
    {
        const int Ppu = 32;
        readonly CampField field;
        readonly Transform root;
        readonly List<Sprite> cuts = new();
        readonly List<Vector2> enemies = new(ZoneRules.MaxAlive);
        readonly SpriteRenderer[] props;
        readonly Sprite[] flame = new Sprite[12];
        readonly SpriteRenderer[] leaves = new SpriteRenderer[18];
        readonly Sprite glow, splinters, staves, spentBox;
        readonly SpriteRenderer westShaft, eastShaft, boxLight;
        readonly List<LightSource> lights = new();
        float elapsed;
        readonly List<(SpriteRenderer tree,Vector2 anchor)> foreground=new();

        sealed class LightSource
        {
            public SpriteRenderer flame, halo, pool;
            public bool campfire;
        }

        public CampScenery(Transform parent, SpriteRenderer ground, CampField field, CampObstacle[] authored=null)
        {
            this.field = field;
            root = new GameObject(field.Woods ? "Woods "+field.Kind : "Abandoned hunter camp").transform;
            root.SetParent(parent, false);
            root.position = Vector3.zero;

            Sprite Cut(Texture2D sheet, int x, int y, int w, int h, float pivot=.5f)
            {
                var s = Sprite.Create(sheet, new Rect(x,sheet.height-y-h,w,h),
                    new Vector2(.5f,pivot), Ppu, 0, SpriteMeshType.FullRect);
                cuts.Add(s);
                return s;
            }

            var atlas = Resources.Load<Texture2D>("CampObjects");
            if(authored==null)
            {
                ground.sortingOrder = -30000;
                ground.transform.position = Vector3.zero;
                ground.transform.localScale = Vector3.one;
                ground.color = Color.white;
            }
            if(field.Woods)
            {
                int tile=field.Landscape;
                string surface=tile switch { 0=>"Loam",1=>"Cinders",2=>"RedFord",3=>"OldBattle",4=>"MoonChapel",_=>null };
                if(field.Region==Woodland.Verge && field.Kind!=RoomKind.Shop && !field.Royal)
                    surface=field.Kind==RoomKind.Fork ? "Loam" : "FallowPath";
                if(field.Region==Woodland.Heart && tile is 0 or 1 or 3) surface="BriarVeins";
                surface=field.Painting ?? (field.Kind==RoomKind.Glade?"GloamVerge":
                    field.Terrain==Reach.HuntingPath?"GloamSnare":
                    field.Terrain==Reach.Ford ? "GloamFord" :
                    field.Terrain==Reach.Abbey ? "GloamAbbey" :
                    field.Terrain==Reach.Eldertree ? "GloamBower" : surface);
                var painting=surface!=null ? Resources.Load<Texture2D>(surface) : null;
                if(painting)
                {
                    ground.sprite=Cut(painting,0,0,painting.width,painting.height);
                    ground.transform.localScale=new Vector3((field.PlayArea.width+6)*Ppu/painting.width,(field.PlayArea.height+7)*Ppu/painting.height,1);
                }
                else ground.sprite = tile==6 ? Resources.Load<Sprite>("CampGround") :
                    Cut(Resources.Load<Texture2D>("WoodlandGrounds"),tile%3*1088,tile/3*704,1088,704);
                // Flip the terrain with the authored cover. Do not mirror
                // the royal seal, the shop counter, or the player's HUD.
                ground.flipX = field.Painting!=null ? field.SitePoint.x<0 :
                    !field.Royal && field.Kind!=RoomKind.Shop && (field.Variant&1)!=0;
                ground.flipY = false;
            }

            for (int i=0; i<flame.Length; i++)
                flame[i] = Cut(atlas,i*32,576,32,42,1f/42);
            glow = Cut(atlas,384,576,128,128);
            var tiles = new Sprite[field.Woods?25:12];
            for (int i=0; i<12; i++)
                tiles[i] = Cut(atlas,i%4*192,i/4*192,192,192,32f/192);
            if(field.Woods && !field.Royal)
            {
                var landmarks=Resources.Load<Texture2D>("WoodlandObjects");
                for(int i=0; i<12; i++)
                    tiles[12+i] = Cut(landmarks,i%4*192,i/4*192,192,192,32f/192);
            }
            splinters = tiles[9];
            staves = tiles[10];
            if(field.GrowthBox!=null)
            {
                var chest=Resources.Load<Texture2D>("GrowthBox");
                tiles[24]=Cut(chest,0,0,96,96,26f/96);
                spentBox=Cut(chest,96,0,96,96,26f/96);
                boxLight=Place("Amber lantern",glow,field.GrowthBox.Center+Vector2.up*.22f,-10120,1.12f,.79f);
            }

            // Full crowns are grounded at the root flare. Their shadows and the
            // decorative fringe never participate in the field's collision data.
            Sprite[] giants=null;
            float treeScale=1;
            if(field.Woods && !field.Royal)
            {
                var bark=Resources.Load<Texture2D>("OldGrowth");
                int w=bark.width/2,h=bark.height/2;
                giants=new Sprite[4];
                for(int i=0;i<4;i++)giants[i]=Cut(bark,i%2*w,i/2*h,w,h,.085f);
                treeScale=210f/w;
            }
            var details=giants!=null ? Resources.Load<Texture2D>("Keepsakes") : null;
            var carved=new Sprite[9];
            Sprite Woodwork(int id)
            {
                // Rows have different baselines. Trim the empty gutter before
                // scaling to the authored width, keeping the pole at the feet.
                if(carved[id])return carved[id];
                (int x,int y,int w,int h,float pivot)=id switch
                {
                    0=>(14,43,415,331,.133f),1=>(480,25,273,356,.192f),
                    2=>(833,26,414,355,.23f),3=>(12,403,394,431,.176f),
                    4=>(477,395,291,447,.09f),5=>(836,392,407,450,.175f),
                    6=>(8,854,390,370,.24f),7=>(405,867,410,348,.17f),
                    _=>(828,881,420,332,.21f)
                };
                return carved[id]=Cut(details,x,y,w,h,pivot);
            }
            props = new SpriteRenderer[field.Props.Count];
            for (int i=0; i<props.Length; i++)
            {
                var prop = field.Props[i];
                if(authored!=null)
                {
                    var item=props[i]=authored[i].GetComponent<SpriteRenderer>();
                    item.sortingOrder=-RoundToInt(prop.Center.y*100);
                    if(prop.Kind==CampKind.Fire)
                        Light(prop.Center,prop.Center+Vector2.down*.10f,item.sortingOrder+1,true);
                    continue;
                }
                if(prop.Kind==CampKind.Stream)continue;
                if(prop.Kind>=CampKind.Arcade)
                {
                    props[i]=Ruin(prop);
                    continue;
                }
                if(prop.Kind==CampKind.Landmark)
                {
                    props[i]=BuildLandmark(prop,-RoundToInt(prop.Center.y*100));
                    continue;
                }
                bool right = prop.Center.x > 0;
                int index = prop.Kind switch
                {
                    CampKind.Tree => right ? 8 : 0,
                    CampKind.Tent => right ? 7 : 4,
                    _ => (int)prop.Kind < 7 ? (int)prop.Kind : 12 + (int)prop.Kind - (int)CampKind.Marker
                };
                int order = -RoundToInt(prop.Center.y*100);
                float size = prop.Size.x/CampField.GroundSize(prop.Kind).width;
                var model=tiles[index];
                if(giants!=null && prop.Kind is CampKind.Tree or CampKind.Willow)
                {
                    model=giants[prop.Kind==CampKind.Willow?2:field.Landscape==1?1:(i&1)*3];
                    size*=treeScale;
                }
                int detail=details ? prop.Kind switch
                {
                    CampKind.Fence=>0, CampKind.Barrel=>1, CampKind.Cart=>2,
                    CampKind.Stump=>3, CampKind.Marker=>4, CampKind.Well=>5,
                    CampKind.Rock=>6, CampKind.Wall=>7, CampKind.CacheBox=>8, _=>-1
                } : -1;
                var sr=props[i]=Place(prop.Kind.ToString(),model,prop.Center,order,size,size);
                if(detail>=0)
                {
                    sr.sprite=Woodwork(detail);
                    float width=prop.Size.x*(detail switch{1=>1.24f,4=>1.42f,8=>1.38f,_=>1.08f});
                    float fit=width/sr.sprite.bounds.size.x;
                    sr.transform.localScale=new Vector3(fit,fit*(detail==0?.72f:1),1);
                    sr.color=detail==8?Color.white:new Color(.84f,.84f,.9f);
                    var baseShadow=Place("Ground contact",glow,prop.Center,-13500,width*.52f,.53f*prop.Size.y);
                    baseShadow.color=new Color(.035f,.017f,.05f,.96f);
                }
                if(prop.Kind==CampKind.Standard && field.Objective?.Kind==CampKind.Totem)
                    sr.color=new Color(.39f,.39f,.52f);
                sr.flipX = right && prop.Kind is CampKind.Tent or CampKind.Tree or CampKind.Fence;
                if (prop.Kind == CampKind.Fire)
                    Light(prop.Center,prop.Center+Vector2.down*.10f,order+1,true);
            }

            void Torch(float x,float y)
            {
                Vector2 point = new(x,y);
                Place("Pine torch",tiles[11],point,-10100);
                Light(point,point+Vector2.up*(49f/Ppu),-10099,false);
            }
            if(field.Royal)
            {
                foreach(int s in new[]{-1,1})
                {
                    Torch(s*3.28f,6.94f);
                    Torch(s*11.3f,7.55f);
                    Torch(s*9.6f,-8.21f);
                    Torch(s*14.56f,-2.89f);
                }
            }
            else
            {
                float dx=field.PlayArea.xMax-14,dy=field.PlayArea.yMax-7.5f;
                Torch(-7.7f,7.8f+dy);
                Torch(8.8f,7.83f+dy);
                Torch(-14.43f-dx,-3.8f);
                Torch(14.47f+dx,1.97f);
                Torch(8.18f,-8.55f-dy);
            }

            if(field.Woods && !field.Royal && field.Kind!=RoomKind.Shop)
            {
                var grove=Resources.Load<Texture2D>("Thicket");
                Sprite[] trees=new Sprite[8];
                for(int i=0;i<8;i++) trees[i]=Cut(grove,i%4*256,i/4*256,256,256,34f/256);
                var random=new System.Random(319*field.Variant+field.Landscape);
                float Noise()=> (float)random.NextDouble();
                void Plant(float x,float y,bool shrub,int order,float size)
                {
                    int k=random.Next(4);
                    if(!shrub && (field.Landscape==1 || field.Landscape==3) && k==0)k=1;
                    var art=shrub ? trees[k+4] : giants[k];
                    if(!shrub)size*=treeScale*1.28f;
                    var tree=Place("Blackthorn",art,new Vector2(x,y),order,size,size);
                    tree.color=shrub ? new Color(.67f,.74f,.82f) : new Color(.62f,.71f,.76f);
                    tree.flipX=Noise()>.5f;
                }
                float ex=field.PlayArea.xMax-14,ey=field.PlayArea.yMax-7.5f;
                int extra=RoundToInt(ex/2.15f);
                for(int side=-1;side<=1;side+=2)
                {
                    for(int i=0;i<3+extra/2;i++)
                    {
                        var pos=new Vector2(side*(5.7f+5.2f*i),-15.1f-ey-i*.45f);
                        float scale=treeScale*(1.31f+.12f*Noise());
                        var fringe=Place("Overhanging branches",giants[(i+field.Variant)&3],pos,1580+i,scale,scale);
                        fringe.flipX=side<0;
                        foreground.Add((fringe,pos));
                    }
                    for(int i=0;i<6+extra;i++)
                        Plant(side*(3.2f+2.55f*i),5.1f+ey+1.7f*Noise(),false,-24500+i,.78f+.4f*Noise());
                    for(int i=0;i<7+extra;i++)
                    {
                        Plant(side*(13.8f+ex+Noise()),6+ey-i*2.32f,Abs(6+ey-i*2.32f)<1.8f,-23400+i,.82f+.32f*Noise());
                        Plant(side*(2.7f+i*2.1f),-8.85f-ey+.42f*Noise(),true,-20600+i,.76f+.38f*Noise());
                        Plant(side*(3.1f+i*2.05f),4.6f+ey+.96f*Noise(),true,-21500+i,.58f+.37f*Noise());
                    }
                }
            }
            if(field.Woods)ScatterAir();
            var rays = Cut(atlas,552,582,208,180);
            westShaft = Place("Moon through branches",rays,new Vector2(-6.7f,5.6f),848,1.18f,1.9f);
            eastShaft = Place("Moon through branches",rays,new Vector2(8.2f,3.6f),848,1.4f,2.07f);
            Sprite bronze = Cut(atlas,528,579,9,10), crimson = Cut(atlas,528,592,9,6);
            for (int i=0; i<leaves.Length; i++)
                leaves[i] = Place("Leaf",i%3==0?bronze:crimson,Vector2.zero,i%5==0?1500:-8450);
            if(field.Woods && !field.Royal) DressGround(ground);
            Draw(Vector2.zero);
        }

        SpriteRenderer Place(string name, Sprite sprite, Vector2 point, int order, float w=1, float h=1)
        {
            var sr = new GameObject(name).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(root,false);
            sr.transform.localPosition = point;
            sr.transform.localScale = new Vector3(w,h,1);
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        SpriteRenderer bargain,bargainGlow;
        public void ShowBargain(int site, Vector2 point,bool visible)
        {
            if(!bargain && visible)
            {
                var tex=Resources.Load<Texture2D>("Bargains");
                var sprite=Sprite.Create(tex,new Rect(site*96,0,96,96),new Vector2(.5f,20f/96),40,0,SpriteMeshType.FullRect);
                cuts.Add(sprite);
                bargain=Place("Forest bargain",sprite,point,-9100);
                bargainGlow=Place("Candle reflection",glow,point+new Vector2(.54f,.35f),-9099,.81f,.81f);
            }
            if(!bargain) return;
            bargain.enabled=bargainGlow.enabled=visible;
            bargainGlow.color=new Color(1,.39f,.08f,.46f+.05f*Sin(Time.time*12)+.04f*Sin(Time.time*19));
        }

        void Light(Vector2 feet,Vector2 tip,int order,bool campfire)
        {
            float size = campfire ? 1.06f : .78f;
            lights.Add(new LightSource {
                campfire=campfire,
                flame=Place("Embers",flame[0],tip,order,size,size),
                halo=Place("Firelight",glow,tip+Vector2.up*.35f,order+1,1.1f,1.1f),
                pool=Place("Reflected fire",glow,feet,-11100,campfire?2.8f:2.3f,1.48f)
            });
        }

        static bool Behind(CampProp prop,Vector2 feet)
        {
            Vector2 d = feet-prop.Center;
            if (d.y < 0) return false;
            float height = prop.Kind switch
            {
                CampKind.Tree or CampKind.Willow or CampKind.ShrineTree => 6.4f,
                CampKind.Standard or CampKind.Pillar => 4.1f,
                CampKind.Well or CampKind.Rune or CampKind.Cairn => 2.9f,
                CampKind.Altar or CampKind.Briar or CampKind.Wall or CampKind.Marker => 2.15f,
                CampKind.HollowOak => 7.5f,
                CampKind.Arcade or CampKind.Saint => 4.3f,
                CampKind.Tomb or CampKind.Pennon => 3.15f,
                CampKind.Headstones=>3f,
                CampKind.RoseGate=>4.5f,
                CampKind.Landmark => 6.2f,
                CampKind.Tent => 3.3f,
                CampKind.Stump or CampKind.Fence or CampKind.Rock => 1.85f,
                CampKind.Cart => 2.25f,
                CampKind.Fire => 1.58f,
                _ => 1.2f
            };
            float width = (prop.Kind is CampKind.Tree or CampKind.Willow or CampKind.ShrineTree) && d.y>1
                ? 3.15f : prop.Size.x*.5f;
            return d.y < height && Abs(d.x)<width+.34f;
        }

        void DrawProp(int i,float dt,Vector2 player)
        {
            var prop = field.Props[i];
            var sr = props[i];
            if(!sr)return;
            if (prop.Broken)
            {
                if (sr.sortingOrder==-8950) return;
                sr.sprite = prop.Kind==CampKind.CacheBox ? spentBox : prop.Kind==CampKind.Barrel ? staves : splinters;
                float scale=prop.Size.x/CampField.GroundSize(prop.Kind).width;
                sr.transform.localScale=new Vector3(scale,scale,1);
                sr.sortingOrder = -8950;
                sr.color = Color.white;
                return;
            }
            float target = 1f;
            if (Behind(prop,player)) target = .30f;
            else
            {
                foreach (var point in enemies)
                {
                    if (!Behind(prop,point)) continue;
                    target = .48f;
                    break;
                }
            }
            var c = sr.color;
            if (c.a==target) return;
            c.a = MoveTowards(c.a,target,dt*6);
            sr.color = c;
        }

        public void Draw(Vector2 player)
        {
            // In the waiting pose combat is paused but wind and flame continue.
            // Opening the pause menu freezes both through the scaled clock.
            float dt = Time.deltaTime;
            elapsed += dt;
            enemies.Clear();
            foreach (var unit in Enemy.Alive)
                if (unit && !unit.Dead) enemies.Add(unit.transform.position);
            for (int i=0; i<props.Length; i++) DrawProp(i,dt,player);
            GlowLandmark();
            if(air.Count>0)Wind();
            if(signs!=null) DrawHunt(player);
            if(field.View) DrawFringe(player,dt);
            if(boxLight)
            {
                boxLight.enabled=!field.GrowthBox.Broken;
                boxLight.color=new Color(1,.69f,.23f,.43f+(field.Flashes?.09f*Sin(elapsed*3.3f):0));
            }
            var lightColor=Canopy;
            lightColor.a=.11f+.025f*Sin(elapsed*.51f);
            westShaft.color=lightColor;
            lightColor.a=.085f+.025f*Cos(elapsed*.43f);
            eastShaft.color=lightColor;
            for (int i=0; i<lights.Count; i++)
            {
                var light = lights[i];
                float t = elapsed+i*1.71f;
                float f = field.Flashes ? .06f*Sin(t*8)+.035f*Sin(t*17) : 0;
                light.flame.sprite = flame[FloorToInt(t*13)%flame.Length];
                light.halo.color = new Color(1,.28f,.06f,.36f+f);
                light.pool.color = new Color(1,.42f,.09f,(light.campfire?.47f:.34f)+f);
            }
            for (int i=0; i<leaves.Length; i++)
            {
                float t = elapsed*(.08f+.007f*(i%6))+i*.618f;
                float k = Repeat(t,1);
                var leaf = leaves[i];
                float x = Repeat(i*19.35f+Floor(t)*4.27f,field.PlayArea.width)-field.PlayArea.xMax+1.53f*k+.34f*Sin(t*17);
                float y = Repeat(i*12.12f,field.PlayArea.height)-field.PlayArea.yMax+4.5f-5*k+.15f*Sin(t*11);
                leaf.transform.localPosition = new Vector3(Round(x*Ppu)/Ppu,Round(y*Ppu)/Ppu,0);
                leaf.transform.localScale = new Vector3(Cos(t*21),1,1);
                leaf.color = new Color(1,1,1,.77f*Clamp01(Min(k,1-k)*6));
            }
        }

        // One reused camp atlas for fine ash, distant marsh lights and river glints.
        readonly List<SpriteRenderer> air=new();
        void ScatterAir()
        {
            for(int i=0;i<(field.Terrain==Reach.Clearing?22:39);i++)
                air.Add(Place("Dust in moonlight",glow,Vector2.zero,i%4==0?1200:-8530));
        }
        void Wind()
        {
            bool ford=field.Terrain==Reach.Ford;
            bool ember=field.Royal || field.Landscape is 1 or 3 or 6;
            for(int i=0;i<air.Count;i++)
            {
                var sr=air[i];
                float age=elapsed*(.074f+.009f*(i%5))+.411f*i;
                float k=Repeat(age,1),seed=Floor(age)+field.Variant;
                float x=Repeat(i*18.83f+seed*5.7f,field.PlayArea.width-2)-field.PlayArea.xMax+1;
                float y=Repeat(i*5.7f+seed*3.1f,field.PlayArea.height-1)-field.PlayArea.yMax+.5f;
                float pulse=Sin(PI*k);
                Vector2 position;
                if(i<4)
                {
                    // A thin moving bank of mist along the sides, below all tell graphics.
                    position=new Vector2((i%2==0?-1:1)*(field.PlayArea.xMax*.63f+3*Cos(age)),(i<2?1:-1)*field.PlayArea.yMax*.67f);
                    sr.transform.localScale=new Vector3(5.6f,1.5f+.34f*Cos(age),1);
                    sr.color=Canopy*(.76f+.14f*Sin(age));
                }
                else
                {
                    position=new Vector2(x+k*1.35f+.32f*Sin(age*8),y+2.15f*k);
                    float radius=.029f+.012f*Sin(i*13+age*5);
                    sr.transform.localScale=new Vector3(radius,radius,1);
                    var tint=ember ? new Color(1,.55f,.25f) : Canopy;
                    tint.a=pulse*(.49f+.14f*Sin(age*21));
                    sr.color=tint;
                    if(ford && i%3==0)
                    {
                        sr.transform.localScale=new Vector3(.16f*pulse,.019f,1);
                        position.x=Sin(i*3.74f+.31f*age)*1.61f;
                        position.y=y-2.3f*k;
                        bool crossing=field.IsCrossing(position.y);
                        sr.color=new Color(.64f,.9f,1,crossing?0:.67f*pulse);
                    }
                }
                sr.transform.localPosition=position;
            }
        }

        void DrawFringe(Vector2 player,float dt)
        {
            Vector2 drift=(Vector2)field.View.transform.position*-.085f;
            foreach(var (tree,anchor) in foreground)
            {
                Vector2 rootAt=anchor+drift;
                tree.transform.localPosition=rootAt;
                float height=tree.bounds.max.y;
                bool Covered(Vector2 p)=>p.y<height+.45f && Abs(p.x-rootAt.x)<4.9f;
                bool danger=Covered(player);
                if(!danger)foreach(var p in enemies)if(Covered(p)){danger=true;break;}
                tree.color=new Color(.31f,.4f,.47f,MoveTowards(tree.color.a,danger?.11f:.89f,dt*9));
            }
        }

        public void Dispose()
        {
            if (root)
            {
                root.gameObject.SetActive(false);
                Object.Destroy(root.gameObject);
            }
            foreach (var s in cuts) Object.Destroy(s);
            cuts.Clear();
        }
    }
}
