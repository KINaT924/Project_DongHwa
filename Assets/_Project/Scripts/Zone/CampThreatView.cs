using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace DongHwa.Zone
{
    // World-space marks share the exact locked aim and endpoints used by
    // collision. The drawn bow pivots around the grip, the arrow around its tip.
    sealed class CampThreatView : IDisposable
    {
        readonly Transform root;
        readonly List<Sprite> owned = new();
        readonly List<SpriteRenderer> layers = new();
        readonly SpriteRenderer ring, pulse, upper, lower, bow, bolt, lane, glow, quiver;
        static readonly Color32 Ink = new(27,16,35,255), Ochre = new(159,73,42,255),
            Gold = new(251,169,70,255), Fire = new(240,66,28,255),
            Frost = new(124,238,208,255), Ivory = new(255,245,199,255);

        public CampThreatView(Transform parent,PackRole role,Sprite pixel)
        {
            root=parent;
            if (role==PackRole.Elite)
            {
                Sprite mark = Sigil();
                ring=Layer("Landing radius",mark,-5894);
                pulse=Layer("Landing countdown",mark,-5893);
                return;
            }
            bow=Layer("Antler bow",Bow(),1);
            upper=Layer("Upper string",pixel,1);
            lower=Layer("Lower string",pixel,1);
            quiver=Layer("Fletching",Quiver(),1);
            bolt=Layer("Broadhead",Arrow(),1);
            lane=Layer("Arrow path",pixel,-5895);
            glow=Layer("Arrow timing",pixel,-5894);
        }

        SpriteRenderer Layer(string name,Sprite sprite,int order)
        {
            var r=new GameObject(name).AddComponent<SpriteRenderer>();
            r.transform.SetParent(root,false);
            r.sortingOrder=order;
            r.sprite=sprite;
            r.enabled=false;
            layers.Add(r);
            return r;
        }

        Sprite Paint(int w,int h,Vector2 pivot,float ppu,Func<int,int,Color32> paint)
        {
            var texture = new Texture2D(w,h,TextureFormat.RGBA32,false)
                {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            var texels = new Color32[w*h];
            for(int y=0;y<h;y++) for(int x=0;x<w;x++) texels[y*w+x]=paint(x,y);
            texture.SetPixels32(texels);
            texture.Apply(false,true);
            var sprite=Sprite.Create(texture,new Rect(0,0,w,h),pivot,ppu,0,SpriteMeshType.FullRect);
            owned.Add(sprite);
            return sprite;
        }

        Sprite Sigil() => Paint(96,96,Vector2.one*.5f,48,(x,y)=>
        {
            float dx=Abs(x-47.5f), dy=Abs(y-47.5f);
            float r=Sqrt(dx*dx+dy*dy);
            if (r>48) return default;
            if (r>46) return new Color32(77,6,28,245);
            if (r>44) return Gold;
            float tooth=Min(dx,dy);
            if (r>32 && tooth<(r-32)*.52f) return r>39 ? Ivory : Fire;
            if (r>41) return Fire;
            if (r>37 && r<39 && ((int)(Atan2(dy,dx)*18f)%2==0)) return Fire;
            if (Abs(dx-dy)<1.35f && r<11) return Ivory;
            return new Color32(206,20,33,77);
        });

        Sprite Bow() => Paint(28,64,new Vector2(18.5f/28,.5f),32,(x,y)=>
        {
            float t=Abs(y-31.5f);
            int curve = RoundToInt(18-t*t*.015f+Max(0,t-26)*1.9f);
            int d=x-curve;
            if (Abs(d)>3)
            {
                if (t>8 && t<17 && d>=4 && d<=RoundToInt((17-t)*.77f+4)) return t>15 ? Ivory : Ochre;
                return default;
            }
            if (Abs(d)==3) return Ink;
            if (t<5) return d==0 ? new Color32(80,49,40,255) : Ink;
            if (t<7 || (t>17 && t<20) || t>28) return d>0 ? Ivory : Gold;
            return d==2 ? Frost : d>0 ? Gold : Ochre;
        });

        Sprite Quiver() => Paint(20,35,Vector2.one*.5f,32,(x,y)=>
        {
            if (y<19)
            {
                if (x<3 || x>16) return default;
                if (x==3 || x==16) return Ink;
                if (y==17 || y==3) return Gold;
                return x<12 ? Ochre : Ink;
            }
            int offset = x%7-3;
            if (y>32-Abs(x/7-1)*3) return default;
            if (offset==0) return Ivory;
            if (y>23 && y>26-Abs(offset) && Abs(offset)<3) return offset>0 ? Frost : Gold;
            return default;
        });

        Sprite Arrow() => Paint(40,11,new Vector2(1,.5f),32,(x,y)=>
        {
            int v=Abs(y-5);
            if (x>=29 && 2*v<=39-x) return (v==0 || y>5) ? Ivory : Gold;
            if (x<=9 && v<=3 && x>=3-v && x<=9-v) return v==0 ? Ivory : Fire;
            if (v>1) return default;
            return v==0 ? Gold : Ink;
        });

        // The renderers are children of the jumping actor for lifetime
        // management. Restore their world anchor immediately after each step.
        public void AnchorLanding(Vector2 point) => ring.transform.position=pulse.transform.position=point;

        public void MarkLanding(float radius,bool warning,bool airborne,float charge,float flight)
        {
            ring.enabled = pulse.enabled = warning || airborne;
            if (!ring.enabled) return;
            ring.transform.localScale=Vector3.one*radius;
            float phase=airborne ? .72f+.28f*flight : .72f*charge;
            pulse.transform.localScale=Vector3.one*radius*Lerp(.15f,1,phase);
            pulse.color=new Color(1,.85f,.56f,.55f+.4f*phase);
        }

        static void Line(SpriteRenderer r,Vector2 from,Vector2 to,float width,Color color,int order)
        {
            r.enabled=true;
            r.transform.position=(from+to)*.5f;
            var d=to-from;
            if (d.sqrMagnitude>.0001f) r.transform.right=d;
            r.transform.localScale=new Vector3(d.magnitude,width,1);
            r.sortingOrder=order;
            r.color=color;
        }

        public void AimBow(SpriteRenderer body,Vector2 heading,bool aiming,bool fired,float draw,float length,Vector2 flight,bool integrated)
        {
            Vector2 origin=root.position;
            float side=heading.x<0 ? -1 : 1;
            int z=body.sortingOrder;
            Vector2 grip=(Vector2)body.transform.position + new Vector2(heading.x*.61f,.77f+heading.y*.36f);
            Vector2 nock=grip-heading*(.17f + .66f*draw);
            Vector2 along=Vector2.Perpendicular(heading);
            int front=heading.y>.65f ? z-4 : z+1;
            bow.enabled=quiver.enabled=!integrated;
            bow.transform.position=grip;
            bow.transform.right=heading;
            bow.sortingOrder=front+1;
            quiver.sortingOrder=heading.y>.65f ? z+1 : z-1;
            quiver.transform.position=(Vector2)body.transform.position+new Vector2(-side*.39f,1.02f);
            quiver.transform.rotation=Quaternion.Euler(0,0,side*26);
            Line(upper,grip+along*.97f-heading*.13f,nock,.025f,Ivory,front);
            Line(lower,grip-along*.97f-heading*.13f,nock,.025f,Ivory,front);
            if(integrated) upper.enabled=lower.enabled=false;
            bolt.enabled=aiming && !integrated || fired;
            lane.enabled=glow.enabled=aiming;
            if (!aiming && !fired) return;
            bolt.transform.right=heading;
            bolt.sortingOrder=fired ? 1220 : front+2;
            if (fired)
            {
                bolt.transform.position=flight+Vector2.up*.53f;
                return;
            }
            bolt.transform.position=nock+heading*1.14f;
            Line(lane,origin,origin+heading*length,.58f,new Color(.91f,.15f,.06f,.18f+draw*.14f),-5895);
            float tension=Clamp01(draw/.80f);
            Line(glow,origin,origin+heading*length*tension,.047f+.056f*draw,Color.Lerp(Fire,Ivory,tension),-5894);
        }

        public void Hide()
        {
            foreach (var layer in layers) if (layer) layer.enabled=false;
        }

        public void Dispose()
        {
            foreach (var sprite in owned)
            {
                UnityEngine.Object.Destroy(sprite.texture);
                UnityEngine.Object.Destroy(sprite);
            }
        }
    }
}
