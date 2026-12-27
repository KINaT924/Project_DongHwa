using System.Collections.Generic;
using UnityEngine;

namespace DongHwa.Zone
{
    // Relics belong to this player, never to the shared character or skill assets.
    public partial class Player
    {
        readonly List<RelicId> acquired = new();
        IReadOnlyList<RelicId> relicView;
        public IReadOnlyList<RelicId> Relics => relicView ??= acquired.AsReadOnly();
        public bool HasRelic(RelicId id) => acquired.Contains(id);

        float threadedUntil;
        public bool ThimbleReady { get; private set; }

        // The first fang grants R slot XP. Later materials evolve the fang
        // itself. A stored charge survives room and form changes.
        public int FangTier { get; private set; }
        public bool FangReady { get; private set; }
        float SkillPower => Power * (FangReady ? 1.25f : 1);

        public bool EvolveFang()
        {
            if (Dead || FangTier >= 3) return false;
            FangTier++;
            if(FangTier==1) RSlot=RSlot.Absorb(LootGrade.Common);
            return true;
        }

        void ChargeFang()
        {
            if (FangTier < 2 || FangReady) return;
            FangReady = true;
            Fx.ChargeStep(transform.position, attackAim, 2);
        }

        // All targets in one skill receive the same boost. Spend it only after contact.
        void SpendFang()
        {
            if (!FangReady) return;
            FangReady = false;
            Fx.Burst((Vector2)transform.position + attackAim, attackAim, true);
            if (FangTier == 3 && !Dead && Hp < MaxHp)
            {
                Heal(4);
                Fx.Mend(transform.position);
            }
        }

        public bool GrantRelic(RelicId id)
        {
            if (Dead || (uint)id >= DongHwa.Zone.Relics.Count || HasRelic(id)) return false;
            acquired.Add(id);
            bonds[ForgeArts.Family(id)]++;
            RSlot=RSlot.Absorb(DongHwa.Zone.Relics.Grade(id));
            if (id == RelicId.Apple)
            {
                MaxHp += 10;
                Heal(10);
                Fx.Mend(transform.position);
            }
            return true;
        }

        // The bell restores health on the first clear of each combat room.
        public float MendAfterBattle()
        {
            if (Dead || Hp >= MaxHp || !HasRelic(RelicId.Bell)) return 0;
            float before = Hp;
            Heal(4);
            Fx.Mend(transform.position);
            return Hp - before;
        }

        void ResetRelics()
        {
            ResetSteel();
            bloodCount=0;
            echoes.Clear();
            dashRefund=bonusDash=false;
            acquired.Clear();
            ResetSkillGrowth();
            FangTier = 0;
            FangReady = false;
            MaxHp = maxHp;
            threadedUntil = 0;
            SetWard(false);
        }

        // A small silver shield beside the boots remains through a form or room change.
        // Display it away from the enemy's eye flash and the three charge diamonds.
        SpriteRenderer ward;
        float wardStart;
        void SetWard(bool ready)
        {
            if (ThimbleReady == ready) return;
            ThimbleReady = ready;
            if (ready)
            {
                if (!ward) CreateWard();
                wardStart = Time.time;
            }
            if (ward) ward.enabled = ready;
        }

        void CreateWard()
        {
            string[] rows =
            {
                "....###....",
                "..##***##..",
                "##**+++**##",
                "#*++ooo++*#",
                "#*+oo*oo+*#",
                "#*+o***o+*#",
                "#*+oo*oo+*#",
                "#+ooo*ooo+#",
                ".#+ooooo+#.",
                ".#*+ooo+*#.",
                "..#*+o+*#..",
                "...#*+*#...",
                "....###...."
            };
            var tex = new Texture2D(11, 13, TextureFormat.RGBA32, false)
                { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[tex.width * tex.height];
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < tex.width; x++)
                    pixels[(tex.height - 1 - y) * tex.width + x] = rows[y][x] switch
                    {
                        '#' => new Color32(18, 19, 36, 255),
                        '*' => new Color32(249, 253, 234, 255),
                        '+' => new Color32(118, 207, 213, 255),
                        'o' => new Color32(49, 78, 110, 255),
                        _ => default
                    };
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            ward = new GameObject("Thimble ward").AddComponent<SpriteRenderer>();
            ward.transform.SetParent(transform, false);
            ward.transform.localPosition = new Vector3(.625f, .25f);
            ward.sortingOrder = 910;
            ward.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.one * .5f, 32,
                0, SpriteMeshType.FullRect);
        }

        void DrawWard()
        {
            if (!ward || !ThimbleReady) return;
            ward.enabled = !InStory && !Dead;
            float t = (Time.time - wardStart) / .22f;
            ward.transform.localScale = Vector3.one * Mathf.SmoothStep(1.45f, 1, t);
        }

        void DisposeWard()
        {
            if (!ward || !ward.sprite) return;
            Destroy(ward.sprite.texture);
            Destroy(ward.sprite);
        }
    }
}
