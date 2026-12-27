using UnityEngine;
using UnityEngine.UI;
using static DongHwa.Zone.CampUI;

namespace DongHwa.Zone
{
    sealed partial class CampHud
    {
        // Reuse the alert strip over the arena. The health notches stay put while
        // the king changes his stance. The thin inner line is a remaining HP bar.
        readonly Image[] notches=new Image[2];
        readonly RectTransform[] lootMark=new RectTransform[4];
        readonly Text[] lootName=new Text[4];
        readonly RunHudArt[] lanterns=new RunHudArt[4];
        readonly RectTransform[] knots=new RectTransform[3];
        readonly RawImage[] tokens=new RawImage[4];
        RawImage inspected;
        readonly ForestDrop[] onDisplay=new ForestDrop[4];
        RectTransform lootPanel;
        Text lootHeader,lootBody,lootTie;
        Text rankLine,swapLine;
        RawImage sigil;
        Text chordName,chordGoal;
        RectTransform chord,thread;
        Image chordColor;
        int lastChord=-1;
        RectTransform progress;
        Image experience;
        CanvasGroup leveling;
        int lastXP=-1;
        LootGrade lastRank;
        RSkillKind lastSkill;
        readonly RectTransform[] approach=new RectTransform[1];
        readonly RectTransform[] countdown=new RectTransform[1];
        RectTransform formationBar,formationFill;
        Text royalAction;
        RectTransform riftTrack,riftLeft,riftRight;
        string pursuitLabel;
        float promotionUntil,lockedUntil;
        string promotion;
        Image crownGlow;
        int previousWave,remaining=-1;

