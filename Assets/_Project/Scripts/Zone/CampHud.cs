using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static DongHwa.Zone.CampUI;

namespace DongHwa.Zone
{
    // World indicators use camera viewport coordinates, including 4:3 and ultrawide letterboxing.
    sealed partial class CampHud
    {
        readonly Canvas canvas;
        readonly Player hero;
        CampField arena;
        readonly CampOptions config;
        readonly List<RunHudArt> textures=new();
        public RectTransform Root {get;}
        readonly RectTransform readout;
        readonly Text form,hp,goal,tip,pausedHint,callText;
        readonly RectTransform fill,trail,callFill;
        readonly RawImage portrait,crown;
        readonly Text steel;
        readonly Image point;
        readonly RectTransform callFrame;
        readonly CanvasGroup life,dock,radar;
        readonly RunHudArt map,sight;
        readonly Image vignette,call;
        readonly RectTransform endPanel;
        readonly Text verdict,report,retry;
        readonly CanvasGroup endFade;
        float wounded=-2,lag=1;
        int number;
        readonly Unit[] hitOwner=new Unit[28];
        readonly float[] totalLoss=new float[28];
        readonly Text[] numbers=new Text[28];
        readonly Vector2[] anchors=new Vector2[28];
        readonly float[] start=new float[28];
        readonly Color[] tints=new Color[28];

        public CampHud(Canvas owner,Player p,CampField camp,CampOptions settings)
        {
            canvas=owner; hero=p; arena=camp; config=settings;
            Root=Node(canvas.transform,"Hunting camp",0,0,1280,720);
            readout=Node(Root,"Field HUD",0,0,1280,720);
            var edge=Art(readout,"Blood edge",320,180,4);
            edge.DrawVignette();
            vignette=edge.Image;
            vignette.enabled=false;
            if(camp.Woods) MakePaths();
            var top=Node(readout,"Life",-421,311,288,64);
            life=top.gameObject.AddComponent<CanvasGroup>();
            Shade(top,-34,-14,482,165);
            var health=Box(top,"Life thread",0,-3,266,20,new Color32(24,8,14,255)).rectTransform;
            Box(health,"Wire",0,9,262,2,Gold);
            Box(health,"Wire",0,-9,262,2,new Color32(146,93,55,255));
            point=Box(health,"Needle",132,0,12,12,Gold);
            point.rectTransform.localRotation=Quaternion.Euler(0,0,45);
            Box(point.transform,"Jewel",0,0,8,8,Blood);
            trail=Bar(health,"Lost",254,12,Gold);
            fill=Bar(health,"HP",254,12,new Color32(188,31,51,255));
            Box(health,"Edge",0,5,252,2,new Color32(255,187,134,107));
            Box(health,"Depth",0,-4,252,4,new Color32(43,3,9,85));
            for(int i=1;i<4;i++)Box(health,"Stitch",i*63.5f-127,-4,2,6,new Color32(49,14,18,185));
            portrait=VelvetInk.Print(top,VelvetInk.Seals,0,-162,0,80);
            form=Label(top,"",-69,21,108,27,18,Paper,TextAnchor.MiddleLeft);
            steel=Label(top,"",9,21,82,25,15,Gold,TextAnchor.MiddleLeft);
            hp=Label(top,"",75,21,111,26,16,Paper,TextAnchor.MiddleRight);
            goal=Label(top,"",100,-31,448,28,16,Paper,TextAnchor.MiddleLeft);
            goal.horizontalOverflow=HorizontalWrapMode.Overflow;
            radar=Node(readout,"Scout",0,0,1280,720).gameObject.AddComponent<CanvasGroup>();
            var compass=Node(radar.transform,"Ways",544,296,160,86);
            map=Art(compass,"Paths",80,43,camp.Woods?1:2);
            if(camp.Woods)map.Rect.sizeDelta=new Vector2(144,78);
            pausedHint=Label(radar.transform,"",544,242,196,28,15,Paper);
            call=Box(readout,"Horn",0,292,340,39,Ink);
            callFrame=Node(call.transform,"Royal banner",0,0,352,48);
            Box(callFrame,"Gilt",0,20,340,1,Gold);
            Box(callFrame,"Rim",0,-18,342,9,Tin);
            Box(callFrame,"Loss",0,-18,338,7,new Color32(53,12,23,255));
            crown=VelvetInk.Print(call.transform,VelvetInk.Seals,2,-195,0,66);
            callFill=Bar(call.transform,"Signal",338,6,Gold);
            callFill.anchoredPosition+=Vector2.down*18;
            callText=Label(call.transform,"",0,0,332,30,18,Paper);
            if(camp.Woods) CreateTrialMarks(top);
            var belt=Node(readout,"Steel",camp.Woods?407:0,-312,420,66);
            dock=belt.gameObject.AddComponent<CanvasGroup>();
            Shade(belt,0,-8,arena.Woods?510:874,124);
            MakeActions(belt);
            tip=Label(Box(readout,"Tip",0,-273,580,34,new Color32(12,10,14,156)).transform,"",0,0,575,32,17,Paper);
            CreateTargets();
            for(int i=0;i<numbers.Length;i++)
            {
                numbers[i]=Label(readout,"",0,0,130,49,25,Paper);
                numbers[i].enabled=false;
                start[i]=-10;
            }
            endPanel=Border(readout,"Debrief",0,5,572,224).parent as RectTransform;
            endFade=endPanel.gameObject.AddComponent<CanvasGroup>();
            verdict=Label(endPanel,"",0,62,518,55,34,Gold);
            report=Label(endPanel,"",0,4,540,44,19,Paper);
            retry=Label(endPanel,"",0,-62,520,41,18,Jade);
            endPanel.gameObject.SetActive(false);
            sight=Art(readout,"Aim",21,21,2);
            DrawAim(sight);
        }

