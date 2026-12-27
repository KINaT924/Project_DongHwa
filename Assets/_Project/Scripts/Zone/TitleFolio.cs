using DongHwa.Common;
using DongHwa.Hub;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static DongHwa.Zone.CampUI;

namespace DongHwa.Zone
{
    // A separate entry scene keeps loading Tutorial directly useful for story tests.
    public sealed class TitleFolio : MonoBehaviour
    {
        const string SeenKey="Folio.SeenTable.1";
        static bool reached;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession()=>reached=false;
        static bool Persistent=>!Application.isEditor && !Application.isBatchMode;
        public static void SawTable()
        {
            if(reached)return;
            reached=true;
            if(Persistent){PlayerPrefs.SetInt(SeenKey,1);PlayerPrefs.Save();}
        }
        public bool CanSkip {get;private set;}
        public int Focus {get;private set;}
        public bool Configuring=>ledger!=null && ledger.Open;
        enum Choice { Begin, Table, Settings, Keys, Quit }
        readonly Text[] labels=new Text[5];
        readonly Image[] glows=new Image[3];
        readonly RectTransform[] sparks=new RectTransform[38];
        readonly Vector2[] positions=new Vector2[38];
        Canvas sheet;
        Camera lens;
        CampOptions options;
        GameplayInput input;
        CampMenu ledger;
        Text caption,quit,stay;
        bool closing;
        void ConfirmExit(bool end)
        {
            closing=end;
            quit.color=end?Gold:Muted;
            stay.color=end?Muted:Gold;
            quit.text=end?"‹  종료  ›":"종료";
            stay.text=end?"돌아가기":"‹  돌아가기  ›";
        }
        RectTransform pointer;
        Image shade;
        RunHudArt halo;
        Font type;
        float clock,leaving;
        bool exitPrompt,leavingTable,stickHeld;
        Vector2 mouse;
        RectTransform root,menu,question;
        static readonly Color Cream=new Color32(249,228,188,255);
        static readonly Color Muted=new Color32(186,166,141,255);

        Text Print(Transform parent,string text,float x,float y,float w,float h,int size,Color ink)
        {
            var label=Label(parent,text,x,y,w,h,size,ink);
            label.font=type;label.fontStyle=FontStyle.Normal;
            label.horizontalOverflow=HorizontalWrapMode.Overflow;
            label.verticalOverflow=VerticalWrapMode.Overflow;
            return label;
        }

