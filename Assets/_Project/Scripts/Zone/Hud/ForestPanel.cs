using UnityEngine;
using UnityEngine.UI;

namespace DongHwa.Zone
{
    // Small pixel ornaments in canvas units, with no generated textures.
    [ExecuteAlways, RequireComponent(typeof(CanvasRenderer))]
    public sealed class ForestPanel : MaskableGraphic
    {
        public enum Style { Objective, Chapter, Voice, Alert, Door }
        public Style style;
        float level;
        public void SetLevel(float value)
        {
            if (Mathf.Approximately(level,value)) return;
            level = value;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = rectTransform.rect;
            float w = r.width, h = r.height;
            Color32 gold = new(231,186,114,255), ink = new(25,15,31,228);
            Color32 red = new(233,66,66,255), light = new(255,237,181,255);
            void Bar(float x,float y,float width,float height,Color32 c)
            {
                if (width<=0 || height<=0) return;
                int i = mesh.currentVertCount;
                x += r.xMin;
                y += r.yMin;
                mesh.AddVert(new Vector3(x,y),c,Vector2.zero);
                mesh.AddVert(new Vector3(x,y+height),c,Vector2.up);
                mesh.AddVert(new Vector3(x+width,y+height),c,Vector2.one);
                mesh.AddVert(new Vector3(x+width,y),c,Vector2.right);
                mesh.AddTriangle(i,i+1,i+2);
                mesh.AddTriangle(i,i+2,i+3);
            }
            void Gem(float x,float y,int size,Color32 c)
            {
                for (int j=1-size;j<size;j++)
                {
                    int a = size-Mathf.Abs(j);
                    Bar(x-a,y+2*j-1,2*a,2,c);
                }
            }
            if (style==Style.Door)
            {
                Gem(w/2,h/2,13,ink);
                Gem(w/2,h/2,10,gold);
                Gem(w/2,h/2,7,red);
                Gem(w/2,h/2,3,light);
                return;
            }
            if (style==Style.Alert)
            {
                Bar(0,0,w,h,ink);
                Bar(3,3,(w-6)*level,h-6,level>.72f ? red : gold);
                Gem(w/2,h+16,10,ink);
                Bar(w/2-2,h+15,4,10,light);
                Bar(w/2-2,h+9,4,4,light);
                return;
            }
            if (style==Style.Objective)
            {
                Bar(0,0,w-6,h,ink);
                Bar(w-6,5,6,h-10,ink);
                Bar(0,0,3,h,gold);
                Gem(26,h/2,10,gold);
                Gem(26,h/2,7,red);
                Gem(26,h/2,3,light);
                Bar(48,h-33,w-72,1,new Color32(165,116,91,150));
                return;
            }
            // Feather the ends without covering the trees behind the subtitle.
            for (int j=0;j<48;j++)
            {
                float opacity = Mathf.SmoothStep(0,1,Mathf.Min(j,47-j)/13f);
                ink.a = (byte)(opacity*216);
                Bar(j*w/48,0,w/48,h,ink);
            }
            float line = style==Style.Chapter ? 12 : h-19;
            float gap = style==Style.Chapter ? 15 : 82;
            for (int side=-1;side<=1;side+=2)
            {
                float x = w/2+side*gap;
                Bar(side<0 ? 60 : x,line,w/2-gap-60,1,gold);
                Gem(x,line,4,gold);
                Gem(side<0 ? 60 : w-60,line,3,gold);
            }
            if (style==Style.Chapter) Gem(w/2,line,6,red);
        }
    }
}
