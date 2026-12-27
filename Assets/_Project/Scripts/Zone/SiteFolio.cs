using DongHwa.Common;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static DongHwa.Zone.CampUI;

namespace DongHwa.Zone
{
    // Lives alongside the camp HUD so a pause never obscures the decision.
    sealed class SiteFolio
    {
        readonly RectTransform page,veil;
        readonly Canvas canvas;
        readonly Text title,caption,purse,legend,detail;
        readonly RectTransform[] panels=new RectTransform[2];
        readonly RawImage[] symbols=new RawImage[2];
        readonly Text[] headers=new Text[2], lines=new Text[2],links=new Text[2];
        readonly Image[] rules=new Image[2],stones=new Image[2];
        readonly Texture2D steel,tokens,forgeCloth,places;
        readonly RawImage cloth;
        readonly Image[] glaze=new Image[2];
        readonly CanvasGroup opacity;
        readonly RectTransform back;
        Vector2 pointer;
        float opened,notice;
        bool pad,smith,afford,axisHeld;
        public bool Visible=>veil.gameObject.activeSelf;
        public int Focus {get;private set;}

        public SiteFolio(RectTransform root)
        {
            canvas=root.GetComponentInParent<Canvas>();
            var shade=Box(root.parent,"Site shade",0,0,0,0,new Color32(8,5,11,240));
            shade.raycastTarget=false;
            veil=shade.rectTransform;
            veil.anchorMin=Vector2.zero;
            veil.anchorMax=Vector2.one;
            veil.offsetMin=veil.offsetMax=Vector2.zero;
            page=Node(veil,"Forest folio",0,0,1280,720);
            opacity=page.gameObject.AddComponent<CanvasGroup>();
            cloth=page.gameObject.AddComponent<RawImage>();
            forgeCloth=Resources.Load<Texture2D>("VesperCloth");
            places=Resources.Load<Texture2D>("VelvetPlaces");
            cloth.raycastTarget=false;
            tokens=Resources.Load<Texture2D>("VesperTokens");
            steel=Resources.Load<Texture2D>("VesperSteel");
            caption=Label(page,"",0,286,650,40,18,Dull);
            title=Label(page,"",0,228,780,72,42,Paper);
            detail=Label(page,"",0,157,980,64,21,Gold);
            for(int i=0;i<2;i++)
            {
                var p=panels[i]=Node(page,"Offer",i==0?-219:219,-29,397,303);
                glaze[i]=Box(p,"Underlay",0,-2,365,293,Color.clear);
                rules[i]=Box(p,"Fillet",0,145,365,1,Tin);
                Box(p,"Bottom",0,-149,365,1,Tin);
                var emblem=symbols[i]=Node(p,"Emblem",0,62,134,134).gameObject.AddComponent<RawImage>();
                emblem.raycastTarget=false;
                headers[i]=Label(p,"",0,-34,390,42,28,Paper);
                lines[i]=Label(p,"",0,-98,395,72,20,Paper);
                links[i]=Label(p,"",0,-101,390,76,17,Jade);
                links[i].resizeTextForBestFit=true;
                links[i].resizeTextMinSize=14;
                links[i].resizeTextMaxSize=17;
                var stone=stones[i]=Box(p,"Seal",0,-149,11,11,Gold);
                stone.rectTransform.localRotation=Quaternion.Euler(0,0,45);
            }
            purse=Label(page,"",0,-225,940,45,20,Gold);
            legend=Label(page,"",0,-294,660,44,18,Jade);
            back=Box(page,"Cancel",427,-292,158,46,new Color32(14,11,17,184)).rectTransform;
            Label(back,"돌아가기",0,0,152,40,18,Paper);
            Hide();
        }

