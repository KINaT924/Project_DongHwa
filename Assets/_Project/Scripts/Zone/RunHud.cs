using UnityEngine;
using UnityEngine.UI;

namespace DongHwa.Zone
{
    // 구역(Run 씬) 화면 UI: 체력바, 방 번호, 변신 슬롯·스킬 상태, 가운데 안내 문구.
    // 값은 ZoneRun과 Player가 매 프레임 넣어 주고, 이 스크립트는 화면에 그리기만 한다.
    [ExecuteAlways]
    public class RunHud : MonoBehaviour
    {
        [SerializeField] Image hpFill;     // 체력바 채움 이미지(오른쪽 끝 앵커를 줄여 길이를 바꾼다)
        [SerializeField] Text roomText;    // 왼쪽 위: 구역 이름과 방 번호
        [SerializeField] Text statusText;  // 아래: 변신 슬롯과 스킬 쿨타임
        [SerializeField] Text messageText; // 가운데: "REST", "JOINED!" 같은 잠깐 뜨는 안내

        RectTransform health;
        Image roomPlate;
        [SerializeField] Image skillPlate;
        float delayedHp = 1;
        [SerializeField] Image damageTrail;
        [SerializeField] RectTransform skillBadge;
        [SerializeField] Image skillIcon, cooldownShade;
        [SerializeField] Text cooldownText, skillName;
        Text skillKey;
        Color iconColor, titleColor;
        readonly Image[] chargeCells = new Image[3];
        static readonly string[] TierNames = { "", "1단계", "2단계", "3단계" };
        internal TrialMinimap Map { get; set; }
        RunHudArt vignette, bossFrame;
        RectTransform bossPanel, bossFill, bossTrail;
        Text bossName, bossPercent;
        CanvasGroup lifeLayer, roomLayer, captionLayer, skillLayer, statusLayer, plateLayer, bossLayer;
        Canvas canvas;
        Camera world;
        Player hero;
        Enemy boss;
        Color trailTint;
        float healthRatio = 1, woundedAt = -1, bossRatio, bossLag, holdTrail;
        bool cinematic;
        int remaining = -1, lastPercent = -1;
        string encounter;

        internal string RoomCaption => roomText.text;
        internal string CombatTip => statusText.text;
        bool extended;
        internal void UseWoodsHud()
        {
            extended=true;
            Cinematic(true);
            roomPlate.gameObject.SetActive(false);
            roomText.gameObject.SetActive(false);
            statusText.gameObject.SetActive(false);
        }

        int originalSize;
        Vector2 originalPosition;
        Color originalColor;

        int originalSize;
        Vector2 originalPosition;
        Color originalColor;

        public void Cinematic(bool active)
        {
            cinematic = active;
            health.gameObject.SetActive(!active);
            skillPlate.enabled = false;
            skillBadge.gameObject.SetActive(false);
<<<<<<< Updated upstream
=======
<<<<<<< HEAD
            if (!active) return;
            Map?.Hide();
            if (bossPanel) bossPanel.gameObject.SetActive(false);
            if (vignette != null) vignette.Image.enabled = false;
=======
>>>>>>> Stashed changes
            if (active)
            {
                originalSize = messageText.fontSize;
                originalColor = messageText.color;
                originalPosition = messageText.rectTransform.anchoredPosition;
                messageText.fontSize = 32;
                messageText.rectTransform.anchoredPosition = new Vector2(0, -242);
                SetStatus("Space  /  Esc  /  Start     건너뛰기");
            }
            else
            {
                messageText.fontSize = originalSize;
                messageText.color = originalColor;
                messageText.rectTransform.anchoredPosition = originalPosition;
                SetStatus("");
            }
        }

        internal void StoryLine(string line, float opacity = 1)
        {
            var color = originalColor;
            color.a *= Mathf.Clamp01(opacity);
            messageText.color = color;
            ShowMessage(line, line.Length > 0 ? 1f : 0f);
<<<<<<< Updated upstream
=======
>>>>>>> 619de1137a812a3782045e65a7f54af7f3d93b36
>>>>>>> Stashed changes
        }

