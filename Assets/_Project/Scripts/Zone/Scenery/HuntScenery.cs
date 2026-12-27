using UnityEngine;

namespace DongHwa.Zone
{
    public sealed partial class CampScenery
    {
        Sprite[] signs;
        SpriteRenderer target, warningLight;
        SpriteRenderer[] jaws;
        Color Canopy => !field.Woods || field.Royal ? new Color(.58f,.73f,1,.075f) :
            field.Region switch
            {
                Woodland.Verge=>new Color(.7f,1,.84f,.081f),
                Woodland.HuntingGround=>new Color(1,.61f,.29f,.068f),
                _=>new Color(1,.16f,.35f,.094f)
            };

        void DressGround(SpriteRenderer ground)
        {
            ground.color=field.Region switch
            {
                Woodland.Verge=>new Color(.86f,1,.91f),
                Woodland.HuntingGround=>new Color(1,.9f,.78f),
                _=>new Color(1,.86f,.95f)
            };
            PlantBorders();
            if(field.Site==ForestSite.Churchyard)ground.color=new Color(.88f,.94f,1);
            if(field.Site==ForestSite.Cottage)ground.color=new Color(1,.99f,.97f);
            var tex=Resources.Load<Texture2D>("HuntSigns");
            signs=new Sprite[9];
            for(int i=0;i<9;i++)
            {
                int unit=tex.width/3;
                var cell=new Rect((i%3)*unit+1,(2-i/3)*unit+1,unit-2,unit-2);
                var pivot=new Vector2(i==2?.31f:.5f,i==3||i==4?.5f:.09f);
                signs[i]=Sprite.Create(tex,cell,pivot,unit,0,SpriteMeshType.FullRect);
                cuts.Add(signs[i]);
            }
            ScatterBeds();
            jaws=new SpriteRenderer[field.Snares.Length];
            for(int i=0;i<jaws.Length;i++)
                jaws[i]=Place("Steel trap",signs[3],field.Snares[i],-10600,1.72f,1.44f);
            if(field.Objective==null)return;
            bool den=field.Objective.Kind==CampKind.Den;
            Vector2 p=field.Objective.Center;
            target=Place(den?"Root den":"Hunt standard",signs[den?0:2],p,-9800,den?2.64f:2.35f,den?2.28f:2.8f);
            warningLight=Place("Blood ward",glow,p,-11000,1.42f,.58f);
        }

        // Small props beyond the lintel suggest the next ground. They are
        // scenery, not interaction icons, and none identify the crown path.
        internal void DressExits(TrialMap map,TrialMap.Node room)
        {
            if(signs==null)return;
            for(int i=0;i<4;i++)
            {
                int id=room.Doors[i];
                if(id<0 || id==map.Boss)continue;
                var next=map.Rooms[id];
                int motif=next.FinalApproach ? 8 : next.Kind switch
                {
                    RoomKind.Shrine or RoomKind.Cache or RoomKind.Shop=>6,
                    RoomKind.Armor or RoomKind.Elite or RoomKind.Patrol=>7,
                    RoomKind.Rally or RoomKind.Camp=>5,
                    _=>6+(int)next.Region
                };
                var at=field.Exits[i];
                for(int side=-1;side<=1;side+=2)
                {
                    var offset=i%2==0?new Vector2(1.43f*side,-.04f):
                        new Vector2(i==1?-.38f:.38f,side*1.16f);
                    var bush=Place("Verge",signs[motif],at+offset,-11300,1.25f,.96f);
                    bush.flipX=side<0;
                    bush.color=new Color(.84f,.81f,.91f,.89f);
                }
            }
        }

        void DrawHunt(Vector2 player)
        {
            StirBranches();
            for(int i=0;i<jaws.Length;i++)
            {
                bool spent=(field.Sprung&(1<<i))!=0;
                jaws[i].sprite=signs[spent?4:3];
                jaws[i].color=spent?new Color(.49f,.39f,.39f,.79f):Color.white;
            }
            if(!target)return;
            var prop=field.Objective;
            bool den=prop.Kind==CampKind.Den;
            bool active=field.Nesting || field.Rallying;
            if(!active)
            {
                target.sprite=signs[den?1:5];
                target.transform.localScale=new Vector3(2,.97f,1);
                target.color=new Color(.69f,.67f,.69f,.85f);
            }
            else
            {
                target.color=Covering(prop.Center,player)?new Color(1,1,1,.55f):Color.white;
                if(!den) target.transform.localRotation=Quaternion.Euler(0,0,Mathf.Sin(elapsed*3.1f)*2.3f);
            }
            warningLight.enabled=active;
            warningLight.color=new Color(1,.13f,.045f,.55f+(field.Flashes?.1f*Mathf.Sin(elapsed*3):0));
        }

        static bool Covering(Vector2 point,Vector2 player) =>
            Mathf.Abs(player.x-point.x)<1.1f && player.y>point.y && player.y<point.y+2;
    }
}