        internal void Show(ZoneRun run,Player player)
        {
            var field=run.Camp;
            var site=field.Site;
            pad=player.UsingGamepad;
            smith=site==ForestSite.Forge;
            cloth.texture=smith?forgeCloth:places;
            int row=site switch { ForestSite.Cottage=>0,ForestSite.Abattoir=>1,_=>2 };
            cloth.uvRect=smith?new Rect(0,0,1,1):new Rect(0,(2-row)/3f+.002f,1,1f/3-.004f);
            afford=!smith || run.Rewards.Gold>=ForgeArts.Price(field.Smith);
            caption.text=run.Map.Rooms[run.RoomIndex].RegionName+"      /      "+player.BladeName+
                (smith && player.Engraving!=""?"      /      "+player.Engraving:"");
            title.text=site switch{
                ForestSite.Forge=>field.Smith==0?"숯불 아래의 대장간":"잿빛 심장의 대장간",
                ForestSite.Cottage=>"할머니의 집",ForestSite.Abattoir=>"핏빛 도축장",_=>"잊힌 공동묘지"};
            detail.text=site switch{
                ForestSite.Forge=>"“쇠가 식기 전에 골라라. 한 자루에 새길 수 있는 흔적은 둘뿐이다.”",
                ForestSite.Cottage=>"문 안쪽에서 내 목소리가 들렸다.   “할머니, 저예요. 문 좀 열어 주세요.”",
                ForestSite.Abattoir=>"도마에 칼끝으로 새긴 글귀가 있다.   ‘놈들이 몰려들면 사슬을 당겨.’",
                _=>"묘비마다 같은 이름이 적혀 있다. 종에 묶인 붉은 실이 먼저 흔들렸다."};
            bool preview=smith && player.Engraving!="";
            for(int i=0;i<2;i++)
            {
                symbols[i].rectTransform.anchoredPosition=new Vector2(0,preview?95:62);
                symbols[i].rectTransform.sizeDelta=Vector2.one*(preview?86:134);
                headers[i].rectTransform.anchoredPosition=new Vector2(0,preview?28:-34);
                lines[i].rectTransform.anchoredPosition=new Vector2(0,preview?-24:-98);
                lines[i].fontSize=preview?18:20;
                links[i].text="";
            }
            if(preview)detail.text=Resonance.Condition(player.BladeStyle)+"    /    공명 6초    ·    "+Resonance.Technique(player.BladeStyle);
            if(smith)
            {
                for(int i=0;i<2;i++)
                {
                    var art=run.ForgeOption(i);
                    var pos=(int)art;
                    symbols[i].texture=steel;
                    symbols[i].uvRect=new Rect(pos%4*.25f,(2-pos/4)/3f,.25f,1f/3);
                    headers[i].text=ForgeArts.Name(art);
                    lines[i].text=ForgeArts.Effect(art);
                    int pair=player.PreviewPair(art);
                    if(pair>=0)links[i].text="공명   ·   "+Resonance.Name(pair)+"\n"+Resonance.Effect(pair);
                }
                int cost=ForgeArts.Price(field.Smith);
                purse.text=$"보유 {run.Rewards.Gold} 골드     /     각성 비용 {cost} 골드"+
                    (afford?"     ·     이곳에서는 한 번만 새긴다":$"     ·     {cost-run.Rewards.Gold} 골드 부족");
            }
            else
            {
                bool active=!run.Open;
                switch(site)
                {
                    case ForestSite.Cottage:
                        float bread=Mathf.Min(18,player.MaxHp+6-player.Hp);
                        Story("창가의 빵을 먹는다",$"최대 체력 +6\n체력 {bread:0.#} 회복   (최대 18)","바구니를 뒤진다","동전 주머니를 챙긴다.\n골드 +15",0,1);
                        break;
                    case ForestSite.Abattoir:
                        Story("사슬을 당긴다",active?"현재 무리에 피해 32\n레어 검술서가 떨어진다.":"갈고리에 걸린 레어 검술서를\n바닥에 떨어뜨린다.",
                            "사냥꾼의 몫을 챙긴다","피에 젖은 동전을 꺼낸다.\n골드 +20",2,3);
                        break;
                    default:
                        Story("종을 울린다",active?"현재 무리를 2초간 묶는다.\n유품 하나를 드러낸다.":"종 아래에 묻힌\n유품 하나를 드러낸다.",
                            "이름을 불러 준다",player.Hp>=player.MaxHp?"이미 체력이 가득 찼다.":$"체력 {Mathf.Min(24,player.MaxHp-player.Hp):0.#} 회복   (최대 24)",4,5);
                        break;
                }
                purse.text=$"체력 {player.Hp:0} / {player.MaxHp:0}      ·      보유 {run.Rewards.Gold} 골드      ·      한 번만 선택할 수 있다";
            }
            veil.SetAsLastSibling();
            veil.gameObject.SetActive(true);
            Fit();
            opened=Time.unscaledTime;
            notice=0;
            axisHeld=true;
            opacity.alpha=.94f;
            pointer=Mouse.current?.position.ReadValue()??Vector2.zero;
            Focus=0;
            Highlight();
            GameSound.Play("Draw",.44f,.89f);
        }