        void Awake()
        {
            Time.timeScale=1; Cursor.visible=true;Cursor.lockState=CursorLockMode.None;
            TrialJourney.Reset();
            CanSkip=reached || Persistent && PlayerPrefs.GetInt(SeenKey,0)==1;
            gameObject.tag="MainCamera";
            lens=gameObject.AddComponent<Camera>();
            lens.orthographic=true;lens.orthographicSize=5;
            lens.clearFlags=CameraClearFlags.SolidColor;lens.backgroundColor=Color.black;
            gameObject.AddComponent<AudioListener>();
            sheet=new GameObject("Frontispiece",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler)).GetComponent<Canvas>();
            sheet.transform.SetParent(transform,false);
            sheet.renderMode=RenderMode.ScreenSpaceCamera;
            sheet.worldCamera=lens;sheet.planeDistance=5;sheet.sortingOrder=200;
            var scaler=sheet.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1280,720);
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            root=Node(sheet.transform,"Folio",0,0,1280,720);
            var cover=Node(root,"The keeper",0,0,1280,720).gameObject.AddComponent<RawImage>();
            cover.texture=Resources.Load<Texture2D>("Folio");cover.raycastTarget=false;
            type=KoreanFont.Display;
            LightCandles();
            input=new GameplayInput(false,true);
            options=new CampOptions(input,null);
            menu=Node(root,"Contents",-390,0,420,680);
            var title=Node(menu,"동화",0,159,380,253).gameObject.AddComponent<RawImage>();
            title.texture=Resources.Load<Texture2D>("ThornTitle");
            title.raycastTarget=false;
            string[] text={"이야기 시작","카드 테이블로","환경 설정","조작 설정","게임 종료"};
            int row=0;
            for(int i=0;i<text.Length;i++)
            {
                if(i==1&&!CanSkip)continue;
                float y=(CanSkip?-11:-27)-row++*47;
                labels[i]=Print(menu,text[i],0,y,265,43,24,Muted);
            }
            pointer=Node(menu,"Quill",0,0,1,1);
            foreach(int d in new[]{-1,1})
            {
                Box(pointer,"Thread",d*125,0,46,1,new Color32(163,100,58,206));
                Box(pointer,"Filigree",d*97,0,8,8,Gold).rectTransform.localRotation=Quaternion.Euler(0,0,45);
                Box(pointer,"Ruby",d*97,0,5,5,Blood).rectTransform.localRotation=Quaternion.Euler(0,0,45);
            }
            caption=Print(menu,"",0,-273,440,35,16,Muted);
            question=Border(root,"End",0,0,450,162).parent as RectTransform;
            Print(question,"이야기를 덮으시겠습니까?",0,35,420,42,24,Cream);
            quit=Print(question,"종료", -88,-31,130,42,22,Gold);
            stay=Print(question,"돌아가기",88,-31,145,42,22,Paper);
            question.gameObject.SetActive(false);
            ledger=new CampMenu(root,options,input,true,true);
            shade=Box(root,"Fade",0,0,1282,722,Color.black);
            mouse=Mouse.current?.position.ReadValue()??Vector2.zero;
            Select(0);
        }

        void LightCandles()
        {
            halo=new RunHudArt(root,"Candle",96,96);
            for(int i=0;i<96;i++)for(int j=0;j<96;j++)
            {
                float t=Mathf.Clamp01(1-Vector2.Distance(new Vector2(i,j),new Vector2(47.5f,47.5f))/48);
                halo.Pixel(i,j,new Color32(255,147,48,(byte)(t*t*255)));
            }
            halo.Apply();halo.Image.enabled=false;
            var at=new[]{new Vector2(598,328),new Vector2(548,254),new Vector2(628,176)};
            for(int i=0;i<3;i++)
            {
                var im=glows[i]=Box(root,"Flame",at[i].x,at[i].y,148,148,Color.clear);
                im.sprite=halo.Image.sprite;
            }
            var random=new System.Random(723);
            for(int i=0;i<sparks.Length;i++)
            {
                positions[i]=new Vector2(random.Next(-160,635),random.Next(-335,340));
                float w=random.Next(1,4);
                sparks[i]=Box(root,"Ash",0,0,w,w,new Color32(248,192,98,(byte)random.Next(52,148))).rectTransform;
            }
        }
        void Select(int i)
        {
            if(i!=Focus) GameSound.Play("Step",.15f,1.29f);
            Focus=i;
            for(int j=0;j<labels.Length;j++)
                if(labels[j])labels[j].color=i==j?Cream:Muted;
            pointer.anchoredPosition=labels[i].rectTransform.anchoredPosition;
            caption.text=Focus switch{
                1=>"서장을 건너뛰고 카드를 고릅니다.",
                2=>"화면과 소리, 전투 효과를 조절합니다.",
                3=>"키보드와 마우스 조작을 변경합니다.",
                _=>""};
        }
        void Prompt(bool show)
        {
            ConfirmExit(false);
            exitPrompt=show;question.gameObject.SetActive(show);
            menu.gameObject.SetActive(!show);
        }
        void Update()
        {
            clock+=Time.unscaledDeltaTime;
            var amber=clock*6;
            for(int i=0;i<3;i++)glows[i].color=new Color(1,1,1,.16f+.065f*Mathf.Sin(amber+i)+.04f*Mathf.Sin(amber*2.23f+i*2));
            for(int i=0;i<sparks.Length;i++)
            {
                var pos=positions[i];
                pos.y=Mathf.Repeat(pos.y+clock*(5+i%7)+342,684)-342;
                pos.x+=Mathf.Sin(clock*.58f+i)*13;
                sparks[i].anchoredPosition=pos;
                sparks[i].localScale=Vector3.one*(.6f+.4f*Mathf.Sin(clock*1.6f+i))*Mathf.Clamp01((342-Mathf.Abs(pos.y))*.04f);
            }
            if(leaving>0)
            {
                leaving+=Time.unscaledDeltaTime;
                shade.color=new Color(0,0,0,Mathf.SmoothStep(0,1,leaving/.52f));
                if(leaving>=.52f)
                {
                    enabled=false;
                    SceneManager.LoadScene(leavingTable?"TrialHall":"Tutorial");
                }
                return;
            }
            shade.color=new Color(0,0,0,1-Mathf.SmoothStep(0,1,clock/.72f));
            pointer.localScale=new Vector3(1+.025f*Mathf.Sin(clock*2),1,1);
            if(clock<.25f)return;
            var k=Keyboard.current;var g=Gamepad.current;var m=Mouse.current;
            bool back=k?.escapeKey.wasPressedThisFrame==true||g?.buttonEast.wasPressedThisFrame==true;
            if(ledger.Open)
            {
                if(ledger.Tick(back)!=CampMenu.Decision.None){menu.gameObject.SetActive(true);mouse=m?.position.ReadValue()??mouse;}
                return;
            }
            bool ok=k?.enterKey.wasPressedThisFrame==true||k?.spaceKey.wasPressedThisFrame==true||g?.buttonSouth.wasPressedThisFrame==true;
            bool click=m?.leftButton.wasPressedThisFrame==true;
            if(exitPrompt)
            {
                if(back){Prompt(false);return;}
                if(k?.leftArrowKey.wasPressedThisFrame==true || k?.aKey.wasPressedThisFrame==true || g?.dpad.left.wasPressedThisFrame==true)ConfirmExit(true);
                if(k?.rightArrowKey.wasPressedThisFrame==true || k?.dKey.wasPressedThisFrame==true || g?.dpad.right.wasPressedThisFrame==true)ConfirmExit(false);
                if(m!=null && (click || mouse!=m.position.ReadValue()))
                {
                    mouse=m.position.ReadValue();
                    if(RectTransformUtility.ScreenPointToLocalPointInRectangle(question,mouse,lens,out var pt)
                        && Mathf.Abs(pt.y+31)<23 && Mathf.Abs(Mathf.Abs(pt.x)-88)<76)
                    {ConfirmExit(pt.x<0);ok|=click;}
                }
                if(ok){if(closing)Application.Quit();else Prompt(false);}
                return;
            }
            if(back){Prompt(true);return;}
            float axis=g?.leftStick.y.ReadValue()??0;
            int d=k?.downArrowKey.wasPressedThisFrame==true||k?.sKey.wasPressedThisFrame==true||g?.dpad.down.wasPressedThisFrame==true ? 1 :
                k?.upArrowKey.wasPressedThisFrame==true||k?.wKey.wasPressedThisFrame==true||g?.dpad.up.wasPressedThisFrame==true ? -1:0;
            if(!stickHeld && Mathf.Abs(axis)>.6f){d=axis>0?-1:1;stickHeld=true;}
            if(Mathf.Abs(axis)<.35f)stickHeld=false;
            if(d!=0){int i=(Focus+5+d)%5;if(!labels[i])i+=d;Select(i);}
            if(m!=null && (click || mouse!=m.position.ReadValue()))
            {
                mouse=m.position.ReadValue();
                for(int i=0;i<labels.Length;i++)
                    if(labels[i] && RectTransformUtility.RectangleContainsScreenPoint(labels[i].rectTransform,mouse,lens))
                    {if(Focus!=i)Select(i);ok|=click;break;}
            }
            if(!ok)return;
            GameSound.Play("Deal",.4f,.89f);
            switch((Choice)Focus)
            {
                case Choice.Settings:case Choice.Keys:
                    menu.gameObject.SetActive(false);ledger.Configure(Focus==3);break;
                case Choice.Quit:Prompt(true);break;
                default:leavingTable=Focus==1;leaving=.001f;options.Save();break;
            }
        }
        void OnDestroy()
        {
            input?.Dispose();halo?.Dispose();
        }
    }
}
