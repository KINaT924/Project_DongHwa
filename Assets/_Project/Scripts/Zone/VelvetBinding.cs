using UnityEngine;
using UnityEngine.UI;
using static DongHwa.Zone.CampUI;

namespace DongHwa.Zone
{
    // Keep the metalwork and roses square as a page changes height.
    sealed class VelvetBinding : RawImage
    {
        public static VelvetBinding Fit(RectTransform parent,float inset=0)
        {
            var field=Node(parent,"Bookcloth",0,0,-inset*2,-inset*2);
            field.anchorMin=Vector2.zero;
            field.anchorMax=Vector2.one;
            var cloth=field.gameObject.AddComponent<VelvetBinding>();
            cloth.raycastTarget=false;
            cloth.texture=Resources.Load<Texture2D>("VelvetBinding");
            field.SetAsFirstSibling();
            return cloth;
        }

        static float Edge(int index,float lo,float hi,float cut) =>
            index switch {0=>lo,1=>lo+cut,2=>hi-cut,_=>hi};

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r=GetPixelAdjustedRect();
            float cut=Mathf.Min(55,Mathf.Min(r.width,r.height)*.27f);
            for(int y=0;y<4;y++)
            for(int x=0;x<4;x++)
            {
                mesh.AddVert(new Vector2(Edge(x,r.xMin,r.xMax,cut),Edge(y,r.yMin,r.yMax,cut)),
                    color,new Vector2(Edge(x,0,1,.19f),Edge(y,0,1,.19f)));
                if(x==0||y==0) continue;
                int end=y*4+x;
                mesh.AddTriangle(end-5,end-1,end);
                mesh.AddTriangle(end,end-4,end-5);
            }
        }
    }

    static class VelvetInk
    {
        public const string Pins="VelvetPins";
        public const string Fangs="VelvetFangs", Seals="VelvetSeals", Blades="VelvetBlades", Arts="VelvetArts", Goods="VelvetGoods", Relics="VelvetRelics";
        public static Rect Cell(int index,int columns,int rows)
        {
            return new Rect(index%columns/(float)columns,1-(index/columns+1)/(float)rows,1f/columns,1f/rows);
        }

        public static RawImage Print(Transform parent,string asset,int index,float x,float y,float size)
        {
            var art=Node(parent,asset,x,y,size,size).gameObject.AddComponent<RawImage>();
            Stamp(art,asset,index);
            art.raycastTarget=false;
            return art;
        }

        public static void Stamp(RawImage art,string asset,int index)
        {
            if(!art.texture || art.texture.name!=asset)art.texture=Resources.Load<Texture2D>(asset);
            art.uvRect=asset switch {
                Seals or Goods=>Cell(index,2,2),
                Relics=>Cell(index,4,4),
                Blades or Fangs=>Cell(index,3,1),
                _=>Cell(index,3,3)
            };
        }

        public static void Rule(Transform parent,float y,float gap,float length)
        {
            for(int side=-1;side<=1;side+=2)
            {
                Box(parent,"Thread",side*(gap+length/2),y,length,1,Tin);
                Box(parent,"Rivet",side*gap,y,5,5,Gold).rectTransform.localRotation=Quaternion.Euler(0,0,45);
            }
        }
    }
}
