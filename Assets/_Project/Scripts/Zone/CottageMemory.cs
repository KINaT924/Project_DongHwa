using UnityEngine;
using static DongHwa.Zone.CottageEffects;

namespace DongHwa.Zone
{
    // One continuous wide shot. Only the memory has a grandmother, girl and king.
    sealed class CottageMemory : System.IDisposable
    {
        public const float Leap = 2.65f, Strike = 3.16f, Release = 4.62f, Impact = 5.18f, End = 5.53f;
        static readonly Color Shadow = new Color32(15, 8, 24, 255);
        static readonly Color Moon = new Color32(124, 209, 230, 255);
        readonly Sprite[] poses = new Sprite[24];
        readonly PackArt pack;
        readonly CottageEffects effects;
        readonly SpriteRenderer girl, king, grandmother, spear, sword, groundShadow, girlShadow;

        public CottageMemory(CottageEffects fx, PackArt pack, Sprite feet)
        {
            effects = fx;
            this.pack = pack;
            var sheet = Resources.Load<Texture2D>("CottageMemory");
            for (int i=0;i<poses.Length;i++)
            {
                var pivot = i>=9 && i<=11 ? Vector2.one*.5f : new Vector2(.5f,12f/96);
                poses[i] = Sprite.Create(sheet,new Rect(i%12*96,i<12?96:0,96,96),pivot,32,0,SpriteMeshType.FullRect);
            }
            girl = fx.Make("Silver-haired girl", poses[0], 300);
            king = fx.Make("Wolf King",pack.Frame(PackRank.King,0,Vector2.up),310);
            grandmother = fx.Make("Grandmother",poses[9],275);
            spear = fx.Make("King spear",poses[10],320);
            sword = fx.Make("Lost sword",poses[11],325);
            girlShadow = fx.Make("Girl shadow",feet,50);
            groundShadow = fx.Make("King shadow",feet,50);
        }

        public Sprite Drawing(int frame) => poses[12+frame];
        static float Ease(float a,float b,float t) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));

        public void Play(float t, Vector2 hilt)
        {
            float approach = Ease(.18f,2.28f,t);
            float retreat = Ease(.77f,1.94f,t);
            float leap = Ease(Leap,Strike,t);
            float lift = Ease(Strike+.19f,4.32f,t);
            float swing = Ease(4.38f,Impact,t);
            float fall = Mathf.InverseLerp(Release,Impact,t);
            float dark = Ease(Leap+.13f,Strike-.02f,t);
            float hit = Mathf.Max(0,1-Mathf.Abs(t-Strike)/.11f);
            float tremble = Mathf.Sin(t*43)*.027f*(1-leap);
            var shade = Color.Lerp(Color.white,Shadow,dark);
            var guard = new Vector2(4.22f+.66f*retreat+tremble,.02f+.25f*retreat);
            Vector2 paws = new Vector2(.08f,-4.56f)+new Vector2(.88f,1.23f)*approach+new Vector2(1.68f,.92f)*leap;
            Vector2 body = paws+Vector2.up*(.22f*Mathf.Sin(leap*Mathf.PI));
            Vector2 abdomen = guard+Vector2.up*.67f + new Vector2(-.23f,1.33f)*lift;
            Vector2 thrown = new Vector2(1.05f*fall,.26f*Mathf.Sin(fall*Mathf.PI)-3.84f*fall*fall);
            Vector2 feet = abdomen+thrown-Vector2.up*.67f;
            float angle = 18*lift-106*fall;
            // The rotation pivot follows the waist instead of pinning a dangling foot.
            Vector2 pivot = abdomen+thrown - (Vector2)(Quaternion.Euler(0,0,angle)*Vector3.up*.67f);
            int pose = t<1.88f ? (int)(t*6)%3 : t<2.2f ? 3 : t<Strike ? 4+(int)(t*7)%2 :
                t<Strike+.25f ? 6 : t<Release ? 7 : 8;
            Paint(grandmother,new Vector2(8.04f,1.96f),Vector2.one,
                Color.Lerp(new Color(.94f,.83f,.8f),new Color(.52f,.26f,.32f),dark));
            girl.sprite = poses[pose];
            Paint(girl,pivot,Vector2.one,shade,angle);
            Paint(girlShadow,new Vector2(feet.x,guard.y-3.4f*fall),
                new Vector2(.9f,.24f)/girlShadow.sprite.bounds.size.x,Tint(Color.white,1-.56f*lift));

            int f=t<.18f ? 0 : t<2.28f ? 4+(int)(t*8)%4 : t<Leap ? 3 :
                t<Strike-.12f ? 9 : t<3.65f ? 17 : t<Release ? 18 : 19;
            king.sprite=pack.Frame(PackRank.King,f,t<1.26f?Vector2.up:Vector2.one);
            Paint(king,body,Vector2.one,shade);
            Paint(groundShadow,paws,new Vector2(1.76f,.53f)/groundShadow.sprite.bounds.size.x,Color.white);

            // Drive the shaft through the silhouette, hold, then sweep down as she is thrown.
            Vector2 hand=body+new Vector2(.65f,1.16f+.62f*leap+.65f*lift-1.59f*swing);
            Vector2 point=Vector2.Lerp(hand+new Vector2(.29f,1.97f),abdomen,Ease(1.28f,Leap,t));
            point=Vector2.Lerp(point,hand+new Vector2(1.76f,-.3f),Ease(Release,Impact,t));
            Vector2 shaft=point-hand;
            float length=Mathf.Lerp(1.92f,shaft.magnitude+1.08f,Ease(Strike-.18f,Strike,t));
            Paint(spear,hand,new Vector2(length*32/43,1),shade,Mathf.Atan2(shaft.y,shaft.x)*Mathf.Rad2Deg);
            if(t>=Strike)
            {
                float drop=Mathf.InverseLerp(Strike,4.3f,t);
                Vector2 lost=Vector2.Lerp(guard+new Vector2(-.39f,.77f),hilt,drop);
                lost.y+=1.12f*Mathf.Sin(drop*Mathf.PI);
                Paint(sword,lost,Vector2.one,shade,Mathf.Lerp(217,353,drop));
            }
            effects.Glow(new Vector2(3.2f,.4f),21,14,Color.Lerp(Tint(Moon,.32f),new Color(1,.25f,.12f,1),dark));
            effects.Wash(Moon,.052f*(1-dark)+.8f*(1-Ease(0,.35f,t)));
            if(hit>0) effects.Wash(new Color(1,.51f,.35f),hit*.27f);
            if(t>=Impact) effects.Wash(Shadow,Ease(Impact,Impact+.09f,t));
        }

        public void Hide()
        {
            girl.enabled=king.enabled=grandmother.enabled=spear.enabled=sword.enabled=false;
            groundShadow.enabled=girlShadow.enabled=false;
        }

        public void Dispose()
        {
            foreach(var sprite in poses) Object.Destroy(sprite);
        }
    }
}
