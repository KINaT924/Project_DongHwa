using UnityEngine;
using UnityEngine.UI;

namespace DongHwa.Zone
{
    // 지도와 왕관을 같은 픽셀 격자와 금속 팔레트로 그린다. 전투 중에는 게이지의 폭만 바뀐다.
    internal sealed class RunHudArt
    {
        public static readonly Color32 Ink = new(22, 10, 21, 255);
        public static readonly Color32 Copper = new(116, 57, 34, 255);
        public static readonly Color32 Gold = new(215, 147, 70, 255);
        public static readonly Color32 Ivory = new(255, 224, 154, 255);
        public static readonly Color32 Ruby = new(208, 32, 53, 255);
        public static readonly Color32 Enamel = new(88, 14, 38, 255);
        public readonly Image Image;
        public RectTransform Rect => Image.rectTransform;
        readonly Color32[] pixels;
        readonly Texture2D texture;
        readonly Sprite sprite;
        readonly int width, height;

        public RunHudArt(Transform parent, string name, int w, int h, int scale = 1)
        {
            width = w;
            height = h;
            pixels = new Color32[w*h];
            texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            sprite = Sprite.Create(texture, new Rect(0,0,w,h), Vector2.one*.5f, 100, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            Image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            Image.raycastTarget = false;
            Image.sprite = sprite;
            Rect.SetParent(parent, false);
            Rect.sizeDelta = new Vector2(w*scale, h*scale);
        }

        public void Clear() => System.Array.Clear(pixels, 0, pixels.Length);
        public void Pixel(int x, int y, Color32 color)
        {
            if ((uint)x < width && (uint)y < height) pixels[y*width+x] = color;
        }

        public void Fill(int x, int y, int w, int h, Color32 color)
        {
            for (int j=0; j<h; j++)
            for (int i=0; i<w; i++) Pixel(x+i,y+j,color);
        }

        public void Gem(int x, int y, int radius, Color32 color)
        {
            for (int i=-radius; i<=radius; i++)
            {
                int r = radius - Mathf.Abs(i);
                Fill(x-r,y+i,r*2+1,1,color);
            }
        }

        public void Apply()
        {
            texture.SetPixels32(pixels);
            texture.Apply(false);
        }

        // 상단 오른쪽의 왕관과 검신. 안쪽 164×6칸은 하단의 체력과 지연 게이지가 비친다.
        public void DrawBoss()
        {
            var cloth = new Color32(24,13,22,217);
            for (int y=2; y<32; y++)
            {
                int x = 4+Mathf.Abs(y-11)/3;
                Fill(x,y,181-x,1,cloth);
            }
            Fill(15,31,152,1,Copper);
            Fill(66,31,54,1,Gold);
            for (int i=0; i<4; i++) Gem(87+i*4,31,1,Ivory);
            Fill(6,5,174,12,Ink);
            Fill(7,6,172,10,Copper);
            Fill(9,7,168,9,Gold);
            Fill(11,7,166,8,Ink);
            Fill(12,8,164,6,default);
            Fill(9,15,168,1,Ivory);
            Fill(12,8,164,1,new Color32(52,4,23,135));
            Fill(12,13,164,1,new Color32(255,195,135,114));
            for(int i=1; i<4; i++)
            {
                int x = 12+41*i;
                Fill(x,8,1,6,new Color32(41,13,26,197));
                Fill(x,13,1,2,Gold);
                Pixel(x,8,Gold);
            }
            Gem(7,11,7,Ink);
            Gem(7,11,5,Gold);
            Gem(7,11,4,Copper);
            Gem(7,11,3,Enamel);
            Gem(7,11,2,Ruby);
            Pixel(6,12,Ivory);
            // 뾰족한 세 갈래의 관, 보석과 가장자리의 반사광.
            const int cx = 188;
            for (int i=-15; i<=15; i++)
            {
                int x = cx+i, d = Mathf.Abs(i);
                int bottom = 2+d*2/3, top = d<=8 ? 31-d*2 : 5+d*3/2;
                Fill(x,bottom,1,top-bottom+1,Ink);
                if (d==15) continue;
                Fill(x,bottom+2,1,top-bottom-4,Copper);
                Fill(x,bottom+3,1,top-bottom-6,d<12 ? Enamel : Gold);
                Pixel(x,bottom+2,d<9 ? Gold : Ivory);
                if (d<=8) Fill(x,top-4,1,3,Gold);
            }
            for (int side=-1; side<=1; side+=2)
            {
                int x = cx+side*13;
                Gem(x,25,3,Ink);
                Gem(x,25,2,Gold);
                Pixel(x,26,Ivory);
                for (int i=0;i<9;i++)
                {
                    Pixel(x-side*i,22-i,Gold);
                    Pixel(x-side*i,23-i,Ivory);
                    Pixel(x-side*i,11-i/2,Gold);
                }
            }
            Gem(cx,30,3,Ink);
            Gem(cx,30,2,Ivory);
            Pixel(cx,30,Ruby);
            Gem(cx,14,9,Ink);
            Gem(cx,14,8,Gold);
            Gem(cx,14,7,Copper);
            Gem(cx,14,6,Ink);
            Gem(cx,14,5,Enamel);
            Gem(cx,15,4,Ruby);
            Gem(cx-1,16,2,new Color32(253,93,79,255));
            Gem(cx-2,16,1,Ivory);
            Apply();
        }

        // 피격 표시는 화면 가장자리에만 남기고 중앙은 완전히 투명하게 둔다.
        public void DrawVignette()
        {
            for (int y=0; y<height; y++)
            for (int x=0; x<width; x++)
            {
                float dx = Mathf.Min(x,width-x-1)/(width*.065f);
                float dy = Mathf.Min(y,height-y-1)/(height*.085f);
                float k = Mathf.Max(0,1-Mathf.Min(dx,dy));
                float corner = Mathf.Max(0,1-(dx+dy)*.36f);
                float a = Mathf.Clamp01(.72f*k*k+corner*corner);
                Pixel(x,y,new Color32(255,255,255,(byte)Mathf.RoundToInt(255*a)));
            }
            Apply();
        }

        public void Dispose()
        {
            if (sprite) Object.Destroy(sprite);
            if (texture) Object.Destroy(texture);
        }
    }
}
