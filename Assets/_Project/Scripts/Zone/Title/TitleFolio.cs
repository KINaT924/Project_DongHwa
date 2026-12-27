using DongHwa.Common;
using DongHwa.Hub;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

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
            if(!Persistent)return;
            try
            {
                PlayerPrefs.SetInt(SeenKey,1);
                PlayerPrefs.Save();
            }
            catch(PlayerPrefsException e)
            {
                Debug.LogWarning($"[DongHwa] 카드 테이블 해금 저장 실패. 현재 실행 중에는 서장을 건너뛸 수 있습니다. {e.Message}");
            }
        }
        public bool CanSkip {get;private set;}
        public int Focus {get;private set;}
        public bool Configuring=>ledger!=null && ledger.Open;
        enum Choice { Begin, Table, Settings, Keys, Quit }
        [Header("타이틀 화면")]
        [SerializeField] internal Camera lens;
        [SerializeField] internal RectTransform root, menu, pointer;
        [SerializeField] internal Text[] labels, captions;
        internal static readonly Color DefaultInk=new Color32(186,166,141,255);
        [Tooltip("기본 글자색을 쓴 메뉴의 강조색입니다. 개별 색을 지정한 항목은 선택 중에도 그 색을 유지합니다.")]
        [SerializeField] Color selectedColor=new Color32(249,228,188,255);
        [Tooltip("카드 테이블 해금 시 첫 항목과 아래 세 항목에 더할 세로 간격")]
        [SerializeField] Vector2 unlockedOffsets=new(16,-31);

        [Header("종료 확인")]
        [SerializeField] internal RectTransform question;
        [SerializeField] internal Text quit, stay;
        [SerializeField] Color confirmColor=new Color32(221,177,109,255);

        [Header("촛불과 전환")]
        [SerializeField] internal RawImage[] glows;
        [SerializeField] internal RectTransform[] sparks;
        [SerializeField] internal Image shade;

        CampOptions options;
        GameplayInput input;
        CampMenu ledger;
        Color[] labelColors, glowColors;
        Color quitColor, stayColor, fadeColor;
        Vector3 pointerScale;
        Vector2[] positions;
        Vector3[] sizes;
        string quitText, stayText;
        bool closing;
        float clock,leaving;
        bool exitPrompt,leavingTable,stickHeld;
        Vector2 mouse;

        void ConfirmExit(bool end)
        {
            closing=end;
            quit.color=end && quitColor==DefaultInk?confirmColor:quitColor;
            stay.color=!end && stayColor==DefaultInk?confirmColor:stayColor;
            quit.text=end?$"‹  {quitText}  ›":quitText;
            stay.text=end?stayText:$"‹  {stayText}  ›";
        }

        void Awake()
        {
            Time.timeScale=1; Cursor.visible=true;Cursor.lockState=CursorLockMode.None;
            TrialJourney.Reset();
            CanSkip=reached || Persistent && PlayerPrefs.GetInt(SeenKey,0)==1;
            input=new GameplayInput(false,true);
            options=new CampOptions(input,null);

            // The scene shows the first visit. Only the unlocked row changes the spacing.
            labels[(int)Choice.Table].gameObject.SetActive(CanSkip);
            labelColors=new Color[labels.Length];
            for(int i=0;i<labels.Length;i++)
            {
                labelColors[i]=labels[i].color;
                if(CanSkip && i!=(int)Choice.Table)
                    labels[i].rectTransform.anchoredPosition+=Vector2.up*(i==0?unlockedOffsets.x:unlockedOffsets.y);
            }
            pointerScale=pointer.localScale;
            quitText=quit.text;stayText=stay.text;
            quitColor=quit.color;stayColor=stay.color;
            question.gameObject.SetActive(false);
            fadeColor=shade.color;
            shade.gameObject.SetActive(true);
            glowColors=new Color[glows.Length];
            for(int i=0;i<glows.Length;i++)
                if(glows[i])glowColors[i]=glows[i].color;
            positions=new Vector2[sparks.Length];
            sizes=new Vector3[sparks.Length];
            for(int i=0;i<sparks.Length;i++)
            {
                if(!sparks[i])continue;
                positions[i]=sparks[i].anchoredPosition;
                sizes[i]=sparks[i].localScale;
            }
            mouse=Mouse.current?.position.ReadValue()??Vector2.zero;
            Select(0);
        }

        void Select(int i)
        {
            if(i!=Focus) GameSound.Play("Step",.15f,1.29f);
            Focus=i;
            for(int j=0;j<labels.Length;j++)
            {
                labels[j].color=i==j && labelColors[j]==DefaultInk?selectedColor:labelColors[j];
                if(captions[j])captions[j].gameObject.SetActive(i==j);
            }
            pointer.SetParent(labels[i].rectTransform,false);
        }

        void Fade(float alpha)
        {
            var tint=fadeColor;
            tint.a*=alpha;
            shade.color=tint;
        }

        void Prompt(bool show)
        {
            ConfirmExit(false);
            // A diagonal used to reach the menu row must not select Quit on entry.
            var stick=Gamepad.current?.leftStick.ReadValue()??Vector2.zero;
            stickHeld=Mathf.Abs(show?stick.x:stick.y)>.35f;
            mouse=Mouse.current?.position.ReadValue()??mouse;
            exitPrompt=show;question.gameObject.SetActive(show);
            menu.gameObject.SetActive(!show);
        }
        void Update()
        {
            clock+=Time.unscaledDeltaTime;
            var amber=clock*6;
            for(int i=0;i<glows.Length;i++)
            {
                if(!glows[i])continue;
                var tint=glowColors[i];
                tint.a*=1+.40625f*Mathf.Sin(amber+i)+.25f*Mathf.Sin(amber*2.23f+i*2);
                glows[i].color=tint;
            }
            for(int i=0;i<sparks.Length;i++)
            {
                if(!sparks[i])continue;
                var pos=positions[i];
                pos.y=Mathf.Repeat(pos.y+clock*(5+i%7)+342,684)-342;
                pos.x+=Mathf.Sin(clock*.58f+i)*13;
                sparks[i].anchoredPosition=pos;
                sparks[i].localScale=sizes[i]*(.6f+.4f*Mathf.Sin(clock*1.6f+i))*Mathf.Clamp01((342-Mathf.Abs(pos.y))*.04f);
            }
            if(leaving>0)
            {
                leaving+=Time.unscaledDeltaTime;
                Fade(Mathf.SmoothStep(0,1,leaving/.52f));
                if(leaving>=.52f)
                {
                    enabled=false;
                    SceneManager.LoadScene(leavingTable?"TrialHall":"Tutorial");
                }
                return;
            }
            Fade(1-Mathf.SmoothStep(0,1,clock/.72f));
            pointer.localScale=Vector3.Scale(pointerScale,new Vector3(1+.025f*Mathf.Sin(clock*2),1,1));
            if(clock<.25f)return;
            var k=Keyboard.current;var g=Gamepad.current;var m=Mouse.current;
            bool back=k?.escapeKey.wasPressedThisFrame==true||g?.buttonEast.wasPressedThisFrame==true;
            if(Configuring)
            {
                if(ledger.Tick(back)!=CampMenu.Decision.None){menu.gameObject.SetActive(true);mouse=m?.position.ReadValue()??mouse;}
                return;
            }
            bool ok=GameplayInput.EnterPressed()||k?.spaceKey.wasPressedThisFrame==true||g?.buttonSouth.wasPressedThisFrame==true;
            bool click=m?.leftButton.wasPressedThisFrame==true;
            if(exitPrompt)
            {
                if(back){Prompt(false);return;}
                float horizontal=g?.leftStick.x.ReadValue()??0;
                if(Mathf.Abs(horizontal)<.35f)stickHeld=false;
                if(!stickHeld && Mathf.Abs(horizontal)>.6f)
                {
                    ConfirmExit(horizontal<0);
                    stickHeld=true;
                }
                if(k?.leftArrowKey.wasPressedThisFrame==true || k?.aKey.wasPressedThisFrame==true || g?.dpad.left.wasPressedThisFrame==true)ConfirmExit(true);
                if(k?.rightArrowKey.wasPressedThisFrame==true || k?.dKey.wasPressedThisFrame==true || g?.dpad.right.wasPressedThisFrame==true)ConfirmExit(false);
                if(m!=null && (click || mouse!=m.position.ReadValue()))
                {
                    mouse=m.position.ReadValue();
                    bool overQuit=RectTransformUtility.RectangleContainsScreenPoint(quit.rectTransform,mouse,lens);
                    if(overQuit || RectTransformUtility.RectangleContainsScreenPoint(stay.rectTransform,mouse,lens))
                    {ConfirmExit(overQuit);ok|=click;}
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
            if(d!=0)
            {
                int i=Focus;
                do i=(i+labels.Length+d)%labels.Length;
                while(i!=Focus && !labels[i].gameObject.activeSelf);
                Select(i);
            }
            if(m!=null && (click || mouse!=m.position.ReadValue()))
            {
                mouse=m.position.ReadValue();
                for(int i=0;i<labels.Length;i++)
                    if(labels[i].isActiveAndEnabled && RectTransformUtility.RectangleContainsScreenPoint(labels[i].rectTransform,mouse,lens))
                    {if(Focus!=i)Select(i);ok|=click;break;}
            }
            if(!ok)return;
            GameSound.Play("Deal",.4f,.89f);
            switch((Choice)Focus)
            {
                case Choice.Settings:case Choice.Keys:
                    ledger??=new CampMenu(root,options,input,true,true);
                    menu.gameObject.SetActive(false);ledger.Configure(Focus==3);break;
                case Choice.Quit:Prompt(true);break;
                default:leavingTable=Focus==1;leaving=.001f;options.Save();break;
            }
        }
        void OnDestroy()
        {
            input?.Dispose();
        }
    }
}