        // Feather to transparent instead of cutting an opaque panel into the arena.
        void Shade(Transform parent,float x,float y,float width,float height,byte opacity=129)
        {
            var a=Art(parent,"Ink wash",128,32,1);
            for(int j=0;j<32;j++)
            for(int i=0;i<128;i++)
            {
                float fade=Mathf.SmoothStep(0,1,Mathf.Min(i,127-i)/21f)*
                    Mathf.SmoothStep(0,1,Mathf.Min(j,31-j)/13f);
                a.Pixel(i,j,new Color32(11,8,12,(byte)(opacity*fade)));
            }
            a.Rect.sizeDelta=new Vector2(width,height);
            a.Rect.anchoredPosition=new Vector2(x,y);
            a.Apply();
        }

        public void ChangeField(CampField field)
        {
            arena=field;
            redraw=0;
            wounded=-2;
            for(int i=0;i<start.Length;i++) { start[i]=-10; hitOwner[i]=null; }
        }
        static RectTransform Bar(Transform parent,string title,float width,float h,Color tint)
        {
            var rect=Box(parent,title,-width*.5f,0,width,h,tint).rectTransform;
            rect.pivot=new Vector2(0,.5f);
            return rect;
        }
        RunHudArt Art(Transform parent,string name,int w,int h,int scale)
        {
            var a=new RunHudArt(parent,name,w,h,scale);
            textures.Add(a);
            return a;
        }
        Vector2 Project(Vector2 p)
        {
            Vector3 v=arena.View.WorldToViewportPoint(p);
            return new Vector2((v.x-.5f)*1280,(v.y-.5f)*720);
        }
        public void Hit(Unit unit,float loss,Vector2 dir)
        {
            bool self=unit==hero;
            if(self) wounded=Time.time;
            if(!config.Damage) return;
            // Keep the second blade and close aftershocks on the same enemy's label.
            int i=-1;
            if(!self && arena.Woods)
                for(int j=0;j<numbers.Length;j++)
                    if(hitOwner[j]==unit && Time.time-start[j]<.18f) { i=j; break; }
            if(i<0)
            {
                i=number++%numbers.Length;
                hitOwner[i]=unit;
                totalLoss[i]=0;
                start[i]=Time.time;
            }
            totalLoss[i]+=loss;
            loss=totalLoss[i];
            var t=numbers[i];
            t.fontSize=self?26:loss>=55?33:loss>=24?26:21;
            t.text=(self?"−":"")+Mathf.Max(1,Mathf.RoundToInt(loss));
            anchors[i]=(Vector2)unit.transform.position+Vector2.up*(self || unit is Enemy e && e.Role==PackRole.Commander?2.34f:1.76f)+dir*.27f;
            tints[i]=self?new Color32(255,105,97,255):loss>=55?Gold:Paper;
        }
        void DrawHits()
        {
            Vector2 face=Project(hero.transform.position+Vector3.up*1.27f);
            for(int i=0;i<numbers.Length;i++)
            {
                var t=numbers[i];
                float u=(Time.time-start[i])/.68f;
                t.enabled=config.Damage && u<1;
                if(!t.enabled) continue;
                var pos=Project(anchors[i]);
                if(pos.y>271) pos.x+=pos.x<0?58:-58;
                float ceiling=call.gameObject.activeSelf && Mathf.Abs(pos.x)<229 ? 227 : 338;
                float y=Mathf.Min(ceiling,pos.y+45*(1-(1-u)*(1-u)));
                float x=Mathf.Clamp(pos.x+(i%2==0?-1:1)*(22+16*u),-602,602);
                for(int j=0;j<meters.Length;j++)
                {
                    if(!meters[j].gameObject.activeSelf) continue;
                    var p=meters[j].anchoredPosition;
                    if(Mathf.Abs(x-p.x)<68 && y>p.y-18 && y<p.y+44)
                        y=p.y+44<=ceiling ? p.y+44 : p.y-20;
                }
                if(hitOwner[i]!=hero && Mathf.Abs(x-face.x)<46 && Mathf.Abs(y-face.y)<47)
                    x=Mathf.Clamp(face.x+(x<face.x?-53:53),-602,602);
                for(int j=0;j<i;j++)
                {
                    if(!numbers[j].enabled) continue;
                    var p=numbers[j].rectTransform.anchoredPosition;
                    if(Mathf.Abs(x-p.x)<43 && Mathf.Abs(p.y-y)<23)
                        y=p.y+24<=ceiling ? p.y+24 : p.y-24;
                }
                t.rectTransform.anchoredPosition=new Vector2(x,y);
                t.rectTransform.localScale=Vector3.one*(1+.23f*Mathf.Max(0,1-u*6));
                var tint=tints[i];
                tint.a=Mathf.Clamp01(2.5f-2.5f*u);
                t.color=tint;
            }
        }
        void DrawCursor(bool menu)
        {
            Vector2 mouse=Mouse.current?.position.ReadValue()??Vector2.zero;
            var cam=arena.View;
            bool show=!menu && !hero.UsingGamepad && !hero.Dead && Mouse.current!=null &&
                (cam.targetTexture || cam.pixelRect.Contains(mouse));
            sight.Image.enabled=show;
            bool systemCursor=menu || (!hero.UsingGamepad && !show);
            if(!Application.isBatchMode && Cursor.visible!=systemCursor) Cursor.visible=systemCursor;
            if(!show) return;
            Rect pixels=cam.pixelRect;
            sight.Rect.anchoredPosition=new Vector2((mouse.x-pixels.center.x)*1280/pixels.width,
                (mouse.y-pixels.center.y)*720/pixels.height);
            sight.Rect.localScale=Vector3.one*config.CursorScale*(1+hero.ChargeTier*.1f);
            sight.Image.color=hero.ChargeTier>0?Gold:hero.CanLinkReap || hero.CounterReady ? Jade:Color.white;
        }
        void Hint(string s)
        {
            var rt=tip.transform.parent as RectTransform;
            rt.gameObject.SetActive(!string.IsNullOrEmpty(s));
            if(string.IsNullOrEmpty(s)) return;
            tip.text=s;
            Width(rt,Mathf.Min(880,tip.preferredWidth+36));
            Width(tip.rectTransform,rt.sizeDelta.x-8);
        }

