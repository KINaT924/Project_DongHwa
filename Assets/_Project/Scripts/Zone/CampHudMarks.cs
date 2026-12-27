using UnityEngine;
using UnityEngine.UI;
using static DongHwa.Zone.CampUI;

namespace DongHwa.Zone
{
    sealed partial class CampHud
    {
        readonly Text[] key=new Text[5],moveName=new Text[5],warning=new Text[ZoneRules.MaxAlive];
        readonly RectTransform[] slots=new RectTransform[5],ready=new RectTransform[5],meters=new RectTransform[ZoneRules.MaxAlive],lifeFill=new RectTransform[ZoneRules.MaxAlive];
        readonly Image[] diamonds=new Image[3];
        readonly RectTransform[] marks=new RectTransform[ZoneRules.MaxAlive];
        readonly string[] letters=new string[5];
        readonly RawImage[] emblems=new RawImage[5];
        readonly Image[] chargeTicks=new Image[3];
        internal void RefreshControls() => lastPad=-1;
        bool lastForm;
        int lastPad=-1;
        float redraw;
        static void DrawAim(RunHudArt a)
        {
            for(int i=-1;i<=1;i+=2)
            {
                for(int j=4;j<9;j++)
                {
                    a.Gem(10+i*j,10,1,RunHudArt.Ink);
                    a.Gem(10,10+i*j,1,RunHudArt.Ink);
                }
                for(int j=4;j<9;j++)
                {
                    a.Pixel(10+i*j,10,RunHudArt.Ivory);
                    a.Pixel(10,10+i*j,RunHudArt.Ivory);
                }
            }
            a.Gem(10,10,2,RunHudArt.Ink);
            a.Gem(10,10,1,RunHudArt.Ivory);
            a.Apply();
        }
        void MakeActions(Transform parent)
        {
            for(int i=0;i<5;i++)
            {
                slots[i]=Node(parent,"Move "+i,0,0,126,60);
                var plate=Node(slots[i],"Move",0,0,126,55);
                Box(plate,"Inset",0,0,126,56,new Color32(6,11,15,159));
                Box(plate,"Binding",0,-27,126,1,Tin);
                emblems[i]=VelvetInk.Print(plate,VelvetInk.Arts,0,-40,0,38);
                key[i]=Label(plate,"",20,11,84,20,15,Gold);
                key[i].resizeTextForBestFit=true;
                key[i].resizeTextMinSize=11;
                key[i].resizeTextMaxSize=15;
                moveName[i]=Label(plate,"",20,-10,84,24,16,Paper);
                moveName[i].resizeTextForBestFit=true;
                moveName[i].resizeTextMinSize=13;
                moveName[i].resizeTextMaxSize=16;
                ready[i]=Bar(plate,"Ready",108,4,Gold);
                ready[i].anchoredPosition+=Vector2.down*24;
            }
            for(int i=0;i<3;i++)chargeTicks[i]=Box(slots[2],"Charge",37*(i-1),27,34,4,Gold);
            for(int i=0;i<3;i++)diamonds[i]=Box(slots[0],"Chain",i*13-13,30,5,5,Gold);
        }
        RSkillKind displayedR;
        void DrawActions(bool pad)
        {
            int mode=pad?1:0;
            bool hood=hero.Transformed;
            if(mode!=lastPad || lastForm!=hood || displayedR!=hero.RSkill)
            {
                lastPad=mode;lastForm=hood;displayedR=hero.RSkill;
                int column=0;
                for(int i=0;i<5;i++)
                {
                    bool include=arena.Woods ? i==1 || i==2 || i==3 && hood : i!=3 || hood;
                    slots[i].gameObject.SetActive(include);
                    if(!include)continue;
                    int art=i switch { 1=>hood?4:5, 2=>hood?(int)hero.RSkill:6, 3=>5, 4=>7, _=>6 };
                    if(i==0 && hood) VelvetInk.Stamp(emblems[i],VelvetInk.Blades,hero.BladeStyle);
                    else VelvetInk.Stamp(emblems[i],VelvetInk.Arts,art);
                    slots[i].anchoredPosition=Vector2.right*134*(column++-(arena.Woods ? (hood?1:.5f) : (hood?2:1.5f)));
                    letters[i]=config.Label(i,pad);
                }
            }
            for(int i=0;i<5;i++)
            {
                if(i==3 && !hood) continue;
                float wait=i switch {1=>hero.DefenseCooldown01,2=>hero.SkillCooldown01(0),3=>hero.RollCooldown01,_=>0};
                key[i].text=letters[i];
                moveName[i].text=i switch {
                    0=>hero.CounterReady?"반격":hood?hero.BladeName:"단검",
                    1=>hood?"패링":"후방 회피",
                    2=>hero.ChargeTier>0 ? hero.ChargeTier+"단 "+SkillGrowth.SkillName(hero.RSkill) : wait>0 ? hero.CampSkillSeconds.ToString("0.0")+"초" :
                        hero.CanLinkReap?"강화 베기":hood?SkillGrowth.SkillName(hero.RSkill):"회수 베기",
                    3=>"구르기",_=>hood?"동화 해제":"빨간 망토"
                };
                moveName[i].color=wait>0?Dull:i==2 && (hero.ChargeTier>0 || hero.CanLinkReap)?Gold:Paper;
                Width(ready[i],108*(1-wait));
                emblems[i].color=wait>0 ? new Color(.62f,.55f,.54f) : Color.white;
                ready[i].gameObject.SetActive(wait>0);
                ready[i].GetComponent<Image>().color=wait>0?RunHudArt.Copper:i==2?Gold:Jade;
            }
            int chain=hood?hero.HeavyStep:hero.DaggerStep;
            for(int i=0;i<3;i++)
            {
                chargeTicks[i].enabled=hood && hero.ChargeTier>0;
                chargeTicks[i].color=i<hero.ChargeTier?Gold:Tin;
                diamonds[i].color=i<chain?Gold:Tin;
                diamonds[i].rectTransform.localRotation=Quaternion.Euler(0,0,45);
            }
        }

