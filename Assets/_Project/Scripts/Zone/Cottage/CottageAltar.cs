using UnityEngine;
using static DongHwa.Zone.CottageEffects;

namespace DongHwa.Zone
{
    // Only animate the scene's furniture. Artwork, base poses and tint belong to the scene.
    sealed class CottageAltar : System.IDisposable
    {
        readonly SpriteRenderer table, eyes, notice, shadow;
        readonly SpriteRenderer[] candles, steel, lights=new SpriteRenderer[2];
        readonly Color[] tones=new Color[6];
        readonly Vector3[] scales=new Vector3[3], origins=new Vector3[3];
        readonly CottageEffects fx;
        readonly GameObject root;

        public CottageAltar(CottageFurniture furniture,Sprite pixel)
        {
            table=furniture.GetComponent<SpriteRenderer>();
            candles=furniture.candles;
            steel=furniture.offerings;
            tones[0]=table.color;
            root=new GameObject("Altar effects");
            root.transform.SetParent(furniture.transform.parent,false);
            fx=new CottageEffects(root.transform,pixel);
            shadow=fx.Make("Altar shadow",fx.Halo,-680);
            for(int i=0;i<2;i++)
            {
                lights[i]=fx.Make("Candlelight",fx.Halo,-480);
                tones[i+1]=candles[i].color;
            }
            for(int i=0;i<3;i++)
            {
                scales[i]=steel[i].transform.localScale;
                origins[i]=steel[i].transform.localPosition;
                tones[i+3]=steel[i].color;
            }
            eyes=fx.Make("Closed eyes",furniture.closedEyes,2000);
            notice=fx.Make("Discovery",furniture.discovery,2000);
        }

        public void Draw(Vector2 feet,Vector2 focus,float size,float waking,float binding,int selection)
        {
            fx.Clear();
            fx.Frame(focus,size,Mathf.InverseLerp(5.625f,2,size));
            Vector2 center=table.transform.position;
            float alpha=1-Mathf.SmoothStep(0,1,(binding-.2f)/.7f);
            var fade=new Color(1,1,1,alpha);
            Paint(shadow,center-Vector2.up*.95f,new Vector2(7.4f,1.7f),Tint(Color.black,alpha));
            table.color=tones[0]*fade;
            for(int i=0;i<2;i++)
            {
                candles[i].color=tones[i+1]*fade;
                Vector2 at=candles[i].transform.position;
                Paint(lights[i],at+Vector2.up*.24f,Vector2.one*(1.65f+.12f*Mathf.Sin(Time.time*8+i)),
                    new Color(1,.51f,.09f,.62f*alpha));
            }
            for(int i=0;i<3;i++)
            {
                var item=steel[i];
                bool chosen=i==selection;
                item.transform.localPosition=origins[i]+Vector3.up*(.046f*Mathf.Sin(Time.time*2+i));
                item.transform.localScale=scales[i]*(chosen?1.34f/1.14f:1);
                item.color=tones[i+3]*fade*(selection<0 || chosen?Color.white:Color.gray);
                if(chosen && binding<0)fx.Glow(item.transform.position,2,2,new Color(1,.7f,.27f,.9f));
            }
            eyes.enabled=notice.enabled=false;
            if(waking>=0 && waking<1.4f)
                Paint(eyes,feet+Vector2.up*(91f/64),Vector2.one,Color.white);
            if(waking>=2.65f)
            {
                float pop=Mathf.Clamp01((waking-2.65f)*7);
                Paint(notice,feet+Vector2.up*(2.45f+.15f*Mathf.Sin(pop*Mathf.PI)),Vector2.one*pop,Color.white);
            }
            if(binding>=0)fx.Weave(feet,binding);
            else if(selection<0 && (waking<0 || waking>=2.65f))
                fx.Shine(center+new Vector2(.23f,.67f),.35f+.22f*Mathf.Sin(Time.time*3));
        }

        public void Dispose()
        {
            fx.Dispose();
            if(table)Object.Destroy(table.gameObject);
            if(root)Object.Destroy(root);
        }
    }
}
