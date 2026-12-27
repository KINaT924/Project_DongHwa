using UnityEngine;
using static UnityEngine.Mathf;

namespace DongHwa.Zone
{
    public sealed partial class CampScenery
    {
        SpriteRenderer[] panes;
        float answered=-1;
        float ResponseAge=>answered<0?10:elapsed-answered;

        void LightWindows(Vector2 anchor,int order)
        {
            if(field.Site==ForestSite.Forge)return;
            SpriteRenderer Pane(float x,float y,float width,float height)=>
                Place("Watchlight",glow,anchor+new Vector2(x,y),order,width,height);
            // Anchors relative to each facade's contact shadow.
            panes=field.Site switch
            {
                ForestSite.Cottage=>new[]{Pane(-1.23f,1.02f,.54f,.64f),Pane(1.61f,1.07f,.54f,.64f),Pane(.88f,3.3f,.35f,.44f)},
                ForestSite.Abattoir=>new[]{Pane(.27f,.87f,.89f,1.05f)},
                _=>new[]{Pane(-1.22f,1.08f,.44f,.53f),Pane(1.25f,1.08f,.44f,.53f)}
            };
        }

        void LightResponse()
        {
            // Returning to an already used site must not play the choice again.
            if(field.SiteDecision!=0 && answered<0)answered=elapsed;
            if(panes==null)return;
            for(int i=0;i<panes.Length;i++)
            {
                float t=elapsed+i*1.9f;
                float flicker=field.Flashes?.045f*Sin(t*14)+.031f*Cos(t*23):0;
                float fuel=field.SilentSite?1-SmoothStep(0,1,InverseLerp(.11f*i,.75f+.11f*i,ResponseAge)):1;
                float flare=field.SiteDecision==1 && ResponseAge<.86f?Sin(ResponseAge*PI/.86f):0;
                if(!field.Flashes)flare=0;
                var tint=field.Site==ForestSite.Abattoir?new Color(1,.21f,.04f):new Color(1,.53f,.16f);
                if(field.Site==ForestSite.Churchyard)tint=Color.Lerp(tint,siteLight,flare);
                tint.a=fuel*(.39f+flicker)+flare*.34f;
                panes[i].color=tint;
            }
        }

        void ReleaseMote(SpriteRenderer mote,int i)
        {
            float t=ResponseAge-.043f*i;
            bool bell=field.Site==ForestSite.Churchyard;
            bool furnace=field.Site==ForestSite.Abattoir;
            float life=bell?1.5f:furnace?.74f:1.05f;
            mote.enabled=t>=0 && t<life;
            if(!mote.enabled)return;
            float u=t/life;
            float sign=i%2==0?-1:1;
            float spread=(.65f+i*.34f)*sign;
            Vector2 p;
            if(field.SiteDecision==2)
                p=new Vector2(spread*(1-u)*.6f,.44f+1.56f*(1-u));
            else if(bell)
                p=new Vector2(spread*Sin(u*2.2f),2.7f+u*2.66f+Sin(u*4+i)*.32f);
            else if(furnace)
                p=new Vector2(.27f+spread*u,2.47f+u*(2.95f+i*.19f)-5.05f*u*u);
            else p=new Vector2(spread*(1-u)*.5f,.45f+2.07f*u);
            mote.transform.localPosition=field.SitePoint+p;
            var light=Color.Lerp(siteLight,Color.white,.38f);
            light.a=Sin(PI*u)*(field.Flashes?.94f:.5f);
            mote.color=light;
        }
    }
}
