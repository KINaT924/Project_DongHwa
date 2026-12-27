using UnityEngine;
using static UnityEngine.Mathf;

namespace DongHwa.Zone
{
    public sealed partial class CampScenery
    {
        // Pixel coordinates authored from the upper left. The top two roofs and the
        // bell tower have different baselines, so uniform atlas cells won't fit.
        Sprite YardCut(string source,int x,int y,int w,int h,float pivot)
        {
            var sheet=Resources.Load<Texture2D>(source);
            var sprite=Sprite.Create(sheet,new Rect(x,sheet.height-y-h,w,h),
                new Vector2(.5f,pivot),Ppu,0,SpriteMeshType.FullRect);
            cuts.Add(sprite);
            return sprite;
        }

        Sprite HouseFace()=>field.Site switch
        {
            ForestSite.Cottage=>YardCut("BrambleHearth",5,0,605,552,.076f),
            ForestSite.Abattoir=>YardCut("BrambleHearth",630,10,622,544,.072f),
            _=>YardCut("BrambleHearth",22,553,516,699,.081f)
        };

        Sprite FlowerBed(int type)=>type switch
        {
            0=>YardCut("BrambleThorns",1,67,598,492,.098f),
            1=>YardCut("BrambleThorns",614,96,639,477,.114f),
            2=>YardCut("BrambleThorns",1,654,613,535,.114f),
            _=>YardCut("BrambleThorns",625,676,627,508,.103f)
        };

        SpriteRenderer[] swaying;
        SpriteRenderer[] hush;
        Color hue;
        float mist;
        void PlantBorders()
        {
            if(field.Kind==RoomKind.Shop)return;
            int bed=field.Site switch {
                ForestSite.Churchyard=>3,ForestSite.Cottage=>0,ForestSite.Abattoir=>1,_=>(int)field.Region
            };
            var plant=FlowerBed(bed);
            hue=bed switch {
                0=>new Color(.47f,.95f,.91f),1=>new Color(1,.51f,.19f),
                2=>new Color(.99f,.095f,.22f),_=>new Color(.49f,.77f,1)
            };
            var rng=new System.Random(field.Variant^0x6969);
            float Roll()=>(float)rng.NextDouble();
            var area=field.PlayArea;
            // The high line of each shrub stays outside the paths or under moving feet.
            swaying=new SpriteRenderer[24];
            for(int i=0;i<swaying.Length;i++)
            {
                int edge=i%4;
                bool vertical=edge%2!=0;
                float t=(i/4+.18f+.64f*Roll())/6;
                float x=vertical?(edge==1?area.xMax+.6f:area.xMin-.6f):Lerp(area.xMin+.4f,area.xMax-.4f,t);
                float y=vertical?Lerp(area.yMin,area.yMax-2,t):(edge==0?area.yMax-.6f:area.yMin-1.72f);
                var p=new Vector2(x,y);
                if((p-field.Exits[edge]).sqrMagnitude<10 || (!vertical && field.Terrain==Reach.Ford && Abs(x)<3.1f)) continue;
                float width=(vertical?2.7f:3.35f)*(.72f+.46f*Roll());
                float scale=width/plant.bounds.size.x;
                var item=Place("Wild edge",plant,p,-8600+i,scale,scale);
                item.flipX=Roll()>.5f;
                item.color=new Color(.72f,.71f,.78f,.91f);
                if(bed!=3)swaying[i]=item;
            }
            // Ground mist, smouldering light or cold wisps. Below warnings, never over the HUD.
            hush=new SpriteRenderer[10];
            mist=Roll()*6;
            for(int i=0;i<hush.Length;i++)
            {
                float sign=(i%2==0?-1:1);
                var p=new Vector2(Lerp(area.xMin,area.xMax,(i+Roll())*.1f),area.yMax*sign*(.26f+Roll()*.63f));
                bool wisp=bed==3 || bed==1;
                float size=wisp?.23f+Roll()*.39f:2.65f+Roll()*2.4f;
                hush[i]=Place("Twilight",glow,p,-11880,size,wisp?size:.46f+Roll()*.46f);
            }
        }
        // Small pockets collect at the edge of standing cover. Avoid even rows
        // of identical clumps and keep the middle of each doorway readable.
        void ScatterBeds()
        {
            if(field.Site is ForestSite.Abattoir or ForestSite.Churchyard || field.Kind==RoomKind.Shop)return;
            var rng=new System.Random(field.Variant^0x431aac);
            float Range(float a,float b)=>Lerp(a,b,(float)rng.NextDouble());
            int flora=6+(int)field.Region;
            var area=field.PlayArea;
            int index=0;
            void Patch(Vector2 p,float width)
            {
                if(!area.Contains(p) || field.Terrain==Reach.Ford && Abs(p.x)<3.3f)return;
                foreach(var door in field.Exits)if((p-door).sqrMagnitude<10)return;
                if(field.Site!=ForestSite.None && (p-field.SitePoint).sqrMagnitude<6.25f)return;
                if(field.GrowthBox!=null && (field.GrowthBox.Center-p).sqrMagnitude<4)return;
                var edge=Place("Undergrowth",signs[flora],p,-12500+index++,width,width*Range(.61f,.91f));
                edge.flipX=rng.Next(2)==1;
                edge.transform.localRotation=Quaternion.Euler(0,0,Range(-8,8));
                edge.color=Color.Lerp(new Color(.44f,.51f,.61f,.74f),new Color(.73f,.74f,.79f,.92f),Range(0,1));
            }
            foreach(var prop in field.Props)
            {
                if(prop.Kind is not (CampKind.HollowOak or CampKind.Tree or CampKind.Willow or CampKind.Cairn or
                    CampKind.Saint or CampKind.Stump or CampKind.Arcade or CampKind.Tomb or CampKind.RoseGate))continue;
                float side=rng.Next(2)*2-1;
                var p=prop.Center+new Vector2(side*prop.Size.x*.48f,-prop.Size.y*.52f);
                Patch(p,Range(1.28f,2.08f));
                if(rng.Next(3)!=0)Patch(p+new Vector2(.93f*side,Range(-.51f,.07f)),Range(.56f,.92f));
                if(index>=12)break;
            }
            for(int i=0;i<4;i++)
            {
                var p=new Vector2((i%2==0?1:-1)*Range(4,area.xMax-1), (i<2?1:-1)*(area.yMax-Range(.55f,2.9f)));
                Patch(p,Range(.86f,1.7f));
            }
        }

        void StirBranches()
        {
            if(hush==null)return;
            for(int i=0;i<swaying.Length;i++)
                if(swaying[i])swaying[i].transform.localRotation=Quaternion.Euler(0,0,Sin(elapsed*1.33f+i*2)*1.32f);
            for(int i=0;i<hush.Length;i++)
            {
                float phase=mist+i*3.87f+elapsed*.71f;
                var item=hush[i];
                var c=hue;
                bool spark=item.transform.localScale.x<1;
                c.a=(spark?.31f:.078f)*(.66f+.34f*Sin(phase));
                item.color=c;
                var p=item.transform.localPosition;
                p.x+=Cos(phase)*Time.deltaTime*(spark?.14f:.47f);
                p.y+=Sin(phase*.74f)*Time.deltaTime*.14f;
                item.transform.localPosition=p;
            }
        }
    }
}