        void CreateTargets()
        {
            for(int i=0;i<meters.Length;i++)
            {
                var mark=marks[i]=Node(readout,"In range",0,0,0,0);
                foreach(int side in new[]{-1,1})
                {
                    var edge=Box(mark,"Edge",side*17,0,10,10,Ink).rectTransform;
                    edge.localRotation=Quaternion.Euler(0,0,45);
                    Box(edge,"Gold",0,0,6,6,Gold);
                    Box(edge,"Light",0,0,3,3,Paper);
                }
                var n=meters[i]=Node(readout,"Target",0,0,0,0);
                Box(n,"Back",0,0,64,7,Ink);
                lifeFill[i]=Bar(n,"Health",60,3,Blood);
                warning[i]=Label(n,"",0,16,122,26,16,Gold);
            }
        }
        bool Occupied(int count,Vector2 point)
        {
            for(int i=0;i<count;i++)
            {
                if(!meters[i].gameObject.activeSelf) continue;
                var delta=meters[i].anchoredPosition-point;
                if(Mathf.Abs(delta.x)<70 && Mathf.Abs(delta.y)<30) return true;
            }
            return false;
        }

        void DrawTargets()
        {
            int i=0;
            foreach(var enemy in Enemy.Alive)
            {
                if(!enemy || enemy.Dead || enemy.King || enemy.Field!=arena || i>=meters.Length) continue;
                bool leader=enemy.Role==PackRole.Commander;
                bool near=enemy.ContactClose;
                bool alert=enemy.WindingUp || enemy.Calling || near;
                int n=i++;
                var loc=Project(enemy.transform.position);
                bool outside=Mathf.Abs(loc.x)>624 || Mathf.Abs(loc.y)>352;
                bool covered=!outside && hero.CampChargeCovers(enemy.transform.position);
                marks[n].gameObject.SetActive(covered);
                if(covered) marks[n].anchoredPosition=loc+Vector2.up*3;
                var bar=meters[n];
                bool show=outside || alert || enemy.OffGuard || leader || enemy.Hp<enemy.MaxHp;
                bar.gameObject.SetActive(show);
                if(!show)continue;
                loc.y+=leader?133:enemy.Role==PackRole.Archer?107:enemy.Role==PackRole.Brute?103:81;
                float ceiling=305;
                // Long room names extend past the HP bar. The fang sits below the gauge.
                if(loc.x< -230 && life.alpha>.5f) ceiling=hero.FangTier>0 && loc.x< -372 ? 144 : 191;
                else if(loc.x< -50 && life.alpha>.5f) ceiling=235;
                if(loc.x>430 && radar.alpha>.5f) ceiling=197;
                if(arena.Royal && Mathf.Abs(loc.x)<225) ceiling=Mathf.Min(ceiling,222);
                var point=new Vector2(Mathf.Clamp(loc.x,-599,599),Mathf.Clamp(loc.y,-250,ceiling));
                // Solve after edge clamping so two wolves against the same wall
                // do not share a health bar. Keep the marker near its owner.
                if(Occupied(n,point))
                {
                    for(int attempt=0;attempt<6;attempt++)
                    {
                        var option=point+Vector2.up*((attempt%2==0?1:-1)*(attempt/2+1)*31);
                        if(option.y>ceiling || option.y< -250 || Occupied(n,option))continue;
                        point=option;
                        break;
                    }
                }
                bar.anchoredPosition=point;
                Width(lifeFill[n],60f*enemy.Hp/enemy.MaxHp);
                lifeFill[n].GetComponent<Image>().color=leader ? Gold : new Color32(227,58,65,255);
                warning[n].text=outside?"◆":near && !arena.Flashes && hero.Transformed && enemy.Role==PackRole.Hunter?"패링":leader?enemy.Calling?"소집":!alert && enemy.BladeMark.Length>0?enemy.BladeMark:"지휘관":!alert?enemy.BladeMark:
                    enemy.Role switch { PackRole.Archer=>"조준",PackRole.Flanker=>"기습",PackRole.Brute=>"돌진",
                        PackRole.Elite=>enemy.ReturningLeap?"재도약":"도약",_=>"!" };
                warning[n].color=near?Color.white:enemy.OffGuard?Jade:alert || enemy.Exposed?Gold:enemy.Blood>0?new Color32(255,151,159,255):Paper;
            }
            for(;i<meters.Length;i++)
            {
                meters[i].gameObject.SetActive(false);
                marks[i].gameObject.SetActive(false);
            }
        }
        readonly RectTransform[] paths=new RectTransform[4];
        readonly Text[] pathLabels=new Text[4];
        static readonly string[] Direction={"↑","→","↓","←"};
        void MakePaths()
        {
            for(int i=0;i<4;i++)
            {
                paths[i]=Box(readout,"Forest path",0,0,118,32,Ink).rectTransform;
                pathLabels[i]=Label(paths[i],"",0,0,114,30,16,Paper);
            }
        }