        void CreateTrialMarks(RectTransform top)
        {
            chord=Node(top,"Resonance",6,-73,260,41);
            Shade(chord,0,0,320,59);
            chordName=Label(chord,"",-54,8,150,24,15,Gold,TextAnchor.MiddleLeft);
            chordGoal=Label(chord,"",42,8,174,24,14,Paper,TextAnchor.MiddleRight);
            var channel=Box(chord,"Inlay",0,-9,260,6,Ink);
            thread=Bar(channel.transform,"Temper",258,4,Jade);
            chordColor=thread.GetComponent<Image>();
            for(int k=0;k<3;k++)
                knots[k]=Box(channel.transform,"Knot",0,0,2,6,Ink).rectTransform;
            chord.gameObject.SetActive(false);
            formationBar=Box(top,"Wolf tide",6,-54,260,6,Ink).rectTransform;
            formationFill=Bar(formationBar,"Encirclement",258,3,Gold);
            notches[0]=Box(call.transform,"Hunt",33.8f,-18,3,9,Paper);
            notches[1]=Box(call.transform,"Broken crown",-84.5f,-18,3,9,Paper);
            crownGlow=Box(call.transform,"Fracture",0,13,338,2,Gold);
            royalAction=Label(Box(readout,"Royal attack",0,272,339,32,Ink).transform,"",0,0,330,30,18,Gold);
            riftTrack=Box(royalAction.transform,"Wave arrival",0,-17,326,6,Tin).rectTransform;
            riftLeft=Box(riftTrack,"Left",0,0,9,6,Paper).rectTransform;
            riftRight=Box(riftTrack,"Right",0,0,9,6,Paper).rectTransform;
            Box(riftTrack,"Guard window",0,0,8,8,Gold).rectTransform.localRotation=Quaternion.Euler(0,0,45);
            for(int i=0;i<approach.Length;i++)
            {
                var point=approach[i]=Node(readout,"Incoming pack",0,0,70,32);
                for(int k=-1;k<=1;k++)
                {
                    var scratch=Box(point,"Claw",k*7,9,3,13-Mathf.Abs(k)*3,Gold);
                    scratch.rectTransform.localRotation=Quaternion.Euler(0,0,-28);
                }
                Box(point,"Shade",0,-3,45,6,Ink);
                countdown[i]=Bar(point,"Rush",43,3,Gold);
                countdown[i].anchoredPosition+=Vector2.down*3;
            }
            lootPanel=Border(readout,"Inspect loot",0,0,556,86);
            inspected=VelvetInk.Print(lootPanel,VelvetInk.Relics,0,-224,0,64);
            lootHeader=Label(lootPanel,"",36,17,438,28,18,Gold);
            lootBody=Label(lootPanel,"",36,-14,438,31,16,Paper);
            lootBody.resizeTextForBestFit=true;
            lootBody.resizeTextMinSize=15;
            lootBody.resizeTextMaxSize=16;
            lootTie=Label(lootPanel,"",36,-29,438,23,15,Jade);
            lootTie.resizeTextForBestFit=true;
            lootTie.resizeTextMinSize=14;
            lootTie.resizeTextMaxSize=15;
            var rank=Node(Node(readout,"Technique",-493,-317,248,63),"R technique",0,0,248,63);
            leveling=rank.parent.gameObject.AddComponent<CanvasGroup>();
            Shade(rank,-30,0,416,124,182);
            rank.anchoredPosition=Vector2.right*51;
            sigil=VelvetInk.Print(rank,VelvetInk.Arts,0,-146,3,50);
            Box(rank,"Filament",0,0,228,2,Tin);
            rankLine=Label(rank,"",0,15,242,26,16,Paper);
            rankLine.resizeTextForBestFit=true;
            rankLine.resizeTextMinSize=13;
            rankLine.resizeTextMaxSize=16;
            swapLine=Label(rank,"",0,-15,242,25,15,Jade);
            swapLine.resizeTextForBestFit=true;
            swapLine.resizeTextMinSize=12;
            swapLine.resizeTextMaxSize=15;
            progress=Bar(rank,"R XP",228,2,Gold);
            experience=progress.GetComponent<Image>();
            for(int i=0;i<lootMark.Length;i++)
            {
                var pin=lootMark[i]=Node(readout,"Treasure",0,0,168,62);
                var light=lanterns[i]=Art(pin,"Embers",52,61,2);
                light.Rect.anchoredPosition=Vector2.up*16;
                for(int y=0;y<61;y++)
                for(int x=0;x<52;x++)
                {
                    float dx=x-25.5f,dy=y-20;
                    float pool=Mathf.Max(0,1-(dx*dx+dy*dy*2.5f)/656);
                    float rim=Mathf.Abs(Mathf.Sqrt(dx*dx+dy*dy*5.4f)-16);
                    float mote=dy>0?Mathf.Max(0,1-Mathf.Abs(dx)/1.75f)*(1-dy/40f):0;
                    float shine=pool*pool*.74f+Mathf.Max(0,1-rim)*.46f+mote;
                    if(shine>0)light.Pixel(x,y,new Color(1,1,1,Mathf.Min(1,shine)));
                }
                light.Gem(19,39,1,Color.white);
                light.Gem(34,33,1,Color.white);
                light.Gem(27,49,1,Color.white);
                light.Apply();
                Box(pin,"Shadow",0,0,32,32,Ink).rectTransform.localRotation=Quaternion.Euler(0,0,45);
                tokens[i]=VelvetInk.Print(pin,VelvetInk.Arts,0,0,0,46);
                lootName[i]=Label(Box(pin,"Name",0,40,164,26,Ink).transform,"",0,0,162,26,15,Paper);
            }
        }

        static void ShowToken(RawImage art,ForestDrop drop)
        {
            if(drop.Relic is RelicId item)VelvetInk.Stamp(art,VelvetInk.Relics,(int)item);
            else VelvetInk.Stamp(art,VelvetInk.Arts,(int)drop.Skill);
        }

        void DrawTreasure(ZoneRun run,bool menu)
        {
            for(int i=0;i<lootMark.Length;i++)
            {
                var pin=lootMark[i];
                var d=i<run.CurrentDrops.Count ? run.CurrentDrops[i] : null;
                pin.gameObject.SetActive(!menu && d!=null);
                if(d==null || menu) continue;
                if(d!=onDisplay[i])
                {
                    onDisplay[i]=d;
                    ShowToken(tokens[i],d);
                    lootName[i].text=d.Label;
                    lootName[i].color=CampIcons.GradeColor(d.Grade);
                }
                var pos=Project(d.Position);
                bool close=((Vector2)hero.transform.position-d.Position).sqrMagnitude<6.25f;
                bool reveal=close && run.Open;
                lootName[i].transform.parent.gameObject.SetActive(reveal && run.NearbyDrop!=d);
                pos.y+=14+Mathf.Sin(Time.time*4)*3;
                pin.anchoredPosition=pos;
                pin.localScale=Vector3.one*(reveal ? 1 : run.Open ? .9f : .65f);
                var tint=(Color)CampIcons.GradeColor(d.Grade);
                tint.a=run.Open ? .85f+.12f*Mathf.Sin(Time.time*3+i) : .28f;
                lanterns[i].Image.color=tint;
            }
        }

