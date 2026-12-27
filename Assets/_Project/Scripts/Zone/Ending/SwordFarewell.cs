using UnityEngine;
using static DongHwa.Zone.CottageEffects;

namespace DongHwa.Zone
{
    // Keep the arena, camera, crown and live player. Only the spirit and blade are temporary.
    sealed class SwordFarewell : System.IDisposable
    {
        readonly GameObject root = new("Sword farewell");
        readonly Player hero;
        readonly Vector2 feet, side;
        readonly Sprite[] poses = new Sprite[12];
        readonly Sprite halo, steel;
        readonly SpriteRenderer blade, spirit, backlight, heart, gleam;
        readonly SpriteRenderer[] sparks = new SpriteRenderer[22];
        readonly float length;
        bool received;
        static readonly Color Ruby = new Color32(255, 42, 67, 255);
        static readonly Color Amber = new Color32(255, 199, 121, 255);

        SpriteRenderer Layer(string name, Sprite sprite, int order)
        {
            var layer = new GameObject(name).AddComponent<SpriteRenderer>();
            layer.transform.SetParent(root.transform, false);
            layer.sortingOrder = 1100 + order;
            layer.sprite = sprite;
            layer.enabled = false;
            return layer;
        }

        public SwordFarewell(Player player, int weapon)
        {
            hero = player;
            feet = hero.transform.position;
            side = feet.x > 0 ? Vector2.left : Vector2.right;
            hero.StoryPose(side, false);
            var sheet = Resources.Load<Texture2D>("CodaActors");
            for (int i = 0; i < poses.Length; i++)
                poses[i] = Sprite.Create(sheet, new Rect(i*128,0,128,144), new Vector2(.5f,12f/144),
                    60, 0, SpriteMeshType.FullRect);
            int grade = weapon == 0 ? 0 : player.BladeGrade;
            steel = Sprite.Create(Resources.Load<Texture2D>("CodaSteel"),
                new Rect(80*weapon,112*(2-grade),80,112), new Vector2(.5f,32f/112), 54, 0, SpriteMeshType.FullRect);
            steel.name = weapon == 0 ? "단검" : player.BladeName;
            length = (weapon switch { 0 => 30, 1 => 67, 2 => 56, _ => 39 }) / 54f;
            halo = Gradient(false);
            backlight = Layer("Afterglow", halo, 0);
            blade = Layer("Last weapon", steel, 1);
            gleam = Layer("Edge light", halo, 2);
            spirit = Layer("Silver remnant", poses[0], 3);
            spirit.flipX = side.x < 0;
            heart = Layer("Heart light", halo, 4);
            for (int i = 0; i < sparks.Length; i++) sparks[i] = Layer("Ember", halo, 5);
        }

        static float Ease(float a, float b, float t) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));

        public void Draw(float t)
        {
            var up = Vector2.up;
            var chest = feet + up*.94f;
            if (!received && t >= .24f)
            {
                hero.ReceiveSpirit(side);
                received = true;
            }
            float lift = Ease(.18f, 1.07f, t);
            float rise = Ease(1.02f, 2.12f, t);
            float bow = Ease(2.25f, 2.76f, t) - Ease(2.98f, 3.46f, t);
            float flight = Ease(3.58f, 4.56f, t);
            float merge = Ease(4.12f, 4.6f, t);
            float touch = Ease(4.11f, 4.54f, t) - Ease(4.58f, 5.42f, t);
            float release = Ease(0, .25f, t) - Ease(.25f, .84f, t);
            float arc = Mathf.Sin(lift*Mathf.PI);
            var grip = feet + side*(.32f + 1.85f*lift) + up*(.7f + .41f*arc - .14f*lift);
            var tip = grip + up*length;
            float shine = Ease(.19f,.41f,t) - Ease(1.29f,2.06f,t);
            Paint(blade, grip, Vector2.one, Tint(Color.white,shine));
            Paint(gleam, tip, Vector2.one*(.9f+shine), Tint(Amber,shine*.94f));

            var resting = feet + side*2.17f + up*(1.76f + .052f*Mathf.Sin(4.3f*t));
            var center = Vector2.Lerp(Vector2.Lerp(tip,resting,rise),chest,flight)
                + up*(.28f*Mathf.Sin(flight*Mathf.PI));
            float scale = (.12f + .88f*rise)*(1-.95f*merge);
            float visible = Ease(1.02f,1.65f,t)*(1-merge);
            spirit.sprite = poses[Mathf.RoundToInt(bow*(poses.Length-1))];
            Paint(backlight, center, Vector2.one*(3.8f + rise), Tint(Ruby, .32f*shine+.53f*visible));
            Paint(spirit, center - up*scale, Vector2.one*scale, Tint(Color.white,.94f*visible));
            Paint(heart, chest, Vector2.one*(2.7f + touch), Tint(Color.Lerp(Amber,Ruby,touch*.64f),release*.74f+touch*.93f));

            for (int i = 0; i < sparks.Length; i++)
            {
                float f = i/(float)sparks.Length;
                float a = 2.4f*i + t*2.8f;
                float sweep = Ease(3.48f+f*.49f,4.55f+f*.58f,t);
                var drift = side*(Mathf.Cos(a)*(.39f+f*.47f)) + up*(Mathf.Sin(a)*(.49f+f*.72f));
                var ember = Vector2.Lerp(Vector2.Lerp(tip,resting,rise) + drift*rise, chest, sweep);
                float alpha = Ease(.61f+f,1.38f+f,t)*(1-sweep)*(.7f+.29f*Mathf.Sin(2*a));
                Paint(sparks[i],ember,Vector2.one*(.12f+.14f*f),Tint(i%3==0?Ruby:Amber,alpha));
            }
        }

        public void Dispose()
        {
            Object.Destroy(root);
            foreach (var sprite in poses) Object.Destroy(sprite);
            Object.Destroy(steel);
            if (halo) Object.Destroy(halo.texture);
            Object.Destroy(halo);
        }
    }
}
