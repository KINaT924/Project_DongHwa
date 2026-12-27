using DongHwa.Common;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static DongHwa.Zone.CampUI;

namespace DongHwa.Zone
{
    // One reader owns this spread from the end of the last strike until scene load.
    internal sealed class DemoEnding : System.IDisposable
    {
        internal enum Action { None, Retry, Title, Quit }
        readonly Canvas canvas;
        readonly RectTransform root;
        SwordFarewell farewell;
        readonly Image dim;
        readonly CanvasGroup results;
        readonly RectTransform prompt;
        readonly Image[] buttons=new Image[5];
        readonly Text[] captions=new Text[5];
        readonly Text hint;
        readonly float start;
        Vector2 mouse;
        bool armed, stickHeld, gamepad, sounded;
        int focus;
        const float Reveal=5.65f;
        public bool Ready {get;private set;}
        public bool Confirming=>prompt.gameObject.activeSelf;
        public int Focus=>focus;

        public DemoEnding(Canvas canvas,string title,string blade,string form,int rooms,int? total,Player player,int weapon)
        {
            this.canvas=canvas;
            gamepad=player.UsingGamepad;
            start=Time.time;
            root=Node(canvas.transform,"Demo ending",0,0,1280,720);
            farewell=new SwordFarewell(player,weapon);
            dim=Box(root,"Twilight",0,0,1280,720,Color.clear);
            var page=Node(root,"Results",0,0,1280,720);
            results=page.gameObject.AddComponent<CanvasGroup>();
            results.alpha=0;
            var panel=Border(page,"Story complete",0,0,850,542);
            var crest=Node(panel,"Crown",0,252,386,97).gameObject.AddComponent<RawImage>();
            crest.texture=Resources.Load<Texture2D>("VelvetCrests");
            crest.uvRect=VelvetInk.Cell(0,1,2);
            crest.raycastTarget=false;
            Print(panel,"제 1 장     ·     데모 완료",0,173,19,Gold);
            VelvetInk.Rule(panel,173,128,102);
            Print(panel,title,0,112,48,Paper);
            Print(panel,"첫 번째 이야기가 끝났습니다.    남은 두 이야기와 마지막 시련은 본편에서 이어집니다.",0,60,17,Dull);
            string[] names={"선택한 검","마지막 일격","클리어한 방","누적 완료"};
            string[] values={blade,form,rooms+"개",total.HasValue?total.Value+"회":"저장 실패"};
            for(int i=0;i<4;i++)
            {
                int x=(2*i-3)*92;
                if(i!=0)Box(panel,"Divider",x-92,-30,1,58,Tin);
                Print(panel,names[i],x,0,17,Gold);
                Print(panel,values[i],x,-45,values[i].Length>=8?20:24,i==3&&!total.HasValue ?
                    new Color32(255,139,112,255) : Paper);
            }
            for(int i=0;i<2;i++)Box(panel,"Rule",0,30-i*119,724,1,Tin);
            Button(panel,0,"재도전",-236,-154);
            Button(panel,1,"타이틀",0,-154);
            Button(panel,2,"종료",236,-154);
            hint=Print(panel,"",0,-217,16,Dull);
            prompt=Node(root,"Confirm exit",0,0,1280,720);
            Box(prompt,"Shadow",0,0,1280,720,new Color(0,0,0,.79f));
            var question=Border(prompt,"Close book",0,0,570,258);
            Print(question,"게임을 종료하시겠습니까?",0,51,26,Paper);
            Button(question,3,"종료",-116,-41);
            Button(question,4,"돌아가기",116,-41);
            prompt.gameObject.SetActive(false);
            mouse=Mouse.current?.position.ReadValue()??Vector2.zero;
            Select(0);
        }

        static Text Print(Transform parent,string words,float x,float y,int size,Color tint)
        {
            var label=Label(parent,words,x,y,760,64,size,tint);
            label.fontStyle=FontStyle.Normal;
            label.horizontalOverflow=HorizontalWrapMode.Overflow;
            label.verticalOverflow=VerticalWrapMode.Overflow;
            return label;
        }

        void Button(Transform parent,int id,string title,float x,float y)
        {
            var frame=Box(parent,"Option "+id,x,y,214,58,Tin);
            buttons[id]=Box(frame.transform,"Inset",0,0,210,54,Ink);
            captions[id]=Print(buttons[id].transform,title,0,1,23,Paper);
            captions[id].rectTransform.sizeDelta=new Vector2(190,50);
            foreach(int side in new[]{-1,1})
                Box(buttons[id].transform,"Rivet",side*90,0,5,5,Gold).rectTransform.localRotation=Quaternion.Euler(0,0,45);
        }