        void Story(string left,string a,string right,string b,int one,int two)
        {
            for(int i=0;i<2;i++)
            {
                int k=i==0?one:two;
                symbols[i].texture=tokens;
                symbols[i].uvRect=new Rect(k%3/3f,(1-k/3)*.5f,1f/3,.5f);
                headers[i].text=i==0?left:right;
                lines[i].text=i==0?a:b;
            }
        }

        void Highlight()
        {
            for(int i=0;i<2;i++)
            {
                bool sel=i==Focus;
                glaze[i].color=sel?new Color32(134,80,41,20):new Color32(3,5,12,45);
                rules[i].color=stones[i].color=headers[i].color=sel?Gold:Dull;
                lines[i].color=sel?Paper:Dull;
                symbols[i].color=sel?Color.white:new Color(.67f,.62f,.64f);
                symbols[i].rectTransform.localScale=Vector3.one*(sel?1f:.91f);
                stones[i].rectTransform.sizeDelta=Vector2.one*(sel?13:6);
            }
            purse.color=afford?Gold:new Color(1,.53f,.43f);
            legend.text=pad?"←  →    고르기           A    확정           B    취소":
                "A  /  D    고르기       Enter  또는 클릭    확정       Esc    취소";
        }

        internal void Refuse()
        {
            notice=Time.unscaledTime+1.6f;
            legend.text="골드를 모아 돌아오면 같은 두 각성을 볼 수 있다.";
            GameSound.Play("Gate",.20f,.7f);
        }

        void Fit()
        {
            var area=((RectTransform)canvas.transform).rect;
            page.localScale=Vector3.one*Mathf.Min(area.width/1280f,area.height/720f);
        }

        internal int Tick()
        {
            Fit();
            opacity.alpha=Mathf.Min(1,.94f+(Time.unscaledTime-opened)*1.5f);
            var key=Keyboard.current;
            var g=Gamepad.current;
            var mouse=Mouse.current;
            if(key?.escapeKey.wasPressedThisFrame==true || g?.buttonEast.wasPressedThisFrame==true ||
                mouse?.rightButton.wasPressedThisFrame==true)return -2;
            int chosen=Focus;
            bool usePad=pad;
            float axis=g?.leftStick.x.ReadValue()??0;
            if(Mathf.Abs(axis)<.35f)axisHeld=false;
            if(Mathf.Abs(axis)>.65f && !axisHeld){chosen=axis<0?0:1;axisHeld=true;usePad=true;}
            if(g?.dpad.left.wasPressedThisFrame==true){chosen=0;usePad=true;}
            if(g?.dpad.right.wasPressedThisFrame==true){chosen=1;usePad=true;}
            if(key!=null)
            {
                if(key.leftArrowKey.wasPressedThisFrame || key.aKey.wasPressedThisFrame){chosen=0;usePad=false;}
                if(key.rightArrowKey.wasPressedThisFrame || key.dKey.wasPressedThisFrame){chosen=1;usePad=false;}
            }
            bool confirm=g?.buttonSouth.wasPressedThisFrame==true || key?.enterKey.wasPressedThisFrame==true;
            if(mouse!=null)
            {
                var pos=mouse.position.ReadValue();
                bool click=mouse.leftButton.wasPressedThisFrame;
                if(click || (pos-pointer).sqrMagnitude>2)
                {
                    pointer=pos;
                    var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
                    if(click && RectTransformUtility.RectangleContainsScreenPoint(back,pos,camera))return -2;
                    for(int i=0;i<2;i++)
                        if(RectTransformUtility.RectangleContainsScreenPoint(panels[i],pos,camera))
                        {chosen=i;usePad=false;confirm|=click;}
                }
            }
            if(chosen!=Focus || pad!=usePad || notice!=0 && Time.unscaledTime>=notice)
            {
                if(chosen!=Focus)GameSound.Play("Draw",.2f,1.3f);
                notice=0;
                Focus=chosen;pad=usePad;Highlight();
            }
            return confirm?Focus:-1;
        }
        internal void Hide()=>veil.gameObject.SetActive(false);
    }
}