        // The map carries route information at a distance.
        // Never inspect the far side of the neighbouring room for hints.
        void DrawPaths(ZoneRun run,bool menu,Vector2 feet)
        {
            var room=run.Map.Rooms[run.RoomIndex];
            for(int i=0;i<4;i++)
            {
                int id=room.Doors[i];
                bool show=!menu && !run.InspectingLoot && !arena.Royal && run.Open && id>=0 &&
                    ((Vector2)hero.transform.position-run.Openings[i]).sqrMagnitude<12.25f;
                var path=paths[i];
                if(show)
                {
                    var gate=Project(run.Openings[i]);
                    var at=gate+Vector2.up*123;
                    at.x=Mathf.Clamp(at.x,-559,559);
                    at.y=Mathf.Clamp(at.y,-211,252);
                    if(Mathf.Abs(at.y-feet.y-50)<96 && Mathf.Abs(at.x-feet.x)<124)
                    {
                        float side=at.x<feet.x ? -1 : 1;
                        if(Mathf.Abs(feet.x+side*124)>559) side=-side;
                        at.x=feet.x+side*124;
                    }
                    // Keep the gate name clear of the relic under the resonance track.
                    if(at.x< -306 && at.y>140)
                    {
                        at.y=135;
                        if(Mathf.Abs(at.y-feet.y-50)<96 && Mathf.Abs(at.x-feet.x)<124)
                            at.x=Mathf.Clamp(feet.x+124,-559,559);
                    }
                    if(at.x>395 && at.y>197) at.y=190;
                    var label=pathLabels[i];
                    var next=run.Map.Rooms[id];
                    bool king=id==run.Map.Boss;
                    var mark=PassageView.Symbol(next);
                    string title=king ? "왕의 문" : mark switch
                    {
                        PassageView.Mark.Fang=>"송곳니",
                        PassageView.Mark.Commander=>"지휘관",
                        PassageView.Mark.Shop=>"상점",
                        PassageView.Mark.Elite=>"정예",
                        PassageView.Mark.Cache=>"회복",
                        PassageView.Mark.Visited=>"지나온 길",
                        _ when next.Region!=room.Region=>next.RegionName,
                        _=>"미탐험"
                    };
                    label.color=king ? new Color32(255,135,97,255) :
                        mark==PassageView.Mark.Visited ? Jade : mark==PassageView.Mark.New ? Paper : Gold;
                    if(!label.text.EndsWith(title,System.StringComparison.Ordinal))
                        label.text=Direction[i]+"  "+title;
                    path.anchoredPosition=at;

                }
                if(path.gameObject.activeSelf!=show) path.gameObject.SetActive(show);
            }
        }