        void OnEnable()
        {
            if (!IsComplete) return;
            health = (RectTransform)hpFill.transform.parent;
            skillKey = skillBadge.Find("Key/R")?.GetComponent<Text>();
            iconColor = skillIcon.color;
            titleColor = skillName.color;
            if (Application.IsPlaying(gameObject) && !chargeCells[0])
            {
                roomPlate = new GameObject("Room caption", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                roomPlate.color = new Color32(15, 11, 22, 210);
                roomPlate.raycastTarget = false;
                var box = roomPlate.rectTransform;
                var labelRect = roomText.rectTransform;
                box.SetParent(labelRect.parent, false);
                box.SetSiblingIndex(labelRect.GetSiblingIndex());
                box.anchorMin = box.anchorMax = labelRect.anchorMin;
                box.pivot = new Vector2(0, .5f);
                box.anchoredPosition = labelRect.anchoredPosition + Vector2.right * (labelRect.rect.xMin - 11);
                roomPlate.enabled = false;
                BuildCombatHud();

                for (int i = 0; i < chargeCells.Length; i++)
                {
                    var cell = new GameObject("Charge " + (i + 1), typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                    cell.rectTransform.SetParent(skillBadge, false);
                    cell.rectTransform.anchoredPosition = new Vector2(-77 + i * 22, -15);
                    cell.rectTransform.sizeDelta = new Vector2(18, 4);
                    cell.raycastTarget = false;
                    cell.enabled = false;
                    chargeCells[i] = cell;
                }
            }
            // OS fonts have no persistent asset reference in the scene.
            foreach (var label in new[] { roomText, statusText, messageText, cooldownText, skillName })
                if (!label.font || label.font.name == "LegacyRuntime")
                    label.font = Common.KoreanFont.Get(32);
        }

        static CanvasGroup Layer(RectTransform rect)
        {
            var group = rect.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            return group;
        }

        static RectTransform Panel(Transform parent, string title, Vector2 size)
        {
            var rect = new GameObject(title,typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent,false);
            rect.sizeDelta = size;
            return rect;
        }

        static RectTransform Stripe(RectTransform parent,string name,Color32 color)
        {
            var bar = Panel(parent,name,Vector2.zero);
            bar.anchorMin = Vector2.zero;
            bar.anchorMax = Vector2.one;
            bar.anchoredPosition = Vector2.zero;
            var paint = bar.gameObject.AddComponent<Image>();
            paint.color = color;
            paint.raycastTarget = false;
            return bar;
        }

        Text BossLabel(string name, int width, int x, TextAnchor alignment)
        {
            var box = Panel(bossPanel,name,new Vector2(width,32));
            box.anchorMin = box.anchorMax = Vector2.zero;
            box.anchoredPosition = new Vector2(x,46);
            var label = box.gameObject.AddComponent<Text>();
            label.font = Common.KoreanFont.Get(24);
            label.alignment = alignment;
            label.fontSize = 20;
            label.fontStyle = FontStyle.Bold;
            label.color = RunHudArt.Ivory;
            label.raycastTarget = false;
            return label;
        }

        void BuildCombatHud()
        {
            canvas = GetComponentInParent<Canvas>();
            world = Camera.main;
            lifeLayer = Layer(health);
            roomLayer = Layer(roomText.rectTransform);
            captionLayer = Layer(roomPlate.rectTransform);
            statusLayer = Layer(statusText.rectTransform);
            plateLayer = Layer(skillPlate.rectTransform);
            skillLayer = Layer(skillBadge);
            trailTint = damageTrail.color;
            vignette = new RunHudArt(canvas.transform,"Wound",320,180);
            vignette.Rect.SetAsFirstSibling();
            vignette.Rect.anchorMin = Vector2.zero;
            vignette.Rect.anchorMax = Vector2.one;
            vignette.Rect.sizeDelta = Vector2.zero;
            vignette.Image.enabled = false;
            vignette.DrawVignette();
            bossPanel = Panel(canvas.transform,"King",new Vector2(408,68));
            bossLayer = Layer(bossPanel);
            bossPanel.anchorMin = bossPanel.anchorMax = bossPanel.pivot = Vector2.one;
            bossPanel.anchoredPosition = new Vector2(-16,-8);
            var well = Panel(bossPanel,"Health",new Vector2(328,12));
            well.anchorMin = well.anchorMax = Vector2.zero;
            well.anchoredPosition = new Vector2(188,22);
            Stripe(well,"Recess",new Color32(52,13,35,255));
            bossTrail = Stripe(well,"Damage",RunHudArt.Ivory);
            bossFill = Stripe(well,"Blood",new Color32(175,14,40,255));
            Stripe(bossFill,"Scarlet",new Color32(226,39,50,255)).anchorMin = new Vector2(0,.5f);
            bossFrame = new RunHudArt(bossPanel,"Royal crest",204,34,2);
            bossFrame.DrawBoss();
            bossName = BossLabel("Name",232,145,TextAnchor.MiddleLeft);
            bossPercent = BossLabel("Percent",82,307,TextAnchor.MiddleRight);
            bossPanel.gameObject.SetActive(false);
        }

        public void BeginEncounter(string story, bool first, int total)
        {
            encounter = story + (first ? "   ·   첫 전투   ·   남은 적 " : "   ·   남은 적 ");
            remaining = -1;
            SetRemaining(total);
        }

        public void SetRemaining(int count)
        {
            if (encounter == null || count <= 0 || count == remaining) return;
            remaining = count;
            WriteRoom(encounter+count);
        }

        public void BeginBoss(string title)
        {
            Map?.Hide();
            SetRoom("");
            if(extended) return;
            bossPanel.gameObject.SetActive(true);
            bossName.text = title;
            bossPercent.text = "";
            lastPercent = -1;
            bossRatio = bossLag = 1f;
            bossFill.anchorMax = bossTrail.anchorMax = Vector2.one;
        }

        public void TrackBoss(Enemy enemy)
        {
            boss = enemy;
            DrawBoss();
        }

        void DrawBoss()
        {
            if (!boss || boss.MaxHp <= 0) return;
            float ratio = Mathf.Clamp01(boss.Hp / boss.MaxHp);
            if (ratio < bossRatio) holdTrail = Time.time + .11f;
            bossRatio = ratio;
            if (Time.time >= holdTrail) bossLag = Mathf.MoveTowards(bossLag,ratio,Time.deltaTime*.36f);
            bossLag = Mathf.Max(bossLag,ratio);
            bossFill.anchorMax = new Vector2(ratio,1);
            bossTrail.anchorMax = new Vector2(bossLag,1);
            int percent = Mathf.CeilToInt(100*ratio);
            if (percent == lastPercent) return;
            lastPercent = percent;
            bossPercent.text = percent+"%";
        }

        float messageUntil; // 안내 문구를 숨길 시각(Time.time 기준)

        // 인스펙터 연결이 모두 되어 있는지. ZoneRun이 시작할 때 확인한다.
        public bool IsComplete => hpFill && roomText && statusText && messageText && skillPlate && damageTrail
            && skillBadge && skillIcon && cooldownShade && cooldownText && skillName;

        // 체력바 길이: ratio(0~1) = 현재 체력 / 최대 체력. 채움 이미지의 anchorMax.x를 ratio로 맞춘다.
        public void SetHp(float ratio)
        {
            ratio = Mathf.Clamp01(ratio);
            if (ratio < healthRatio) woundedAt = Time.time;
            healthRatio = ratio;
            delayedHp = Mathf.MoveTowards(Mathf.Max(ratio, delayedHp), ratio, Time.deltaTime*.42f);
            hpFill.rectTransform.anchorMax = new Vector2(ratio,1);
            damageTrail.rectTransform.anchorMax = new Vector2(delayedHp,1);
        }

        public void SetSkill(SkillData skill, string title, float remaining, Player player = null)
        {
            hero = player;
            if(extended)return;
            bool visible = skill && skill.hudIcon;
            if (skillBadge.gameObject.activeSelf != visible) skillBadge.gameObject.SetActive(visible);
            if (!visible) return;
            bool greatsword = skill.shape == SkillData.Shape.Greatsword;
            int tier = greatsword && player ? player.ChargeTier : 0;
            if (skillKey) skillKey.text = player && player.UsingGamepad ? "Y" : "R";
            bool link = player && player.CanLinkReap;
            skillName.text = link ? "강화 베기" : tier == 0 ? title : TierNames[tier];
            skillName.color = link ? new Color(.66f, 1, .91f) :
                tier == 3 ? new Color(1, .48f, .29f) : tier == 2 ? new Color(1, .76f, .37f) : titleColor;
            skillIcon.color = greatsword ? new Color(1, .76f, .58f) : iconColor;
            if (chargeCells[0])
            {
                for (int i = 0; i < chargeCells.Length; i++)
                {
                    chargeCells[i].enabled = greatsword && tier > 0;
                    chargeCells[i].color = i < tier ? skillName.color : new Color(.36f, .27f, .25f);
                }
            }
            skillIcon.sprite = cooldownShade.sprite = skill.hudIcon;
            cooldownShade.fillAmount = remaining;
            int seconds = Mathf.CeilToInt(player ? player.SkillCooldownSeconds(0) : remaining * skill.cooldown);
            if (seconds != lastSeconds)
            {
                cooldownText.text = seconds > 0 ? seconds.ToString() : "";
                lastSeconds = seconds;
            }
        }
        int lastSeconds = -1;
        public void SetRoom(string text)
        {
            encounter = null;
            boss = null;
            if (bossPanel) bossPanel.gameObject.SetActive(false);
            WriteRoom(text);
        }
        void WriteRoom(string text)
        {
            roomText.text = text;
            if (!roomPlate) return;
            roomPlate.enabled = !string.IsNullOrEmpty(text);
            roomPlate.rectTransform.sizeDelta = new Vector2(roomText.preferredWidth + 22, 35);
        }
        public void SetStatus(string text)
        {
            if (statusText.text == text && skillPlate.enabled ==
                (health.gameObject.activeSelf && !string.IsNullOrWhiteSpace(text))) return;
            statusText.text = text;
            skillPlate.enabled = health.gameObject.activeSelf && !string.IsNullOrWhiteSpace(text);
            skillPlate.rectTransform.sizeDelta = new Vector2(Mathf.Clamp(statusText.preferredWidth+26,220,650),42);
        }

        // 가운데 안내 문구를 seconds초 동안 보여 준다. 새 문구가 오면 이전 문구를 바로 덮어쓴다.
        public void ShowMessage(string text, float seconds = 2.5f, int size = 30)
        {
            messageText.fontSize = size;
            messageText.text = text;
            messageUntil = Time.time + seconds;
        }

        void Update()
        {
            if (Application.IsPlaying(gameObject)) messageText.enabled = Time.time < messageUntil;
        }

        void DrawDamage(Rect viewport)
        {
            float flash = Mathf.Clamp01(1-(Time.time-woundedAt)/.30f);
            damageTrail.color = Color.Lerp(trailTint,Color.white,flash);
            float pulse = 0;
            if (healthRatio > 0 && healthRatio <= .25f)
                pulse = .17f+.13f*Mathf.Max(0,Mathf.Sin(Time.time*5));
            float a = Mathf.Max(flash*.90f,pulse);
            vignette.Image.enabled = a>0;
            if (a<=0) return;
            vignette.Image.color = new Color(.83f,.018f,.064f,a);
            vignette.Rect.anchorMin = viewport.min;
            vignette.Rect.anchorMax = viewport.max;
        }

        static void Fade(CanvasGroup layer, float target)
        {
            layer.alpha = Mathf.MoveTowards(layer.alpha,target,Time.unscaledDeltaTime*9);
        }

        // 카메라에 연결된 캔버스와 RenderTexture는 이미 카메라 영역 전체를 사용한다.
        // 화면 위의 독립 캔버스에만 레터박스 여백을 적용한다.
        Rect Viewport()
        {
            if (!world || world.targetTexture ||
                (canvas.renderMode == RenderMode.ScreenSpaceCamera && canvas.worldCamera == world))
                return new Rect(0,0,1,1);
            return world.rect;
        }

        void LateUpdate()
        {
            if (!Application.IsPlaying(gameObject) || cinematic || !canvas) return;
            Rect view = Viewport();
            DrawDamage(view);
            if (boss) DrawBoss();
            if (!world || !hero) return;
            Rect bounds = ((RectTransform)canvas.transform).rect;
            float w = bounds.width, h = bounds.height;
            float unit = h*view.height/(world.orthographicSize*2);
            bool life = false, caption = false, topRight = false, bottom = false, bottomRight = false;
            float captionWidth = roomPlate.rectTransform.sizeDelta.x+24;
            float statusWidth = skillPlate.rectTransform.sizeDelta.x;
            // 4:3 화면에서는 하단 조작 설명이 오른쪽 스킬 아이콘에 닿기 전에 옆으로 비킨다.
            float shift = Mathf.Min(0,(w-statusWidth)*.5f-236);
            if (statusText.rectTransform.anchoredPosition.x != shift)
            {
                var point = statusText.rectTransform.anchoredPosition;
                point.x = shift;
                skillPlate.rectTransform.anchoredPosition = statusText.rectTransform.anchoredPosition = point;
            }
            bool royal = bossPanel.gameObject.activeSelf;
            int mapSize = Map?.PanelSize ?? 0;
            void Test(Unit actor)
            {
                var pos = world.WorldToViewportPoint(actor.transform.position);
                bool large = actor == boss;
                float x = w*(view.x+pos.x*view.width), y = h*(view.y+pos.y*view.height);
                float r = unit*(large ? 2.4f : 1.05f);
                float head = y + unit*(large ? 3.1f : 2.15f);
                life |= x-r < 372 && head > h-64;
                caption |= x-r < captionWidth && head > h-106;
                topRight |= x+r > w-(royal ? 432 : mapSize+23) &&
                    head > h-(royal ? 82 : mapSize+18);
                bottom |= Mathf.Abs(x-w*.5f-shift)<statusWidth*.5f+r && y<68;
                bottomRight |= x+r > w-230 && y<114;
            }
            // Near a wall the tip can cross the HUD well before the king's feet.
            if (boss && boss.SpearTip is Vector2 tip)
            {
                var pos = world.WorldToViewportPoint(tip);
                float x = w*(view.x+pos.x*view.width), y = h*(view.y+pos.y*view.height);
                float pad = unit*.86f;
                bottom |= Mathf.Abs(x-w*.5f-shift)<statusWidth*.5f+pad && y<68+pad;
                bottomRight |= x+pad > w-230 && y<114+pad;
                life |= x-pad<372 && y+pad>h-64;
                topRight |= x+pad>w-432 && y+pad>h-82;
            }
            Test(hero);
            foreach (var enemy in Enemy.Alive) if (enemy) Test(enemy);
            Fade(lifeLayer,life ? .52f : 1);
            Fade(roomLayer,caption ? .17f : 1);
            captionLayer.alpha = roomLayer.alpha;
            if (royal) Fade(bossLayer,topRight ? .48f : 1);
            if (Map != null) Fade(Map.Visibility,topRight ? .40f : 1);
            Fade(statusLayer,bottom ? .18f : 1);
            plateLayer.alpha = statusLayer.alpha;
            Fade(skillLayer,bottomRight ? .30f : 1);
        }

        void OnDestroy()
        {
            Map?.Dispose();
            bossFrame?.Dispose();
            vignette?.Dispose();
        }
    }
}
