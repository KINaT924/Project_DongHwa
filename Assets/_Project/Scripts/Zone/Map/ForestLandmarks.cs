using System.Collections.Generic;
using UnityEngine;

namespace DongHwa.Zone
{
    public enum ForestSite { None, Forge, Cottage, Abattoir, Churchyard }

    public sealed partial class CampField
    {
        public ForestSite Site {get;private set;}
        public Vector2 SitePoint {get;private set;}
        public int Smith => Region==Woodland.Heart ? 1 : 0;
        internal bool SilentSite;
        internal int SiteDecision;
        internal string Painting=>Site switch
        {
            ForestSite.Cottage=>"BrambleOrchard",
            ForestSite.Abattoir=>"BrambleTannery",
            ForestSite.Churchyard=>"BrambleBelfry",
            _=>null
        };

        // Preserve the original loot position and all four door lanes. Move
        // the footprint to the opposite bank from the chest before pathfinding.
        void SetLandmark(ForestSite site)
        {
            Site=site;
            if(site==ForestSite.None)return;
            int sign=GrowthBox!=null && GrowthBox.Center.x>0 ? -1 : 1;
            float x=sign*(site==ForestSite.Forge?7.65f:6.1f);
            float y=site==ForestSite.Forge?4f:3.55f;
            float width=site switch {ForestSite.Forge=>3.35f,ForestSite.Churchyard=>3.92f,ForestSite.Abattoir=>5.65f,_=>5.32f};
            var list=new List<CampProp>(props);
            list.RemoveAll(p=>p!=GrowthBox && Mathf.Abs(p.Center.x-x)<(p.Size.x+width)*.5f+1.35f &&
                p.Center.y+p.Size.y*.5f>y-3.1f);
            list.Add(new CampProp(CampKind.Landmark,x,y,width,1.5f));
            SitePoint=new Vector2(x,y-1.55f);
            props=list.ToArray();
        }
    }

    public sealed partial class CampScenery
    {
        SpriteRenderer siteGlow;
        SpriteRenderer[] motes;
        Color siteLight;
        SpriteRenderer BuildLandmark(CampProp prop,int order)
        {
            Sprite frame;
            if(field.Site==ForestSite.Forge)
                frame=YardCut("VesperSites",0,0,627,584,.11f);
            else frame=HouseFace();
            float scale=prop.Size.x*1.19f/frame.bounds.size.x;
            var sr=Place(field.Site.ToString(),frame,prop.Center,order,scale,scale);
            var shadow=Place("Soot",glow,prop.Center,-12990,prop.Size.x*.78f,.95f);
            shadow.color=new Color(.035f,.015f,.028f,.84f);
            siteLight=field.Site switch
            {
                ForestSite.Churchyard=>new Color(.19f,.78f,1),
                ForestSite.Abattoir=>new Color(.94f,.19f,.12f),
                _=>new Color(1,.49f,.12f)
            };
            siteGlow=Place("Hearth",glow,field.SitePoint+Vector2.up*.55f,-10700,1.85f,.93f);
            motes=new SpriteRenderer[7];
            for(int i=0;i<motes.Length;i++)
            {
                float size=.084f+i%3*.022f;
                motes[i]=Place("Cinders",glow,field.SitePoint,order+1,size,size);
            }
            LightWindows(prop.Center,order+1);
            return sr;
        }

        void GlowLandmark()
        {
            if(!siteGlow)return;
            LightResponse();
            siteLight.a=field.SilentSite?.085f:.43f+(field.Flashes?.075f*Mathf.Sin(elapsed*5f):0);
            siteGlow.color=siteLight;
            for(int i=0;i<motes.Length;i++)
            {
                var mote=motes[i];
                if(field.SilentSite){ReleaseMote(mote,i);continue;}
                mote.enabled=true;
                float age=Mathf.Repeat(elapsed*(field.Site==ForestSite.Forge?.48f:.26f)+i*.618f,1);
                float wind=Mathf.Sin(i*3.7f+age*3.14f);
                float drift=(i%3-1)*.56f+wind*.37f;
                mote.transform.localPosition=field.SitePoint+new Vector2(drift,.25f+age*1.65f);
                var hue=Color.Lerp(siteLight,Color.white,i%2==0?.46f:.08f);
                hue.a=Mathf.Sin(age*Mathf.PI)*(field.Flashes?.87f:.48f);
                mote.color=hue;
            }
        }
    }
}
