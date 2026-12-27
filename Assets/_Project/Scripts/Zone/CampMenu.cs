using DongHwa.Common;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static DongHwa.Zone.CampUI;

namespace DongHwa.Zone
{
    static class CampUI
    {
        public static readonly Color Ink=new Color32(14,13,18,228), Tin=new Color32(83,63,49,224),
            Paper=new Color32(246,230,200,255), Gold=new Color32(221,177,109,255), Jade=new Color32(143,212,200,255),
            Blood=new Color32(177,34,46,255), Dull=new Color32(196,168,152,255);
        public static RectTransform Node(Transform parent,string title,float x,float y,float w,float h)
        {
            var rt=new GameObject(title,typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent,false);
            rt.sizeDelta=new Vector2(w,h);
            rt.anchoredPosition=new Vector2(x,y);
            return rt;
        }
        public static Image Box(Transform parent,string name,float x,float y,float w,float h,Color c)
        {
            var image=Node(parent,name,x,y,w,h).gameObject.AddComponent<Image>();
            image.raycastTarget=false;
            image.color=c;
            return image;
        }
        public static RectTransform Border(Transform parent,string name,float x,float y,float w,float h)
        {
            var line=Node(parent,name,x,y,w,h);
            VelvetBinding.Fit(line);
            return Node(line,"Velvet",0,0,w-3,h-3);
        }
        public static Text Label(Transform parent,string s,float x,float y,float w,float h,int size,Color color,TextAnchor align=TextAnchor.MiddleCenter)
        {
            var t=Node(parent,"Text",x,y,w,h).gameObject.AddComponent<Text>();
            t.font=size>=26?KoreanFont.Display:KoreanFont.Get(size);
            t.rectTransform.sizeDelta = new Vector2(Mathf.Ceil(w/2)*2,Mathf.Ceil(h/2)*2);
            t.fontSize=size;
            t.fontStyle=FontStyle.Bold;
            t.raycastTarget=false;
            t.alignment=align;
            t.color=color;
            t.text=s;
            var shade=t.gameObject.AddComponent<Shadow>();
            shade.effectColor=new Color(0,0,0,.92f);
            shade.effectDistance=new Vector2(1,-1);
            return t;
        }
        public static void Width(RectTransform rect,float amount)
        {
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,Mathf.Max(.01f,amount));
        }
    }

    sealed class CampMenu
    {
        public enum Decision { None, Close, Retry, Quit }
        readonly CampOptions config;
        readonly GameplayInput inputs;
        readonly RectTransform veil;
        readonly Text title,hint;
        readonly Text[] keys=new Text[12],values=new Text[12];
        readonly Image[] buttons=new Image[12];
        readonly Canvas canvas;
        int page,selected,editing=-1,count;
        readonly bool woods;
        Vector2 last;
        int heldDirection;
        float repeatAt;
        public bool Open => veil && veil.gameObject.activeSelf;

        readonly bool front;
        bool cottage,padMode;
        readonly Image[] selectors=new Image[12];
        int MainRow(int index)=>cottage && index>0?index+1:index;
        public void EnterForest(RectTransform parent)
        {
            cottage=false;
            veil.SetParent(parent,false);
        }
        readonly RectTransform panel,reference;
        readonly Text exchange;
        public CampMenu(CampHud hud,CampOptions options,GameplayInput controls,bool forest=false)
            :this(hud.Root,options,controls,forest,false) {}

        public CampMenu(RectTransform root,CampOptions options,GameplayInput controls,bool forest,bool front,bool cottage=false)
        {
            this.front=front;
            this.cottage=cottage;
            config=options; inputs=controls; woods=forest;
            canvas=root.GetComponentInParent<Canvas>();
            veil=Box(root,"Pause",0,0,1280,720,new Color32(4,3,10,188)).rectTransform;
            panel=Border(veil,"Camp ledger",0,0,574,630);
            reference=Border(veil,"Forest controls",305,0,462,630);
            Label(reference,"숲에서",0,266,430,48,28,Gold);
            string[] actions={"무기 선택","줍기 · 문 열기","기술 교체","유물 가방","전체 지도","일시정지"};
            string[] commands={"Z  X  C     /     LB","F     /     RB","","Tab     /     보기","M     /     RS","Esc     /     Start"};
            for(int i=0;i<actions.Length;i++)
            {
                int y=195-i*49;
                Label(reference,actions[i],-108,y,150,32,18,Paper,TextAnchor.MiddleLeft);
                var key=Label(reference,commands[i],87,y,195,32,18,Gold,TextAnchor.MiddleRight);
                if(i==2)exchange=key;
                Box(reference,"Rule",0,y-24,372,1,Tin);
            }
            Label(reference,"게임패드",0,-127,410,36,21,Gold);
            Label(reference,"왼쪽 스틱  이동     ·     오른쪽 스틱  조준\nX  공격     ·     Y  기술     ·     A  구르기\nB  패링 / 후방 회피     ·     십자키 ←  동화",0,-199,424,112,17,Paper).lineSpacing=1.35f;
            Label(reference,"기술은 전투를 마친 뒤 교체할 수 있습니다.",0,-267,421,36,16,Dull);
            title=Label(panel,"",0,267,510,48,28,Gold);
            for(int i=0;i<buttons.Length;i++)
            {
                buttons[i]=Box(panel,"Menu row",0,209-40*i,499,36,Tin);
                var seal=selectors[i]=Box(buttons[i].transform,"Selector",-237,0,8,8,Gold);
                seal.rectTransform.localRotation=Quaternion.Euler(0,0,45);
                Box(seal.transform,"Stone",0,0,4,4,Blood);
                keys[i]=Label(buttons[i].transform,"",-118,0,211,32,19,Paper,TextAnchor.MiddleLeft);
                values[i]=Label(buttons[i].transform,"",98,0,250,32,18,Dull,TextAnchor.MiddleRight);
            }
            hint=Label(panel,"",0,-263,520,70,16,Dull);
            veil.gameObject.SetActive(false);
        }
        public void Show()
        {
            padMode=Gamepad.current?.startButton.wasPressedThisFrame==true || Gamepad.current?.buttonSouth.wasPressedThisFrame==true;
            veil.SetAsLastSibling();
            veil.gameObject.SetActive(true);
            last=Mouse.current?.position.ReadValue()??Vector2.zero;
            Page(0);
        }
        public void Configure(bool keysOnly){Show();Page(keysOnly?2:1);}
        void Page(int next)
        {
            selected=0;
            editing=-1;
            page=next;
            heldDirection=0;
            float height=page==0?458:page==3?274:630;
            var line=(RectTransform)panel.parent;
            bool guide=page==2 && woods;
            line.anchoredPosition=guide?Vector2.left*244:Vector2.zero;
            reference.parent.gameObject.SetActive(guide);
            // The gilt border follows the height of the current spread.
            line.sizeDelta=new Vector2(line.sizeDelta.x,height);
            panel.sizeDelta=line.sizeDelta-Vector2.one*3;
            title.rectTransform.anchoredPosition=Vector2.up*(height*.5f-49);
            hint.rectTransform.anchoredPosition=Vector2.down*(height*.5f-52);
            count=page==3?2:page==0?(cottage?4:5):page==1?CampOptions.SettingCount+1:config.Count+2;
            title.text=page==3?"이번 도전을 포기할까요?":page==0?(cottage?"빨간 망토의 오두막":woods?"빨간 망토의 숲":"버려진 사냥꾼의 야영지"):page==1?"환경 설정":"키 설정";
            for(int i=0;i<buttons.Length;i++)
            {
                buttons[i].gameObject.SetActive(i<count);
                if(i>=count) continue;
                var rect=buttons[i].rectTransform;
                rect.anchoredPosition=new Vector2(0,(count-1-2*i)*(page==0?29:page==3?24:20));
                keys[i].text=page==3 ? (i==0?"계속하기":"포기하고 타이틀로") : page==0 ? MainRow(i) switch {0=>"계속하기",1=>woods?"숲 지도":"다시 싸우기",2=>"환경 설정",3=>"키 설정",_=>woods?"타이틀로 돌아가기":"종료"} :
                    i==count-1?"뒤로":page==2 && i==config.Count?"기본값 복원":config.Name(i,page==2);
            }
            Hint();
            Refresh();
        }
        void Hint()
        {
            hint.text=page==3 ? "이번 도전에서 얻은 유물과 강화는 사라집니다." : page==0 ? (cottage?"Esc   계속하기":woods?"Esc   계속하기     ·     M   숲 지도":"Esc   계속하기     ·     F5   다시 싸우기") :
                page==1 ? "←  →   설정 변경     ·     Esc   뒤로"+(Application.isEditor?"\n해상도와 프레임 제한은 Windows 실행본에서 적용됩니다.":"") :
                "항목을 선택한 뒤 원하는 키를 누르세요.     Esc   취소";
            if(padMode)
            {
                if(page==0)hint.text=woods&&!cottage ? "B   계속하기     ·     RS   숲 지도" : "B   계속하기";
                if(page==1)hint.text="십자키 좌우   설정 변경     ·     B   뒤로";
                if(page==2)hint.text="키보드와 마우스의 키만 바꿀 수 있습니다.     B   취소";
            }
            hint.color=Dull;
        }
        void Refresh()
        {
            if(page==2 && woods)exchange.text=config.SwapKey+"     /     LB";
            for(int i=0;i<count;i++)
            {
                bool chosen=i==selected;
                buttons[i].color=chosen ? new Color32(106,35,39,220) : new Color32(46,38,37,(byte)(i%2==0?100:0));
                selectors[i].gameObject.SetActive(chosen);
                keys[i].color=chosen?Gold:Paper;
                values[i].color=chosen?Paper:Dull;
                values[i].text=page==3 ? (chosen?(padMode?"A":"Enter"):"") : page==0 ? MainRow(i) switch {0=>padMode?"B":"Esc",1=>woods?(padMode?"RS":"M"):"F5",2 or 3=>"›",_=>""} : i==count-1 ? (padMode?"B":"Esc") :
                    page==1 ? (chosen?"‹   ":"")+config.Value(i)+(chosen?"   ›":"") :
                    i==config.Count?"":editing==i?"입력 대기":config.Label(i);
            }
        }
        Decision Close(Decision result)
        {
            veil.gameObject.SetActive(false);
            config.Save();
            return result;
        }
        public Decision Tick(bool escape)
        {
            var k=Keyboard.current;
            var g=Gamepad.current;
            var m=Mouse.current;
            bool Pad(UnityEngine.InputSystem.Controls.ButtonControl b) => b?.wasPressedThisFrame==true;
            bool cancel=escape||Pad(g?.buttonEast);
            bool wasPad=padMode;
            if(k?.anyKey.wasPressedThisFrame==true || Pad(m?.leftButton))padMode=false;
            else if(Pad(g?.buttonSouth)||Pad(g?.buttonEast)||g!=null &&
                (g.dpad.ReadValue().sqrMagnitude>.34f || g.leftStick.ReadValue().sqrMagnitude>.34f))padMode=true;
            if(wasPad!=padMode){ Hint(); Refresh(); }
            if(editing>=0)
            {
                if(cancel) {editing=-1;Hint();Refresh();return Decision.None;}
                string path=null;
                if(k!=null) foreach(var key in k.allKeys) if(Pad(key)) {path="<Keyboard>/"+key.name;break;}
                if(m!=null) foreach(var b in new[]{m.leftButton,m.rightButton,m.middleButton,m.backButton,m.forwardButton})
                    if(Pad(b)) {path="<Mouse>/"+b.name;break;}
                if(path!=null)
                {
                    if(config.Bind(editing,path)) {editing=-1;Hint();}
                    else {hint.text="이미 사용 중이거나 지정할 수 없는 키입니다.     Esc   취소";hint.color=Gold;}
                    Refresh();
                }
                return Decision.None;
            }
            if(!front && !woods && Pad(k?.f5Key)) return Close(Decision.Retry);
            if(!front && woods && !cottage && page==0 && (Pad(k?.mKey) || Pad(g?.rightStickButton)))
                return Close(Decision.Retry);
            if(cancel)
            {
                if(front || page==0) return Close(Decision.Close);
                Page(0);return Decision.None;
            }
            bool click=Pad(m?.leftButton);
            int change=(Pad(k?.rightArrowKey)||Pad(g?.dpad.right)?1:0)-(Pad(k?.leftArrowKey)||Pad(g?.dpad.left)?1:0);
            int n=(Pad(k?.downArrowKey)||Pad(g?.dpad.down)?1:0)-(Pad(k?.upArrowKey)||Pad(g?.dpad.up)?1:0);
            float stick=g?.leftStick.y.ReadValue()??0;
            int direction=stick>.58f?-1:stick<-.58f?1:0;
            if(direction!=0 && (direction!=heldDirection || Time.unscaledTime>=repeatAt))
            {
                if(n==0)n=direction;
                repeatAt=Time.unscaledTime+(direction==heldDirection?.135f:.37f);
            }
            heldDirection=direction;
            int previous=selected;
            selected=(selected+count+n)%count;
            if(m!=null && (last!=m.position.ReadValue() || click))
            {
                last=m.position.ReadValue();
                bool over=false;
                for(int i=0;i<count;i++)
                {
                    var cam=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
                    if(!RectTransformUtility.RectangleContainsScreenPoint(buttons[i].rectTransform,last,cam)) continue;
                    selected=i;over=true;
                    if(click && page==1 && RectTransformUtility.ScreenPointToLocalPointInRectangle(buttons[i].rectTransform,last,cam,out var pt))
                        change=pt.x<0?-1:1;
                    break;
                }
                click &= over;
            }
            bool ok=click||inputs["Interact"].WasPressedThisFrame()||Pad(g?.buttonSouth)||Pad(k?.enterKey);
            if(ok || change!=0 && page==1 && selected<count-1)
            {
                GameSound.Play("Deal",.22f,1.14f);
                if(page==0)
                {
                    int row=MainRow(selected);
                    if(row==0)return Close(Decision.Close);
                    if(row==1)return Close(Decision.Retry);
                    if(row==4 && woods){Page(3);return Decision.None;}
                    if(row==4)return Close(Decision.Quit);
                    Page(row-1);
                }
                else if(page==3)return Close(selected==0?Decision.Close:Decision.Quit);
                else if(selected==count-1) {if(front)return Close(Decision.Close);Page(0);}
                else if(page==1) config.Change(selected,change==0?1:change);
                else if(selected==config.Count) config.ResetKeys();
                else editing=selected;
            }
            if(ok || selected!=previous || change!=0) Refresh();
            return Decision.None;
        }
    }
}