        void DrawRoutes(ZoneRun run)
        {
            var graph=run.Map;
            var origin=graph.Rooms[run.RoomIndex].Cell;
            map.Clear();
            // Fade the ink toward the margins so the parchment never masks a fight.
            for(int y=0;y<43;y++)
            for(int x=0;x<80;x++)
            {
                float u=(x-40)/40f,v=(y-21)/22f;
                map.Pixel(x,y,new Color32(9,8,13,(byte)(230*Mathf.Clamp01((1.15f-u*u-v*v)*3))));
            }
            var thread=new Color32(186,150,101,205);
            for(int pass=0;pass<2;pass++)
            for(int i=0;i<graph.Rooms.Count;i++)
            {
                var node=graph.Rooms[i];
                if(!graph.OnMap(i))continue;
                var offset=node.Cell-origin;
                int x=40+offset.x*16,y=21+offset.y*13;
                if(x<4 || x>75 || y<3 || y>39)continue;
                if(pass==0)
                {
                    if(!node.Seen)continue;
                    for(int d=0;d<4;d++)
                    {
                        if(node.Doors[d]<0)continue;
                        Vector2Int step=TrialMap.Axis[d];
                        int nx=x+step.x*16,ny=y+step.y*13;
                        if(nx<4 || nx>75 || ny<3 || ny>39)continue;
                        map.Fill(Mathf.Min(nx,x),Mathf.Min(ny,y),Mathf.Abs(nx-x)+1,Mathf.Abs(ny-y)+1,node.Walked(d)?new Color32(115,204,193,235):thread);
                    }
                }
                else
                {
                    bool here=i==run.RoomIndex;
                    map.Gem(x,y,here?4:3,RunHudArt.Ink);
                    map.Gem(x,y,here?4:3,here?RunHudArt.Ivory:i==graph.Boss?RunHudArt.Ruby:
                        node.Cleared?new Color32(125,164,149,255):RunHudArt.Gold);
                    if(here || !node.Seen)map.Gem(x,y,1,here?RunHudArt.Ruby:RunHudArt.Ink);
                }
            }
            map.Apply();
        }

        void DrawMap(ZoneRun run)
        {
            if(Time.unscaledTime<redraw)return;
            redraw=Time.unscaledTime+.066f;
            if(arena.Woods){DrawRoutes(run);return;}
            int X(float x)=>Mathf.RoundToInt(39.5f+x*2.62f);
            int Y(float y)=>Mathf.RoundToInt(21+y*2.51f);
            map.Clear();
            map.Fill(0,0,80,43,new Color32(30,23,38,255));
            foreach(var p in arena.Props)
            {
                if(p.Broken) continue;
                map.Fill(X(p.Center.x-p.Size.x/2),Y(p.Center.y-p.Size.y/2),
                    Mathf.CeilToInt(p.Size.x*2.62f),Mathf.CeilToInt(p.Size.y*2.51f),p.Fragile?
                        new Color32(128,81,48,255):new Color32(92,79,99,255));
            }
            var loc=arena.View.transform.position;
            var edge=new Color32(143,116,88,255);
            int x0=X(loc.x-12),y0=Y(loc.y-6.75f);
            map.Fill(x0,y0,63,1,edge);map.Fill(x0,y0+34,63,1,edge);
            map.Fill(x0,y0,1,34,edge);map.Fill(x0+63,y0,1,34,edge);
            foreach(var enemy in Enemy.Alive)
            {
                if(!enemy || enemy.Dead || enemy.Field!=arena) continue;
                var pos=enemy.transform.position;
                bool leader=enemy.Role==PackRole.Commander;
                map.Gem(X(pos.x),Y(pos.y),leader?2:1,leader?RunHudArt.Gold:new Color32(251,76,92,255));
            }
            Vector2 feet=hero.transform.position;
            map.Gem(X(feet.x),Y(feet.y),2,RunHudArt.Ink);
            map.Gem(X(feet.x),Y(feet.y),1,new Color32(147,255,238,255));
            map.Apply();
        }
    }
}