        public void ShowField(bool visible)
        {
            if(readout.gameObject.activeSelf!=visible) readout.gameObject.SetActive(visible);
        }

        public void Draw(ZoneRun run,Enemy commander,bool menu,float sinceFinish,int hits,float dealt)
        {
            var area=((RectTransform)canvas.transform).rect;
            Root.localScale=Vector3.one*Mathf.Min(area.width/1280,area.height/720);
            ShowField(!menu);
            bool pad=hero.UsingGamepad;
            var feet=Project(hero.transform.position);
            bool nearMap=feet.x>360 && feet.y>95;
            bool nearHealth=feet.x<-260 && feet.y>168;
            foreach(var enemy in Enemy.Alive)
            {
                if(!enemy || enemy.Dead || enemy.Field!=arena) continue;
                var p=Project(enemy.transform.position);
                if(Mathf.Abs(p.x)>688 || p.y>360) continue;
                nearMap|=p.x>412 && p.y>124;
                nearHealth|=p.x<-260 && p.y>168;
            }
            bool explore=!arena.Woods || run.Open && !menu && !run.InBossRoom;
            radar.alpha=explore?Mathf.MoveTowards(radar.alpha,nearMap?.14f:1,Time.unscaledDeltaTime*9):0;
            life.alpha=Mathf.MoveTowards(life.alpha,nearHealth?.30f:1,Time.deltaTime*9);
            bool low=feet.y<-224 && (arena.Woods ? feet.x>195 : Mathf.Abs(feet.x)<370);
            if(arena.Royal && run.Throne && run.Throne.SpearTip is Vector2 tipAt)
            {
                var end=Project(tipAt);
                low|=end.y<-220 && end.x>165;
            }
            dock.alpha=menu?0:low?.18f:arena.Woods && run.Open?.52f:1;
            var fraction=hero.Hp/hero.MaxHp;
            lag=Mathf.Max(fraction,Mathf.MoveTowards(lag,fraction,Time.deltaTime*.52f));
            Width(fill,254*fraction);Width(trail,254*lag);
            vignette.enabled=arena.Flashes && Time.time-wounded<.34f;
            if(vignette.enabled) vignette.color=new Color(.8f,.02f,.05f,.8f*(1-(Time.time-wounded)/.34f));
            form.text=hero.Transformed?"빨간 망토":"모험가";
            steel.text=hero.Transformed?hero.BladeName:"단검";
            portrait.uvRect=VelvetInk.Cell(hero.Transformed?0:1,2,2);
            point.color=hero.SongLeft>0?Jade:Gold;
            hp.text=Mathf.CeilToInt(hero.Hp)+" / "+hero.MaxHp;
            if(!run.PursuitActive) goal.text=arena.Woods?run.Caption:run.CampStarted?"야영지   ·   남은 적 "+Enemy.Alive.Count:"버려진 사냥꾼의 야영지";
            pausedHint.text=arena.Woods ? (pad?"RS   지도":"M   지도") : pad?"Start   설정":"Esc  설정     F5  재도전";
            bool signal=commander && !commander.Dead && commander.Calling && !run.CampFinished;
            bool king=arena.Royal && run.Throne && !run.Throne.Dead;
            call.gameObject.SetActive(signal || king);
            call.rectTransform.anchoredPosition=Vector2.up*(king?315:arena.Woods?277:292);
            crown.enabled=king;
            callFrame.gameObject.SetActive(king);
            if(king)
            {
                float fractionLeft=run.Throne.Hp/run.Throne.MaxHp;
                DrawRoyalLabel(run.Throne,fractionLeft);
                Width(callFill,338*fractionLeft);
            }
            else if(signal)
            {
                callText.text="소집 중   ·   지휘관을 공격해 끊자";
                Width(callFill,338*commander.CallProgress);
            }
            DrawActions(pad);
            DrawTargets();
            DrawHits();
            if(radar.alpha>0) DrawMap(run);
            if(arena.Woods)
            {
                DrawTrialMarks(run,menu,king);
                DrawPaths(run,menu,feet);
                if(menu || run.InspectingLoot) Hint(null);
                else if(run.SiteHint!=null) Hint(run.SiteHint);
                else if(signal || feet.y < -196 && Mathf.Abs(feet.x)<310) Hint(null);
                else if(hero.CounterReady) Hint(hero.BladeStyle==1 ? config.Label(0,pad)+"   추격 반격"+(hero.CampSkillSeconds<=0?"      "+config.Label(2,pad)+"   강화 반격":"") : config.Label(0,pad)+"    패링 반격");
                else if(hero.CrossReady && !run.Open) Hint(config.Label(0,pad)+"   교차 베기");
                else if(hero.CanLinkReap) Hint(config.Label(2,pad)+"    강화 회수 베기");
                else if(run.OmenHint!=null) Hint(run.OmenHint);
                else if(run.TrackHint!=null) Hint(run.TrackHint);
                else if(!string.IsNullOrEmpty(run.Prompt)) Hint(run.Prompt);
                else if(run.InBossRoom && run.CampSeconds<3.8f) Hint("창끝이 빛날 때    "+config.Label(1,pad)+(hero.Transformed?"   패링":"   후방 회피"));
                else if(run.RoomIndex==0 && run.CampSeconds<4 && !run.Open) Hint(hero.Transformed ?
                    (hero.BladeStyle switch {
                        1=>(arena.Flashes?"흰빛이 번질 때  ":"패링 표시가 뜨면  ")+config.Label(1,pad)+"  패링     "+config.Label(0,pad)+"  추격 반격",
                        2=>config.Label(3,pad)+"   구른 직후   "+config.Label(0,pad)+"   교차 베기",
                        _=>config.Label(0,pad)+"   연속 베기      "+config.Label(3,pad)+"   이동 방향으로 구르기"
                    }):
                    config.Label(0,pad)+"   연속 찌르기      "+config.Label(1,pad)+"   후방 회피");
                else if(run.Open && arena.GrowthBox is { Broken:false } cache && Vector2.Distance(cache.Center,hero.transform.position)<3.5f) Hint("상자 안에 기술이 있다     ·     소리에 늑대가 몰려올 수 있다");
                else if(run.RoomIndex==1 && run.CampSeconds<4 && !run.Open && hero.Transformed && hero.RSkill is RSkillKind.Strike or RSkillKind.Fork) Hint(config.Label(2,pad)+"   모았다 떼기    ·    "+(hero.BladeStyle switch {
                        1=>"패링 직후 모으면 반격 강화",
                        2=>"혈흔이 남은 적에게 추가 피해",
                        _=>"2단부터 자세 붕괴"
                    }));
                else Hint(null);
            }
            else if(!run.CampStarted)
                Hint(pad?"왼쪽 스틱   이동      오른쪽 스틱   조준      십자키 ←   동화":
                    config.MovementLabel+"   이동      마우스   조준      "+config.Label(4)+"   빨간 망토로 동화");
            else if(run.CampFinished || signal || feet.y < -196 && Mathf.Abs(feet.x)<292) Hint(null);
            else if(hero.CounterReady) Hint(config.Label(0,pad)+"    패링 반격");
            else if(hero.CanLinkReap) Hint(config.Label(2,pad)+"    강화 회수 베기");
            else if(run.CampSeconds<3.2f) Hint("나팔을 드는 지휘관을 공격해 증원을 막자");
            else Hint(null);
            if(run.CampFinished)
            {
                endPanel.gameObject.SetActive(true);
                endFade.alpha=Mathf.SmoothStep(0,1,(sinceFinish-.55f)/.36f);
                verdict.text=run.CampWon?"야영지 토벌":"야영지에서 쓰러졌다";
                verdict.color=run.CampWon?Gold:new Color32(255,149,136,255);
                report.text=$"{run.CampSeconds:0.0}초    ·    처치 {run.CampKills}    ·    피격 {hits}회    ·    피해량 {dealt:0}";
                retry.text=pad?"A   다시 싸우기      Start   설정":"Enter   다시 싸우기      Esc   설정";
            }
            DrawCursor(menu || run.CampFinished);
        }
        public void Dispose(){ foreach(var art in textures) art.Dispose(); }
    }
}
