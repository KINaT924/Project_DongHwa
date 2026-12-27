using DongHwa.Common;
using UnityEngine;
using static DongHwa.Zone.RunHudArt;

namespace DongHwa.Zone
{
    public partial class ZoneRun
    {
        public Vector2? BurrowSpot { get; private set; }
        public string TrackHint { get; private set; }
        WolfTracks tracks;

        void LayTracks(TrialMap.Node room)
        {
            TrackHint=null;
            BurrowSpot=null;
            tracks?.Hide();
            if(room.ScentDoor<0 && room.BurrowExit<0) return;
            tracks ??= new WolfTracks(transform);
            Vector2 target;
            if(room.ScentDoor>=0)
                target=Openings[room.ScentDoor]-(Vector2)TrialMap.Axis[room.ScentDoor]*2.3f;
            else
            {
                // Keep the cache off the exits, the trader and the bargain prompt.
                float sign=(room.Variant&4)==0 ? 1:-1;
                target=FindBurrow(Camp,sign,OmenPosition);
                BurrowSpot=target;
            }
            tracks.Lay(WalkableDrop(target),room.BurrowExit>=0);
        }

        internal static Vector2 FindBurrow(CampField field,float sign,Vector2? bargain)
        {
            // The same clearing remains accessible even when the box is still intact.
            for(int pass=0;pass<2;pass++)
            for(int i=0;i<80;i++)
            {
                var p=new Vector2(sign*(5.1f+i%8*.76f),-3.8f+i/8*.82f);
                if(!field.Stand(p,pass==0?1.17f:.55f)) continue;
                if(bargain.HasValue && (p-bargain.Value).sqrMagnitude<21)continue;
                if(field.GrowthBox!=null && (p-field.GrowthBox.Center).sqrMagnitude<10)continue;
                return p;
            }
            return Vector2.zero;
        }

        bool SearchTracks()
        {
            TrackHint=null;
            if(!Open || InspectingLoot || OmenHint!=null || tracks==null) return false;
            var room=Map.Rooms[RoomIndex];
            if(BurrowSpot is not Vector2 spot || ((Vector2)player.transform.position-spot).sqrMagnitude>4)
                return false;
            if(room.BurrowFound) return false;
            TrackHint=$"[{VisitKey(player.UsingGamepad)}]  붉은 천에 묶인 뿌리를 걷어낸다";
            var input=controls["Visit"];
            if(Time.time<travelAfter || !input.WasPressedThisFrame() ||
                input.activeControl is UnityEngine.InputSystem.Controls.KeyControl k && k.keyCode!=UnityEngine.InputSystem.Key.F)
                return false;
            TrackHint=null;
            room.BurrowFound=true;
            if(Rewards.ReserveRelic(700+RoomIndex,player.Relics,true) is RelicId gift)
                PlaceDrop(spot,gift,default,Relics.Grade(gift));
            else PlaceDrop(spot,null,RSkillKind.Ring,LootGrade.Unique);
            GameSound.Play("Deal",.5f,.85f);
            travelAfter=Time.time+.45f;
            pickupHint="붉은 천 아래에 유품이 묻혀 있었다";
            pickupHintUntil=Time.time+2.4f;
            return true;
        }
    }

    // Torn red wool marks a path without drawing a route across the ground.
    internal sealed class WolfTracks
    {
        readonly Transform root;
        readonly SpriteRenderer post,hollow;
        readonly RunHudArt rag,den;
        bool cache;
        public WolfTracks(Transform parent)
        {
            root=new GameObject("Hunter's trail").transform;
            root.SetParent(parent,false);
            root.position=Vector3.zero;
            rag=new RunHudArt(root,"Wool",32,40);
            den=new RunHudArt(root,"Roots",52,30);
            foreach(var sprite in new[]{rag,den}) sprite.Image.enabled=false;
            for(int i=0;i<10;i++)
            {
                int x=9+i/3;
                rag.Fill(x-3,3*i,6,5,Ink);
                rag.Fill(x-2,3*i,3,4,Copper);
                rag.Pixel(x-2,3*i+1,Gold);
            }
            for(int i=0;i<19;i++)
            {
                int y=27+Mathf.RoundToInt(2.6f*Mathf.Sin(i*.29f));
                rag.Fill(11+i,y-4,1,10,Enamel);
                rag.Fill(11+i,y-2,1,6,Ruby);
                rag.Pixel(11+i,y+3,new Color32(255,117,84,255));
                if(i%5<3)rag.Fill(11+i,y-5,1,2,Ruby);
            }
            rag.Gem(12,27,4,Enamel);
            rag.Gem(12,27,2,Ivory);
            rag.Apply();
            for(int i=-24;i<=24;i++)
            {
                int height=21-i*i/28;
                den.Fill(25+i,1,1,height,Ink);
                den.Fill(25+i,height-3,1,4,Copper);
                den.Fill(25+i,height,1,1,Gold);
                if(i%5==0) den.Fill(25+i,height-6,2,7,Enamel);
            }
            for(int i=0;i<4;i++)den.Fill(16+i*2,2+i*3,20-4*i,1,Copper);
            for(int i=0;i<8;i++)
            {
                int x=4+i*6;
                int y=21-(x-25)*(x-25)/28;
                for(int j=0;j<9;j++)
                {
                    int edge=x+(i%2==0?1:-1)*(j/3);
                    den.Fill(edge,y-j+3,3,1,Enamel);
                    den.Pixel(edge,y-j+3,j<5?Gold:Copper);
                }
            }
            den.Apply();
            SpriteRenderer Place(RunHudArt art,int order)
            {
                var sr=new GameObject(art.Image.sprite.name).AddComponent<SpriteRenderer>();
                sr.transform.SetParent(root,false);
                sr.sprite=art.Image.sprite;
                sr.transform.localScale=Vector3.one*(100f/30);
                sr.sortingOrder=order;
                return sr;
            }
            post=Place(rag,-8020);
            hollow=Place(den,-8100);
        }
        public void Hide()=>root.gameObject.SetActive(false);
        public void Lay(Vector2 target,bool end)
        {
            cache=end;
            root.gameObject.SetActive(false);
            post.transform.position=target+new Vector2(end?-.6f:0,.6f);
            hollow.transform.position=target+Vector2.up*.18f;
        }
        public void Draw(bool visible,bool found)
        {
            root.gameObject.SetActive(visible);
            if(!visible)return;
            hollow.enabled=cache;
            hollow.color=found ? new Color(.27f,.28f,.32f,.65f):new Color(.46f,.32f,.28f,.82f);
            post.transform.localRotation=Quaternion.Euler(0,0,4*Mathf.Sin(Time.time*3));
        }
        public void Dispose(){rag.Dispose();den.Dispose();}
    }
}
