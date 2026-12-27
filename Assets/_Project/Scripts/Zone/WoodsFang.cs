using DongHwa.Common;
using UnityEngine;
using UnityEngine.UI;

namespace DongHwa.Zone
{
    public partial class ZoneRun
    {
        // The pickup belongs to this room, while the evolving relic belongs to the hero.
        public Vector2? FangDrop => Map!=null && RoomIndex>=0 ? Map.Rooms[RoomIndex].Drop : null;
        CommandLootView loot;
        RawImage tooth;
        Text tierLabel;
        int lastTier;
        bool lastReady;
        float pickupHintUntil;
        string pickupHint;

        void RefreshDrop()
        {
            loot?.Dispose();
            loot=null;
            pickupHintUntil=0;
            if (FangDrop is Vector2 place)
            {
                loot=new CommandLootView(place,player.FangTier+1);
            }
        }

        void DropFang(Vector2 point)
        {
            // A guard slain at the threshold should never require a room transition to loot.
            point=LootWithinReach(point);
            point=WalkableDrop(point);
            Map.Rooms[RoomIndex].Drop=point;
            RefreshDrop();
            GameSound.Play("Draw",.4f,.85f);
            nextStatus=0;
        }

        void CollectFang()
        {
            if(loot==null || !FangDrop.HasValue) return;
            Map.Rooms[RoomIndex].Drop=null;
            RefreshDrop();
            if (player.EvolveFang())
            {
                pickupHint=player.FangTier switch {
                    1=>"붉은 송곳니 Ⅰ   ·   공격력 +5%   ·   R 경험치 +5",
                    2=>"붉은 송곳니 Ⅱ   ·   3타 명중 후 다음 기술 피해 +25%",
                    _=>"붉은 송곳니 Ⅲ   ·   강화 기술 명중 시 체력 4 회복"
                };
            }
            else
            {
                float hp=player.Hp;
                player.Heal(8);
                if (player.Hp>hp) player.Fx.Mend(player.transform.position);
                pickupHint=player.Hp>hp ? $"남은 조각    ·    체력 +{player.Hp-hp:0.#}" : "붉은 송곳니    ·    최대 단계";
            }
            GameSound.Play("Steel",.34f,.92f+player.FangTier*.13f);
            pickupHintUntil=Time.time+3.5f;
            nextStatus=0;
        }

        bool FangHint()
        {
            if (Time.time<pickupHintUntil)
            {
                hud.SetStatus(pickupHint);
                return true;
            }
            if (loot==null) return false;
            hud.SetStatus(player.FangTier switch {
                0=>"빛나는 송곳니에 다가가 성장 유물을 줍자",
                3=>"남은 조각에 다가가 체력을 회복하자",
                _=>"빛나는 조각에 다가가 송곳니를 진화시키자"
            });
            return true;
        }

        void CreateFangDisplay()
        {
            tooth=VelvetInk.Print(campHud!=null?campHud.Root:hud.GetComponentInParent<Canvas>().transform,VelvetInk.Fangs,0,0,0,44);
            tooth.name="Fang";
            var r=tooth.rectTransform;
            r.anchorMin=r.anchorMax=new Vector2(0,1);
            r.anchoredPosition=new Vector2(39,-126);
            tierLabel=new GameObject("Evolution",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
            var label=tierLabel.rectTransform;
            label.SetParent(r,false);
            label.anchoredPosition=new Vector2(148,0);
            label.sizeDelta=new Vector2(220,36);
            tierLabel.alignment=TextAnchor.MiddleLeft;
            tierLabel.font=KoreanFont.Get(22);
            tierLabel.fontSize=16;
            tierLabel.fontStyle=FontStyle.Bold;
            tierLabel.raycastTarget=false;
            var shade=tierLabel.gameObject.AddComponent<Shadow>();
            shade.effectColor=Color.black;
            shade.effectDistance=new Vector2(1,-2);
        }

        void DrawFang()
        {
            loot?.Draw();
            bool show=Rewards!=null && !ending && !WoodsModal && !ChoosingReward && player.FangTier>0;
            if (!show)
            {
                if (tooth!=null && tooth.gameObject.activeSelf) tooth.gameObject.SetActive(false);
                return;
            }
            if (tooth==null) CreateFangDisplay();
            if (!tooth.gameObject.activeSelf) tooth.gameObject.SetActive(true);
            bool raised=player.FangReady;
            if (lastTier!=player.FangTier || lastReady!=raised)
            {
                VelvetInk.Stamp(tooth,VelvetInk.Fangs,player.FangTier-1);
                lastTier=player.FangTier;
                lastReady=raised;
                tierLabel.text=raised ? "송곳니  ·  기술 강화" : "송곳니  "+lastTier+" / 3";
            }
            tooth.rectTransform.anchoredPosition=new Vector2(56,player.Harmony>=0 && player.Transformed ?
                (PursuitActive?-179:-160):-126);
            bool Covers(Vector3 world)
            {
                var uv=follow.WorldToViewportPoint(world);
                return uv.x>-.02f && uv.x<.23f && uv.y>.65f && uv.y<1.04f;
            }
            bool crowded=Covers(player.transform.position);
            foreach(var enemy in Enemy.Alive)
                if(enemy && Covers(enemy.transform.position)){crowded=true;break;}
            Color tint=raised ? RunHudArt.Ivory : Color.white;
            tint.a=crowded?.22f:1;
            tierLabel.color=tint;
            tooth.color=tint;
            tooth.rectTransform.localScale=Vector3.one;
            if(raised)tooth.color=new Color(1,.84f+.11f*Mathf.Sin(Time.time*7),.75f,tint.a);
        }

        void DisposeFang()
        {
            loot?.Dispose();
            if(tooth) Object.Destroy(tooth.gameObject);
        }
    }
}