        void Select(int id)
        {
            if(focus!=id)GameSound.Play("Step",.15f,1.2f);
            focus=id;
            for(int i=0;i<buttons.Length;i++)
            {
                bool active=i==id;
                buttons[i].transform.parent.GetComponent<Image>().color=active?Gold:Tin;
                buttons[i].color=active?new Color32(121,24,43,255):new Color32(21,30,36,255);
                captions[i].color=active?Color.white:Paper;
            }
            hint.text=gamepad?"방향 패드    선택          A    확인":
                "←  →    선택          Enter    확인          마우스 클릭";
        }

        void Question(bool show)
        {
            prompt.gameObject.SetActive(show);
            Select(show?4:2);
            armed=false;
        }

        public Action Tick()
        {
            var area=((RectTransform)root.parent).rect;
            root.localScale=Vector3.one*Mathf.Min(area.width/1280,area.height/720);
            float t=Time.time-start;
            if(farewell!=null)
            {
                farewell.Draw(t);
                if(t>=Reveal)
                {
                    farewell.Dispose();
                    farewell=null;
                }
            }
            float reveal=Mathf.SmoothStep(0,1,(t-Reveal)/.8f);
            dim.color=new Color(.016f,.009f,.04f,reveal*.58f);
            results.alpha=reveal;
            results.transform.localPosition=Vector3.down*Mathf.Round(14*(1-reveal));
            if(!sounded && t>=Reveal){sounded=true;GameSound.Play("Deal",.35f,.8f);}
            if(t<Reveal+1.05f)return Action.None;
            var k=Keyboard.current;
            var p=Gamepad.current;
            var m=Mouse.current;
            var axis=p?.leftStick.ReadValue()??Vector2.zero;
            float stick=Mathf.Abs(axis.x)>Mathf.Abs(axis.y)?axis.x:-axis.y;
            // No click-through from combat, including a held confirm at a prompt boundary.
            if(!armed)
            {
                if(k?.enterKey.isPressed==true || k?.numpadEnterKey.isPressed==true ||
                    k?.spaceKey.isPressed==true || p?.buttonSouth.isPressed==true ||
                    m?.leftButton.isPressed==true)return Action.None;
                mouse=m?.position.ReadValue()??mouse;
                stickHeld=Mathf.Abs(stick)>.35f;
                armed=Ready=true;
                return Action.None;
            }
            bool back=k?.escapeKey.wasPressedThisFrame==true||p?.buttonEast.wasPressedThisFrame==true;
            if(back)
            {
                if(Confirming)Question(false);
                else Select(0);
                return Action.None;
            }
            bool padOk=p?.buttonSouth.wasPressedThisFrame==true;
            bool ok=padOk||GameplayInput.EnterPressed(true)||k?.spaceKey.wasPressedThisFrame==true;
            int dir=0;
            bool prev=p?.dpad.left.wasPressedThisFrame==true || p?.dpad.up.wasPressedThisFrame==true;
            bool next=p?.dpad.right.wasPressedThisFrame==true || p?.dpad.down.wasPressedThisFrame==true;
            if(prev || k?.leftArrowKey.wasPressedThisFrame==true || k?.aKey.wasPressedThisFrame==true ||
               k?.upArrowKey.wasPressedThisFrame==true || k?.wKey.wasPressedThisFrame==true)dir=-1;
            if(next || k?.rightArrowKey.wasPressedThisFrame==true || k?.dKey.wasPressedThisFrame==true ||
               k?.downArrowKey.wasPressedThisFrame==true || k?.sKey.wasPressedThisFrame==true)dir=1;
            if(Mathf.Abs(stick)<.35f)stickHeld=false;
            bool tilt=!stickHeld && Mathf.Abs(stick)>.6f;
            if(tilt){dir=stick>0?1:-1;stickHeld=true;}
            int first=Confirming?3:0,count=Confirming?2:3;
            if(dir!=0)
            {
                gamepad=prev||next||tilt;
                Select(first+(focus-first+dir+count)%count);
            }
            bool click=m?.leftButton.wasPressedThisFrame==true;
            if(m!=null && (click || mouse!=m.position.ReadValue()))
            {
                mouse=m.position.ReadValue();
                var cam=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
                for(int i=first;i<first+count;i++)
                    if(RectTransformUtility.RectangleContainsScreenPoint((RectTransform)buttons[i].transform.parent,mouse,cam))
                    {gamepad=false;Select(i);ok|=click;break;}
            }
            if(!ok)return Action.None;
            GameSound.Play("Deal",.32f,.93f);
            switch(focus)
            {
                case 0:return Action.Retry;
                case 1:return Action.Title;
                case 2:Question(true);break;
                case 3:return Action.Quit;
                case 4:Question(false);break;
            }
            return Action.None;
        }

        public void Dispose()
        {
            farewell?.Dispose();
            if(root)Object.Destroy(root.gameObject);
        }
    }
}
