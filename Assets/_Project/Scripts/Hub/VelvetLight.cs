using UnityEngine;
using UnityEngine.UI;

namespace DongHwa.Hub
{
    // Animate only the two candle pools and a few ash flecks clear of the cards.
    sealed class VelvetLight : MaskableGraphic
    {
        float clock;
        internal static void Attach(RectTransform parent)
        {
            var glow = new GameObject("Candle pools",typeof(RectTransform),typeof(CanvasRenderer)).AddComponent<VelvetLight>();
            glow.raycastTarget=false;
            glow.useLegacyMeshGeneration=false;
            var r=glow.rectTransform;
            r.SetParent(parent,false);
            r.sizeDelta=parent.sizeDelta;
        }
        void Update()
        {
            if(Time.unscaledTime-clock<1f/18) return;
            clock=Time.unscaledTime;
            SetVerticesDirty();
        }
        void Pool(VertexHelper mesh,Vector2 centre,float radius,Color tint)
        {
            var k=mesh.currentVertCount;
            mesh.AddVert(centre,tint,Vector2.zero);
            tint.a=0;
            for(int i=0;i<20;i++)
            {
                float angle=i*Mathf.PI*.1f;
                mesh.AddVert(centre+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius,tint,Vector2.zero);
            }
            for(int i=0;i<20;i++)mesh.AddTriangle(k,k+i+1,k+1+(i+1)%20);
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            for(int side=-1;side<2;side+=2)
            {
                float t=clock+side*4.39f;
                float flame=.52f+.24f*Mathf.Sin(t*5)+.16f*Mathf.Cos(t*13)+.08f*Mathf.Sin(t*17);
                var centre=side<0?new Vector2(-548,274):new Vector2(536,298);
                Pool(mesh,centre,88+23*flame,new Color(1,.46f,.08f,.09f+.17f*flame));
                for(int i=0;i<11;i++)
                {
                    float age=Mathf.Repeat(clock*.153f+i*.379f+side*.1f,1);
                    float x=side*(501+Mathf.Repeat(i*47,98)+Mathf.Sin(t+i)*6);
                    float y=-193+Mathf.Repeat(i*53,237)+age*155;
                    Pool(mesh,new Vector2(Mathf.Round(x),Mathf.Round(y)),i%3==0?3:2,new Color(1,.73f,.36f,.84f*Mathf.Sin(age*Mathf.PI)));
                }
            }
        }
    }
}
