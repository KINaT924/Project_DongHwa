using DongHwa.Common;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace DongHwa.Zone
{
    // ZoneRun owns drops, prices, purchases and combat locks. This class
    // displays one page and reports an index only on a fresh confirmation.
    internal sealed class RewardView : System.IDisposable
    {
        enum Page { Closed, Skills, Shop, Inventory }
        static readonly Color32 Paper = new(255,237,204,255);
        static readonly Color32 Gold = new(245,193,118,255);
        static readonly Color32 Ash = new(192,174,175,255);
        static readonly Color32 Disabled = new(233,144,126,255);
        static readonly Color32 Night = new(11,7,17,228);

        readonly Player player;
        readonly GameplayInput controls;
        readonly CampOptions options;
        readonly Canvas canvas;
        readonly RectTransform root, table, purse;
        readonly CanvasGroup veil, purseFade;
        readonly RawImage skillIcon;
        readonly RectTransform preview;
        readonly Text rankText, technique;
        readonly RectTransform empty;
        readonly Text emptyHint;
        readonly Text heading, subtitle, status, guide, coins, total, inspectKey;
        readonly Image[] leaves = new Image[2];
        readonly Card[] cards = new Card[4];

        Page page;
        Vector2 lastPointer;
        int gold=-1, carried=-1, count, first, axis, openedFrame;
        float started, repeatAt, rejectUntil;
        bool showPurse, gamepad;
        int healCost, relicCost;
        bool healSold, relicSold;
        RelicId stock;
        public bool Visible => page!=Page.Closed;
        public bool Managing => page==Page.Skills;
        public bool Inspecting => page==Page.Inventory;
        public int Focus { get; private set; }

        static RectTransform Panel(Transform parent,string name,float x,float y,float width,float height)
        {
            var rect = new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent,false);
            rect.sizeDelta = new Vector2(width,height);
            rect.anchoredPosition = new Vector2(x,y);
            return rect;
        }

        static Text Label(Transform parent,string name,float x,float y,int width,int height,int size,Color color)
        {
            var rect=Panel(parent,name,x,y,width,height);
            var label=rect.gameObject.AddComponent<Text>();
            label.raycastTarget=false;
            label.font=size>=25?KoreanFont.Display:KoreanFont.Get(28);
            label.fontSize=size;
            label.color=color;
            label.alignment=TextAnchor.MiddleCenter;
            label.supportRichText=false;
            label.resizeTextForBestFit=true;
            label.resizeTextMinSize=Mathf.Max(12,size-4);
            label.resizeTextMaxSize=size;
            return label;
        }

        static void Line(Transform parent,float x,float y,int w,int h,Color tint)
        {
            var image=Panel(parent,"Brass",x,y,w,h).gameObject.AddComponent<Image>();
            image.raycastTarget=false;
            image.color=tint;
        }

        sealed class Card
        {
            public readonly RectTransform Rect;
            public bool Available { get; private set; }
            public RelicId? Item { get; private set; }
            public float X;
            readonly RawImage icon;
            readonly VelvetBinding binding;
            readonly Image band,needle;
            readonly Text form, name, detail, action;
            readonly CanvasGroup group;
            float lift;

            public Card(Transform parent,int number)
            {
                Rect=Panel(parent,"Reward "+number,0,0,324,388);
                binding=VelvetBinding.Fit(Rect);
                band=CampUI.Box(Rect,"Ribbon",0,-146,260,41,CampUI.Tin);
                needle=CampUI.Box(Rect,"Clasp",0,190,11,11,Gold);
                needle.rectTransform.localRotation=Quaternion.Euler(0,0,45);
                VelvetInk.Rule(Rect,8,12,105);
                group=Rect.gameObject.AddComponent<CanvasGroup>();
                group.blocksRaycasts=false;
                form=Label(Rect,"Kind",0,155,210,35,18,Gold);
                icon=VelvetInk.Print(Rect,VelvetInk.Relics,0,0,77,124);
                name=Label(Rect,"Name",0,-16,284,39,25,Paper);
                name.fontStyle=FontStyle.Bold;
                detail=Label(Rect,"Description",0,-78,280,79,18,Paper);
                detail.lineSpacing=1.11f;
                action=Label(Rect,"Action",0,-146,253,38,19,Gold);
            }

            public void Set(string type,string title,string body,string hint,bool available)
            {
                icon.enabled=true;
                Item=null;
                form.text=type;
                form.color=RewardFrame.Accent(type);
                name.text=title;
                detail.text=body;
                action.text=hint;
                Available=available;
                icon.color=available ? Color.white : new Color(.52f,.46f,.49f);
            }

            public void Growth(int tier)
            {
                string body=tier switch {
                    1=>"공격력 +5%\n지휘관의 조각을 모아 진화",
                    2=>"공격력 +5%\n3타 명중 후 다음 기술\n피해 +25%",
                    _=>"공격력 +5%\n3타 후 다음 기술 피해 +25%\n강화 기술 명중 시 체력 +4"
                };
                Set("공통","붉은 송곳니",body,"성장 유물  ·  "+tier+" / 3",true);
                VelvetInk.Stamp(icon,VelvetInk.Fangs,tier-1);
            }

            public void Relic(RelicId id,string hint,bool available=true)
            {
                Set(Relics.Form(id),Relics.Name(id),Relics.Description(id),hint,available);
                Item=id;
                VelvetInk.Stamp(icon,VelvetInk.Relics,(int)id);
                form.text=SkillGrowth.Title(Relics.Grade(id))+"   ·   "+Relics.Form(id);
                form.color=CampIcons.GradeColor(Relics.Grade(id));
            }

            public void Technique(Player hero,RSkillKind kind)
            {
                string note=kind switch {
                    RSkillKind.Fork=>"두 갈래로 비껴 베어\n양옆의 적을 함께 친다",
                    RSkillKind.Ring=>"제자리에서 한 바퀴 돌아\n사방의 적을 벤다",
                    RSkillKind.Dash=>"조준한 곳으로 파고들며\n경로 위의 적을 벤다",
                    _=>"검을 모아 내리쳐\n정면에 긴 균열을 낸다"
                };
                var grade=hero.RSlot.Equip(hero.RItemGrade(kind)).Grade;
                if(grade>LootGrade.Common)
                {
                    string baseCut=kind switch {
                        RSkillKind.Fork=>"두 갈래 사선 베기",RSkillKind.Ring=>"주변의 적을 베어낸다",
                        RSkillKind.Dash=>"돌진 경로를 베어낸다",_=>"정면에 균열을 낸다"
                    };
                    note=baseCut+"\n"+SkillGrowth.Evolution(kind,grade);
                }
                Set(SkillGrowth.Title(grade)+"   ·   "+(kind is RSkillKind.Strike or RSkillKind.Fork ? "3단 차징" : "즉시 발동"),
                    SkillGrowth.SkillName(kind),note,hero.RSkill==kind ? "장착 중" : "장착하기",true);
                form.color=CampIcons.GradeColor(grade);
                VelvetInk.Stamp(icon,VelvetInk.Arts,(int)kind);
            }

            public void Bottle(Player hero,string hint,bool available,bool sold)
            {
                float after=Mathf.Min(hero.Hp+WoodsRewards.TonicHealth,hero.MaxHp);
                string effect=sold ? $"약병을 비웠다\n현재 체력 {hero.Hp:0.#} / {hero.MaxHp:0.#}" :
                    $"체력 {WoodsRewards.TonicHealth} 회복\n{hero.Hp:0.#} → {after:0.#} / {hero.MaxHp:0.#}";
                Set("회복","붉은 약병",effect,hint,available);
                VelvetInk.Stamp(icon,VelvetInk.Goods,0);
            }

            public void Door()
            {
                Set("귀환","숲으로","거래를 마치고 돌아간다\n남은 물건은 다시 살 수 있다","상점 나가기",true);
                VelvetInk.Stamp(icon,VelvetInk.Goods,1);
            }

            public void Highlight(bool selected)
            {
                binding.color=selected?Color.white:new Color(.67f,.66f,.66f);
                band.color=selected?new Color32(106,25,39,240):new Color32(50,40,39,200);
                needle.enabled=selected;
                name.color=selected ? RunHudArt.Ivory : Paper;
                action.color=Available ? selected ? Paper : Gold : Disabled;
                group.alpha=selected ? 1 : Available ? .95f : .88f;
            }

            public void Draw(float enter,bool focus,float shake)
            {
                lift=Mathf.MoveTowards(lift,focus ? 1 : 0,Time.deltaTime*9);
                Rect.anchoredPosition=new Vector2(X+Mathf.Round(shake),
                    Mathf.Round(4+13*lift-(1-enter)*32));
            }

        }

        public RewardView(Canvas canvas,Player player,GameplayInput controls,CampOptions options)
        {
            this.canvas=canvas;
            this.player=player;
            this.controls=controls;
            this.options=options;
            purse=Panel(canvas.transform,"Gold and relics",0,0,172,36);
            purse.anchorMin=purse.anchorMax=Vector2.one*.5f;
            purseFade=purse.gameObject.AddComponent<CanvasGroup>();
            purseFade.blocksRaycasts=false;
            Line(purse,0,0,166,34,new Color32(9,10,14,175));
            Line(purse,0,0,1,21,RunHudArt.Copper);
            VelvetInk.Print(purse,VelvetInk.Arts,8,-62,0,31);
            VelvetInk.Print(purse,VelvetInk.Goods,2,22,0,31);
            coins=Label(purse,"Gold",-27,1,42,29,18,Gold);
            total=Label(purse,"Carried",55,1,35,29,18,Paper);
            inspectKey=Label(purse,"Inspect",0,-32,152,26,16,Paper);
            inspectKey.gameObject.AddComponent<Shadow>().effectColor=Color.black;
            purse.gameObject.SetActive(false);

            root=Panel(canvas.transform,"Relic table",0,0,0,0);
            root.anchorMin=Vector2.zero;
            root.anchorMax=Vector2.one;
            var shade=root.gameObject.AddComponent<Image>();
            shade.raycastTarget=false;
            shade.color=Night;
            veil=root.gameObject.AddComponent<CanvasGroup>();
            veil.blocksRaycasts=false;
            table=Panel(root,"Display",0,0,1280,720);
            var cloth=table.gameObject.AddComponent<RawImage>();
            cloth.texture=Resources.Load<Texture2D>("VelvetTable");
            cloth.raycastTarget=false;
            for (int side=-1;side<=1;side+=2)
            {
                Line(table,side*292,279,90,1,RunHudArt.Copper);
                Line(table,side*271,279,48,2,RunHudArt.Gold);
                var tip=Panel(table,"Finial",side*239,279,9,9);
                tip.localRotation=Quaternion.Euler(0,0,45);
                var jewel=tip.gameObject.AddComponent<Image>();
                jewel.raycastTarget=false;
                jewel.color=RunHudArt.Ivory;

                var leaf=Panel(table,side<0?"Previous relics":"Next relics",side*571,0,60,84);
                var plate=leaf.gameObject.AddComponent<Image>();
                plate.raycastTarget=false;
                leaves[(side+1)/2]=plate;
                for(int sign=-1;sign<=1;sign+=2)
                {
                    Line(leaf,0,sign*41,60,1,RunHudArt.Copper);
                    for(int step=0;step<6;step++)
                        Line(leaf,side*(8-3*step),sign*step*3,6,4,Gold);
                }
            }
            empty=Panel(table,"Unclaimed",0,0,572,270);
            var token=Panel(empty,"Seal",0,55,120,178).gameObject.AddComponent<RawImage>();
            VelvetInk.Stamp(token,VelvetInk.Goods,2);
            token.rectTransform.sizeDelta=new Vector2(188,188);
            token.raycastTarget=false;
            token.color=new Color(.92f,.83f,.69f,.83f);
            Line(empty,0,-61,275,1,RunHudArt.Copper);
            emptyHint=Label(empty,"Finding relics",0,-106,722,76,19,Paper);
            heading=Label(table,"Title",0,280,443,54,32,Paper);
            heading.fontStyle=FontStyle.Bold;
            subtitle=Label(table,"Instruction",0,238,1080,40,20,Gold);
            preview=Panel(table,"R preview",0,-232,942,74);
            Line(preview,0,0,942,74,new Color32(7,22,23,241));
            Line(preview,0,36,940,1,RunHudArt.Copper);
            Line(preview,0,-36,940,1,RunHudArt.Copper);
            skillIcon=VelvetInk.Print(preview,VelvetInk.Arts,0,-377,0,62);
            Line(preview,-290,0,1,48,RunHudArt.Copper);
            rankText=Label(preview,"Rank",86,14,715,30,19,Gold);
            rankText.fontStyle=FontStyle.Bold;
            technique=Label(preview,"Effect",86,-14,715,30,18,Paper);
            status=Label(table,"Ledger",0,-285,900,32,17,Paper);
            guide=Label(table,"Controls",0,-315,900,30,17,Paper);
            for (int n=0;n<cards.Length;n++) cards[n]=new Card(table,n+1);
            root.gameObject.SetActive(false);
        }

        public void SetWallet(int gold,bool visible)
        {
            showPurse=visible;
            if (purse.gameObject.activeSelf!=(showPurse&&!Visible))
                purse.gameObject.SetActive(showPurse&&!Visible);
            int totalItems=player.Relics.Count+(player.FangTier>0 ? 1 : 0);
            if (this.gold==gold && carried==totalItems) return;
            carried=totalItems;
            this.gold=gold;
            coins.text=gold.ToString();
            total.text=carried.ToString();
            if (page==Page.Shop) PriceTags();
        }

        void Wallet(bool canInspect)
        {
            if (!showPurse) return;
            Vector2 size=((RectTransform)canvas.transform).rect.size;
            float fit=Mathf.Min(size.x/1280,size.y/720);
            purse.localScale=Vector3.one*fit;
            purse.anchoredPosition=Vector2.up*(332*fit);
            inspectKey.enabled=canInspect;
            if (canInspect) inspectKey.text=player.UsingGamepad ? "보기   유물" : "Tab   유물";
            var view=player.Field?.View;
            bool Near(Vector2 p,float height)
            {
                if(!view)return Mathf.Abs(p.x)<2 && p.y+height>4.1f;
                var uv=view.WorldToViewportPoint(p+Vector2.up*height);
                return Mathf.Abs(uv.x-.5f)<.10f && uv.y>.87f && uv.y<1.26f;
            }
            bool cover=Near(player.transform.position,2.1f);
            foreach (var enemy in Enemy.Alive)
                if (enemy && (Near(enemy.transform.position,2.9f)
                    || enemy.SpearTip is Vector2 tip && Near(tip,1))) { cover=true; break; }
            purseFade.alpha=Mathf.MoveTowards(purseFade.alpha,cover ? .18f : 1f,Time.deltaTime*8);
        }

        void Open(Page mode,string title,string prompt,int length)
        {
            page=mode;
            heading.text=title;
            subtitle.text=prompt;
            count=length;
            Focus=first=0;
            purse.gameObject.SetActive(false);
            root.SetAsLastSibling();
            root.gameObject.SetActive(true);
            openedFrame=Time.frameCount;
            // Movement is locked while menu transitions continue in game time.
            started=Time.time;
            rejectUntil=0;
            veil.alpha=0;
            axis=Direction(out _);
            repeatAt=float.PositiveInfinity;
            lastPointer=controls["Pointer"].ReadValue<Vector2>();
            Device(player.UsingGamepad);
            GameSound.Play("Deal",.32f,.89f);
        }

        void Skills()
        {
            var list=player.OwnedRSkills;
            Open(Page.Skills,"빨간 망토  ·  R 기술","전투가 끝난 뒤 자유롭게 교체합니다. 등급과 경험치는 R 칸에 남습니다.",list.Count);
            for(int n=0;n<count;n++)
            {
                cards[n].Technique(player,list[n]);
                if(player.RSkill==list[n]) Focus=n;
            }
            Layout();
        }

        public void Shop(RelicId relic,int healPrice,int relicPrice,bool healSold,bool relicSold)
        {
            if (page!=Page.Shop)
                Open(Page.Shop,"검은 로브의 상점","진열된 물건은 하나씩만 살 수 있습니다.",3);
            stock=relic;
            this.healSold=healSold;
            this.relicSold=relicSold;
            healCost=healPrice;
            relicCost=relicPrice;
            PriceTags();
        }

        void PriceTags()
        {
            string Tag(int cost,bool sold,bool full=false) =>
                sold ? "판매 완료" : full ? "체력이 가득 찼다" :
                cost+" 골드"+(gold<cost ? "  ·  부족" : "  ·  구매");
            bool full=player.Hp>=player.MaxHp;
            cards[0].Bottle(player,Tag(healCost,healSold,full),!healSold&&!full&&gold>=healCost,healSold);
            cards[1].Relic(stock,Tag(relicCost,relicSold),!relicSold&&gold>=relicCost);
            cards[2].Door();
            Layout();
        }

        void Inventory()
        {
            first=Focus/3*3;
            for (int n=0;n<3 && first+n<count;n++)
            {
                int at=first+n;
                if (at==0 && player.FangTier>0) cards[n].Growth(player.FangTier);
                else
                {
                    var id=player.Relics[at-(player.FangTier>0 ? 1 : 0)];
                    var grade=Relics.Grade(id);
                    cards[n].Relic(id,"R 경험치 +"+SkillGrowth.Value(grade));
                }
            }
            Layout();
        }

        void PreviewGrowth()
        {
            var item=count>0 ? cards[Focus-first].Item : null;
            if(Inspecting || page==Page.Shop)
            {
                if(item is RelicId token)
                {
                    int levelCount=player.BondLevel(token);
                    string stacks=Inspecting && levelCount>1 ? $"    ·    동종 {levelCount}개 합산" : "";
                    subtitle.text=player.BladeName+"    /    "+ForgeArts.Tie(token,player.BladeStyle,
                        Inspecting?levelCount:1,Inspecting)+stacks;
                }
                else if(Inspecting)subtitle.text=count==0?"아직 유물이 없습니다.":"지휘관의 성장 유물";
                else subtitle.text="골드를 지불해 물건을 구입한다.";
            }
            bool paged=Inspecting && count>3;
            foreach(var leaf in leaves)
            {
                leaf.gameObject.SetActive(paged);
                leaf.color=Night;
            }
            if(paged) subtitle.text+=$"     ·     {first/3+1} / {(count+2)/3}";
            var kind=Managing ? player.OwnedRSkills[Focus] : player.RSkill;
            var current=player.RSlot;
            bool buying=page==Page.Shop && item.HasValue && !relicSold;
            var slot=buying ? current.Absorb(Relics.Grade(item.Value)) :
                Managing ? current.Equip(player.RItemGrade(kind)) : current;
            skillIcon.uvRect=VelvetInk.Cell((int)kind,3,3);
            rankText.color=CampIcons.GradeColor(slot.Grade);
            string note=buying ? "구매 후" : Managing && kind!=player.RSkill ? "교체 후" : "장착 중";
            rankText.text=$"{note}     R   {SkillGrowth.SkillName(kind)}    ·    {SkillGrowth.Title(slot.Grade)}    {slot.Progress}";
            int level=(int)slot.Grade;
            technique.text=buying ? $"{SkillGrowth.Title(Relics.Grade(item.Value))} 유물    ·    R 경험치 +{SkillGrowth.Value(Relics.Grade(item.Value))}" :
                level>0 ? $"R 피해 +{10*level}%    ·    범위 +{6*level}%    ·    유물을 얻으면 R 기술이 성장합니다" :
                "유물을 얻으면 R 경험치가 쌓이고, 등급이 오르면 피해와 범위가 증가합니다";
            if(Managing && (player.HasRelic(RelicId.Thorn) || player.HasRelic(RelicId.Buckle)))
            {
                string matches=player.HasRelic(RelicId.Thorn) && player.HasRelic(RelicId.Buckle) ?
                    "가시 단추 · 사냥꾼의 버클" : player.HasRelic(RelicId.Thorn) ? "가시 단추" : "사냥꾼의 버클";
                string state=kind is RSkillKind.Fork or RSkillKind.Strike ? "적용" : "충전 기술 전용";
                technique.text=$"피해 +{level*10}%    범위 +{level*6}%      ·      {matches}   {state}";
            }
            if(Inspecting && item is RelicId id && Relics.Partner(id) is RelicId mate)
            {
                bool linked=player.HasRelic(mate);
                technique.text=(linked?"연계 발동    ·    ":"함께 찾을 유물    ·    ")+Relics.Name(mate)+"    ·    "+Relics.LinkEffect(id);
            }
            else if(!buying && player.PairBonus.Length>0)
                technique.text="유물 연계    "+player.PairBonus;
            else if(!buying && level>0 && !Managing)
                technique.text=$"R 피해 +{10*level}%    ·    범위 +{6*level}%    ·    {SkillGrowth.Evolution(kind,slot.Grade)}";
        }

        void Layout()
        {
            empty.gameObject.SetActive(Inspecting && count==0);
            if(Inspecting && count==0)
                emptyHint.text="숲에서 발견한 유물은 가까이 다가가 "+(player.UsingGamepad?"RB":"F")+"로 주울 수 있습니다.\n유물의 힘은 이번 시련이 끝날 때까지 이어집니다.";
            int slots=Mathf.Min(count-first,Managing ? cards.Length : 3);
            for (int n=0;n<cards.Length;n++)
            {
                var card=cards[n];
                card.Rect.gameObject.SetActive(n<slots);
                if (n>=slots) continue;
                card.Rect.localScale=Vector3.one*(slots==4 ? .86f : 1);
                card.X=(n-(slots-1)*.5f)*(slots==4 ? 298 : 356);
                card.Highlight(Focus==first+n);
            }
            PreviewGrowth();
            status.text=$"체력   {player.Hp:0.#} / {player.MaxHp:0.#}       ·       {gold} 골드       ·       유물   {carried}개";
            if(player.Engraving.Length>0) status.text+="      /      각성   "+player.Engraving;
            Draw();
        }

        void Draw()
        {
            Vector2 size=root.rect.size;
            float fit=Mathf.Min(size.x/1280,size.y/720);
            table.localScale=new Vector3(fit,fit,1);
            float age=Time.time-started;
            veil.alpha=Mathf.Clamp01(age/.14f);
            float reject=Mathf.Clamp01((rejectUntil-Time.time)/.22f);
            for (int n=0;n<cards.Length && cards[n].Rect.gameObject.activeSelf;n++)
            {
                float enter=Mathf.SmoothStep(0,1,(age-n*.035f)/.15f);
                bool active=Focus==first+n;
                cards[n].Draw(enter,active,active ? 6*reject*Mathf.Sin(reject*18) : 0);
            }
        }

        public void Hide()
        {
            page=Page.Closed;
            root.gameObject.SetActive(false);
            purse.gameObject.SetActive(showPurse);
        }

        void Device(bool pad)
        {
            player.UsingGamepad=gamepad=pad;
            guide.text=page switch
            {
                Page.Shop => pad ? "스틱 / 십자키   이동      ·      A   선택      ·      B   나가기" :
                    options.HorizontalLabel+" / 방향키   이동      ·      클릭 / F / Enter   선택      ·      Esc   나가기",
                Page.Inventory => pad ? "스틱 / 십자키   이동      ·      A / B / 보기   닫기" :
                    options.HorizontalLabel+" / 방향키 / 휠   이동      ·      Tab / Esc / 우클릭   닫기",
                _ => pad ? "스틱 / 십자키   이동      ·      A   장착      ·      B   닫기" :
                    options.HorizontalLabel+" / 방향키   이동      ·      클릭 / F / Enter   장착      ·      Esc   닫기"
            };
        }

        int Direction(out bool pad)
        {
            var k=Keyboard.current;
            pad=false;
            if (k!=null)
            {
                if (k.leftArrowKey.isPressed) return -1;
                if (k.rightArrowKey.isPressed) return 1;
            }
            var game=Gamepad.current;
            if (game!=null)
            {
                pad=true;
                if (game.dpad.left.isPressed) return -1;
                if (game.dpad.right.isPressed) return 1;
            }
            float x=controls.Movement.x;
            pad=controls.GamepadMoving;
            return x<-.55f ? -1 : x>.55f ? 1 : 0;
        }

        void PointAt(int index)
        {
            if (index==Focus) return;
            Focus=index;
            rejectUntil=0;
            if (Inspecting && index/3!=first/3) Inventory();
            else Layout();
            GameSound.Play("Deal",.13f,1.22f);
        }

        void Navigate()
        {
            if (Inspecting && count>1 && Mouse.current!=null)
            {
                float scroll=Mouse.current.scroll.ReadValue().y;
                if (Mathf.Abs(scroll)>.001f)
                {
                    if (gamepad) Device(false);
                    PointAt((Focus + count + (scroll<0 ? 1 : -1)) % count);
                    return;
                }
            }
            int direction=Direction(out bool pad);
            bool moved=direction!=axis;
            axis=direction;
            if (direction==0 || (!moved && Time.unscaledTime<repeatAt)) return;
            repeatAt=Time.unscaledTime+(moved ? .38f : .15f);
            if (gamepad!=pad) Device(pad);
            if (count>1) PointAt((Focus+count+direction)%count);
        }

        int Point(Vector2 position)
        {
            Camera cam=canvas.renderMode==RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            for (int n=0;n<cards.Length && cards[n].Rect.gameObject.activeSelf;n++)
                if (RectTransformUtility.RectangleContainsScreenPoint(cards[n].Rect,position,cam))
                    return first+n;
            return -1;
        }

        // Return -1 when no transaction was requested, -2 on shop cancel.
        // Other indices select a skill, or medicine / relic / leave for the shop.
        public int Tick(bool canInspect,bool keySwap)
        {
            bool shoulder=Gamepad.current?.leftShoulder.wasPressedThisFrame==true;
            bool swap=shoulder || keySwap;
            bool tab=Keyboard.current?.tabKey.wasPressedThisFrame==true;
            bool select=Gamepad.current?.selectButton.wasPressedThisFrame==true;
            if (!Visible)
            {
                Wallet(canInspect);
                if(canInspect && swap)
                {
                    player.UsingGamepad=shoulder;
                    Skills();
                }
                else if (canInspect&&(tab||select))
                {
                    player.UsingGamepad=select;
                    Open(Page.Inventory,"지닌 유물","",carried);
                    Inventory();
                }
                return -1;
            }

            Draw();
            if (Time.frameCount==openedFrame) return -1;
            var cancel=controls["Cancel"];
            var confirm=controls["Interact"];
            if (Managing && (!canInspect || swap || cancel.WasPressedThisFrame() || Mouse.current?.rightButton.wasPressedThisFrame==true))
            {
                Hide();
                return -1;
            }
            if (Inspecting && (!canInspect || tab || select || cancel.WasPressedThisFrame()
                || controls.InteractPressed || Mouse.current?.rightButton.wasPressedThisFrame==true))
            {
                Hide();
                return -1;
            }
            if (page==Page.Shop && cancel.WasPressedThisFrame())
            {
                Device(cancel.activeControl?.device is Gamepad);
                return -2;
            }

            Navigate();
            bool click=Mouse.current?.leftButton.wasPressedThisFrame==true;
            var pointer=controls["Pointer"].ReadValue<Vector2>();
            int hover=-1;
            if (click || (pointer-lastPointer).sqrMagnitude>1)
            {
                if (gamepad) Device(false);
                lastPointer=pointer;
                if(Inspecting && count>3)
                {
                    Camera cam=canvas.renderMode==RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
                    int pages=(count+2)/3;
                    for(int i=0;i<leaves.Length;i++)
                    {
                        bool on=RectTransformUtility.RectangleContainsScreenPoint(leaves[i].rectTransform,pointer,cam);
                        leaves[i].color=on ? new Color32(106,25,39,240) : Night;
                        if(!on || !click) continue;
                        PointAt(((first/3+pages+(i==0?-1:1))%pages)*3);
                        return -1;
                    }
                }
                hover=Point(pointer);
                if (hover>=0) PointAt(hover);
            }
            if (Inspecting || Time.time-started<.20f) return -1;
            if (controls.InteractPressed) Device(confirm.activeControl?.device is Gamepad);
            else if (!click || hover<0) return -1;
            if (!cards[Focus-first].Available)
            {
                rejectUntil=Time.time+.22f;
                GameSound.Play("Deal",.23f,.65f);
                return -1;
            }
            GameSound.Play("Draw",.4f,1.18f);
            return Focus;
        }

        public void Dispose()
        {
            if (purse) Object.Destroy(purse.gameObject);
            if (root) Object.Destroy(root.gameObject);
        }
    }
}
