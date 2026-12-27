using UnityEngine;
using static UnityEngine.Mathf;

namespace DongHwa.Zone
{
    // The boundary is fixed at windup. Only the bright travelling lip
    // has a hit; the dark, split earth behind it is already safe.
    sealed class KingRift : System.IDisposable
    {
        public const float Radius=6.8f;
        const int PixelsPerUnit=20, Size=(int)(Radius*2*PixelsPerUnit);
        const byte Outside=255;
        enum Ink : byte { Soil, Shadow, Fault, Border, Tooth }
        readonly byte[] distance=new byte[Size*Size];
        readonly Ink[] art=new Ink[Size*Size];
        readonly Color32[] pixels=new Color32[Size*Size];
        readonly SpriteRenderer mark;
        readonly Texture2D sheet;
        readonly Sprite sprite;
        int lastFrame=-1;
        bool disposed;

        public KingRift()
        {
            sheet=new Texture2D(Size,Size,TextureFormat.RGBA32,false) {
                filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp,name="Royal fissures"
            };
            sprite=Sprite.Create(sheet,new Rect(0,0,Size,Size),Vector2.one*.5f,PixelsPerUnit,0,SpriteMeshType.FullRect);
            sprite.name="Royal rupture";
            mark=new GameObject("King's rupture").AddComponent<SpriteRenderer>();
            mark.sprite=sprite;
            mark.sortingOrder=-5550;
            mark.enabled=false;
            for (int i=0;i<pixels.Length;i++)
            {
                float x=i%Size+.5f-Size*.5f,y=i/Size+.5f-Size*.5f;
                float r=Sqrt(x*x+y*y), edge=Size*.5f-r;
                if (edge<0) {distance[i]=Outside;continue;}
                distance[i]=(byte)RoundToInt(254*r/(Size*.5f));
                float tooth=Atan2(y,x)*16/(2*PI);
                // A jagged fault with short forks, one for each of the
                // sixteen inward-pointing teeth on the outer warning.
                float notch=Repeat(tooth+.5f,1)-.5f;
                float spine=notch*r*.39f;
                float split=spine+PingPong(r*.51f,3)-1.5f+
                    (PingPong(r*.38f,5)-2.5f)*Sin(Round(tooth)*3.13f+1.7f);
                float branch=Repeat(r+Round(tooth)*7,27);
                float gap=Abs(split);
                if (branch<12) gap=Min(gap,Abs(split-(branch*.65f))+.43f);
                art[i]=edge<1.3f ? Ink.Shadow : edge<3 ? Ink.Border :
                    edge<11 && Abs(spine)<(11-edge)*.55f ? Ink.Tooth :
                    gap<.91f ? Ink.Fault : gap<2.3f ? Ink.Shadow : Ink.Soil;
            }
        }

        public void Draw(Vector2 origin,float phase,bool striking,bool flashes,bool glint)
        {
            mark.enabled=true;
            mark.transform.position=origin;
            int front=RoundToInt(254*Clamp01(phase));
            int frame=front+(striking ? 256 : 0)+(flashes ? 512 : 0)+(glint ? 1024 : 0);
            if (frame==lastFrame) return;
            lastFrame=frame;
            var limits=CampField.Bounds;
            int xMin=CeilToInt((limits.xMin-origin.x)*PixelsPerUnit+Size*.5f-.5f);
            int xMax=FloorToInt((limits.xMax-origin.x)*PixelsPerUnit+Size*.5f-.5f);
            int yMin=CeilToInt((limits.yMin-origin.y)*PixelsPerUnit+Size*.5f-.5f);
            int yMax=FloorToInt((limits.yMax-origin.y)*PixelsPerUnit+Size*.5f-.5f);
            var hot=new Color32(253,55,58,240);
            var ice=new Color32(178,250,239,246);
            var amber=new Color32(255,190,102,244);
            var core=glint ? ice : flashes ? new Color32(255,243,190,255) : amber;
            for (int i=0;i<pixels.Length;i++)
            {
                int radius=distance[i];
                if (radius==Outside) continue;
                if (i%Size<xMin || i%Size>xMax || i/Size<yMin || i/Size>yMax)
                {
                    pixels[i]=default;
                    continue;
                }
                int age=front-radius;
                if (striking && age>=-3)
                {
                    pixels[i]=age<4 ? core : age<10 ? hot :
                        age<43 && art[i]==Ink.Fault ? new Color32(222,60,29,(byte)((43-age)*5)) : default;
                    continue;
                }
                pixels[i]=art[i] switch
                {
                    Ink.Tooth=>glint ? ice : amber,
                    Ink.Border=>hot,
                    Ink.Shadow=>new Color32(45,4,23,204),
                    Ink.Fault=>striking ? hot : age<0 ? new Color32(149,22,47,194) :
                        age<11 ? amber : glint ? ice : hot,
                    _=>new Color32(182,8,40,(byte)(!striking && age>=0 ? 85 : 48))
                };
            }
            sheet.SetPixels32(pixels);
            sheet.Apply(false);
        }

        public void Hide()
        {
            lastFrame=-1;
            if (mark) mark.enabled=false;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed=true;
            Hide();
            if (mark) Object.Destroy(mark.gameObject);
            if (sprite) Object.Destroy(sprite);
            if (sheet) Object.Destroy(sheet);
        }
    }
}