        void DrawRoyalLabel(Enemy king,float hpLeft)
        {
            int stage=king.RoyalPhase;
            var mark=stage==1 ? "I" : stage==2 ? "II" : "III";
            callText.text=$"늑대인간 왕   {mark}   ·   {Mathf.CeilToInt(hpLeft*100)}%   {king.BladeMark}";
            callText.color=stage==3 ? new Color32(255,159,118,255) : Paper;
            callFill.GetComponent<Image>().color=stage==3 ? new Color32(255,77,55,255) : Gold;
        }

        void DrawTrialMarks(ZoneRun run,bool menu,bool king)
        {
            for(int i=0;i<notches.Length;i++)
                notches[i].enabled=king;
            crownGlow.enabled=king && run.Throne.BreakingCrown;
            string cue=king ? run.Throne.RoyalCue : null;
            royalAction.transform.parent.gameObject.SetActive(!menu && !string.IsNullOrEmpty(cue));
            royalAction.text=cue ?? "";
            float? wave=king ? run.Throne.IncomingRift : null;
            riftTrack.gameObject.SetActive(wave.HasValue);
            royalAction.color=Gold;
            if(wave is float eta)
            {
                float distance=156*Mathf.Clamp01((eta-.15f)/1.55f);
                riftLeft.anchoredPosition=Vector2.left*distance;
                riftRight.anchoredPosition=Vector2.right*distance;
                string action=hero.Transformed ? "왕을 향해 패링" : "후방 회피";
                if(eta<=.15f)
                {
                    royalAction.text="지금   ·   "+action;
                    royalAction.color=Jade;
                }
                else royalAction.text="지면 파열   ·   파동이 닿을 때 "+(hero.Transformed?"패링":"회피");
            }

            bool massed=run.PursuitActive;
            formationBar.gameObject.SetActive(massed);
            bool active=hero.Harmony>=0 && hero.Transformed && !menu;
            chord.gameObject.SetActive(active);
            if(active)
            {
                chord.anchoredPosition=new Vector2(4,massed?-85:-66);
                bool lit=hero.SongLeft>0;
                int tag=hero.Harmony*3+(lit?(run.Open?2:1):0);
                if(lastChord!=tag)
                {
                    lastChord=tag;
                    chordName.text=Resonance.Name(hero.Harmony);
                    chordGoal.text=lit?(run.Open?"공명 보존 중":Resonance.Technique(hero.BladeStyle)):Resonance.Condition(hero.BladeStyle);
                    int capacity=Resonance.Capacity(hero.BladeStyle);
                    for(int k=0;k<knots.Length;k++)
                    {
                        knots[k].gameObject.SetActive(!lit && k+1<capacity);
                        knots[k].anchoredPosition=Vector2.right*(258f*(k+1)/capacity-129);
                    }
                    chordGoal.color=lit?Gold:Paper;
                    chordColor.color=chordName.color=lit?Gold:Jade;
                }
                Width(thread,258*(lit?hero.SongLeft/Resonance.Duration:(float)hero.Notes/Resonance.Capacity(hero.BladeStyle)));
            }
            if(massed)
            {
                int count=run.PackRemaining;
                if(previousWave!=run.PackWave || count!=remaining)
                {
                    pursuitLabel=$"추격  {run.PackWave}/{run.PackWaves}   ·   늑대 {count}마리";
                    Width(formationFill,258f*count/Mathf.Max(1,run.PackTotal));
                    previousWave=run.PackWave;
                    remaining=count;
                }
            }
            else remaining=-1;
            if(massed) goal.text=pursuitLabel;
            for(int i=0;i<approach.Length;i++)
            {
                var point=approach[i];
                bool show=!menu && massed && i<run.RallyCount;
                point.gameObject.SetActive(show);
                if(!show) continue;
                var at=Project(run.RallyPoint(i))+Vector2.up*49;
                at.x=Mathf.Clamp(at.x,-592,592);
                at.y=Mathf.Clamp(at.y,-217,242);
                if(at.y>185 && Mathf.Abs(at.x)>395) at.y=185;
                point.anchoredPosition=at;
                Width(countdown[i],43*run.RallyProgress);
            }

            DrawTreasure(run,menu);
            lootPanel.parent.gameObject.SetActive(!menu && run.InspectingLoot);
            if(!menu && run.InspectingLoot)
            {
                lootPanel.parent.SetAsLastSibling();
                var anchor=Project(hero.transform.position);
                var prompt=(RectTransform)lootPanel.parent;
                // During a fight leave the aim line and the wolves' windups unobstructed.
                prompt.anchoredPosition=run.Open ?
                    new Vector2(Mathf.Clamp(anchor.x,-350,350),anchor.y>76?anchor.y-119:Mathf.Max(-195,anchor.y+156)) :
                    new Vector2(0,anchor.y< -114 ? 198:-227);
                lootHeader.color=CampIcons.GradeColor(run.InspectGrade);
                lootHeader.text=(hero.UsingGamepad?"[RB]  ":"[F]  ")+SkillGrowth.Title(run.InspectGrade)+"   ·   "+run.InspectName;
                lootBody.text=run.InspectEffect;
                var relic=run.NearbyDrop?.Relic;
                bool linked=relic.HasValue;
                if(run.NearbyDrop!=null) ShowToken(inspected,run.NearbyDrop);
                else VelvetInk.Stamp(inspected,VelvetInk.Fangs,Mathf.Min(2,hero.FangTier));
                var size=new Vector2(556,linked?116:86);
                prompt.sizeDelta=size;
                lootPanel.sizeDelta=size-Vector2.one*3;
                lootHeader.rectTransform.anchoredPosition=new Vector2(36,linked?29:17);
                lootBody.rectTransform.anchoredPosition=new Vector2(36,linked?0:-14);
                if(relic is RelicId item)
                {
                    string effect=ForgeArts.Tie(item,hero.BladeStyle);
                    lootTie.text=run.InspectLink==null ? hero.BladeName+"   ·   "+effect :
                        effect+"   ·   연계   "+run.InspectLink;
                }
                else lootTie.text="";
            }
            var feet=Project(hero.transform.position);
            bool covered=feet.x<-319 && feet.y<-232;
            if(!covered && king && run.Throne.SpearTip is Vector2 tip)
            {
                var aimed=Project(tip);
                covered=aimed.x<-315 && aimed.y<-238;
            }
            leveling.alpha=menu ? 0 : Mathf.MoveTowards(leveling.alpha,covered ? .14f : 1,Time.deltaTime*9);
            if(!run.Open && !menu && (config.SwapPressed ||
                UnityEngine.InputSystem.Gamepad.current?.leftShoulder.wasPressedThisFrame==true))
                lockedUntil=Time.time+1.45f;
            if(lastXP!=hero.RSlot.XP || lastRank!=hero.RGrade || lastSkill!=hero.RSkill)
            {
                if(lastXP>=0 && lastRank<hero.RGrade)
                {
                    promotionUntil=Time.time+1.7f;
                    promotion=$"{SkillGrowth.Title(hero.RGrade)} 승급   ·   {SkillGrowth.Evolution(hero.RSkill,hero.RGrade)}";
                }
                lastXP=hero.RSlot.XP;
                lastRank=hero.RGrade;
                lastSkill=hero.RSkill;
                rankLine.color=experience.color=CampIcons.GradeColor(lastRank);
                sigil.uvRect=VelvetInk.Cell((int)lastSkill,3,3);
                rankLine.text=$"{SkillGrowth.SkillName(lastSkill)}  ·  {SkillGrowth.Title(lastRank)}  {hero.RSlot.Progress}";
                Width(progress,228*hero.RSlot.Fill);
            }
            bool raised=Time.time<promotionUntil;
            float pulse=Mathf.Clamp01((promotionUntil-Time.time-1.18f)*2);
            rankLine.color=Color.Lerp(experience.color,Color.white,pulse);
            swapLine.color=raised ? Gold : Jade;
            swapLine.text=raised ? promotion : run.Open ? (hero.UsingGamepad ? "[LB]   기술 교체" : config.SwapHint) :
                Time.time<lockedUntil ? "전투가 끝나면 교체할 수 있습니다" :
                "";
        }
    }
}
