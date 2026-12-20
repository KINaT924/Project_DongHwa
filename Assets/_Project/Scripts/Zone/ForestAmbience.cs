using UnityEngine;

namespace DongHwa.Zone
{
    // 카메라 주변의 낙엽을 월드 좌표로 움직인다. 화면 경계 밖에서만 순환시킨다.
    sealed class ForestAmbience
    {
        readonly SpriteRenderer[] leaves = new SpriteRenderer[14];
        readonly Texture2D texture;
        readonly Sprite sprite;
        readonly Transform root;
        readonly Vector2[] origin = new Vector2[14];
        // 풀길이 끊기는 지점에서 다음 빈터 쪽으로만 반딧불이 흩어진다.
        static readonly Vector4[] Crossings = {
            new(223,635,265,590),new(268,588,305,557),new(238,506,296,488),
            new(186,373,235,348),new(327,350,370,368),new(413,462,458,448),
            new(405,383,452,361),new(508,347,571,336),new(610,420,664,461),
            new(730,434,749,385),new(789,359,843,311),new(620,286,681,262),
            new(764,262,826,257),new(865,214,944,205)
        };
        readonly SpriteRenderer[] fireflies = new SpriteRenderer[Crossings.Length*5];
        readonly Texture2D glow;
        readonly Sprite lightSprite;

        public ForestAmbience(Transform parent)
        {
            root = new GameObject("Autumn leaves").transform;
            root.SetParent(parent, false);
            texture = new Texture2D(6, 5, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            string[] mask = { "10....", ".1202.", ".1222.", "..2333", "..2..." };
            Color[] palette = { Color.clear, new(.48f,.25f,.19f), new(1,.67f,.26f), new(1,.93f,.67f) };
            for (int y=0; y<5; ++y)
                for (int x=0; x<6; ++x)
                    texture.SetPixel(x,y,mask[y][x]=='.' ? Color.clear : palette[mask[y][x]-'0']);
            texture.Apply(false,true);
            sprite = Sprite.Create(texture,new Rect(0,0,6,5),Vector2.one*.5f,32,0,SpriteMeshType.FullRect);
            glow = new Texture2D(13,13,TextureFormat.RGBA32,false) { filterMode=FilterMode.Point };
            for (int y=-6;y<=6;y++)
            for (int x=-6;x<=6;x++)
            {
                float d=x*x+y*y;
                glow.SetPixel(x+6,y+6,d<=2 ? new Color(1,1,.84f) : new Color(1,.8f,.2f,.55f*Mathf.Exp(-d*.12f)));
            }
            glow.Apply(false,true);
            lightSprite = Sprite.Create(glow,new Rect(0,0,13,13),Vector2.one*.5f,32,0,SpriteMeshType.FullRect);
            for (int i=0;i<fireflies.Length;i++)
            {
                var f=new GameObject("Firefly").AddComponent<SpriteRenderer>();
                f.transform.SetParent(root,false);
                f.sprite=lightSprite;
                f.sortingOrder=-6500;
                fireflies[i]=f;
            }
            var random = new System.Random(764);
            for (int i=0; i<leaves.Length; i++)
            {
                origin[i] = new Vector2(random.Next(0,2300), random.Next(0,1400)) * .01f;
                var leaf = new GameObject("Leaf").AddComponent<SpriteRenderer>();
                leaf.transform.SetParent(root,false);
                leaf.sprite = sprite;
                leaf.sortingOrder = i%3==0 ? 4000 : -8100;
                leaf.color = i%2==0 ? new Color(1,.52f,.32f,.86f) : new Color(1,1,.8f,.78f);
                leaves[i] = leaf;
            }
        }

        public void Draw(Vector3 camera, bool visible, bool forest)
        {
            if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
            if (!visible) return;
            for (int i=0;i<fireflies.Length;i++)
            {
                var f=fireflies[i];
                var edge=Crossings[i/5];
                var start=WoodlandMask.World(new Vector2(edge.x,edge.y));
                float u=Mathf.Repeat(Time.time*.26f+i/5*.37f-i%5*.075f,1.45f);
                f.enabled=forest && u<1 && ((Vector2)camera-start).sqrMagnitude<225;
                if (!f.enabled) continue;
                var end=WoodlandMask.World(new Vector2(edge.z,edge.w));
                float wave=Mathf.Sin(u*Mathf.PI);
                f.transform.position=Vector2.Lerp(start,end,u)+new Vector2(.23f*Mathf.Sin(i+u*11),
                    .48f+.26f*Mathf.Cos(i*5+u*9)+wave*.24f);
                f.color=new Color(1,1,1,wave*(.82f+.18f*Mathf.Sin(Time.time*6+i)));
            }
            for (int i=0; i<leaves.Length; i++)
            {
                float t=Time.time * (.32f + i%7*.034f), a=t*2+i*4;
                float x=origin[i].x + t*.76f + Mathf.Sin(a)*.52f;
                float y=origin[i].y - t*.85f + Mathf.Sin(a*.6f)*.16f;
                var tr=leaves[i].transform;
                tr.position=new Vector3(camera.x+Mathf.Repeat(x-camera.x,23)-11.5f,
                    camera.y+Mathf.Repeat(y-camera.y,14)-7,0);
                tr.localRotation=Quaternion.Euler(0,0,Mathf.Sin(a)*65);
                tr.localScale=new Vector3(1,Mathf.Cos(a*1.8f),1)*(.7f+i%3*.16f);
            }
        }

        public void Dispose()
        {
            Object.Destroy(sprite);
            Object.Destroy(texture);
            Object.Destroy(lightSprite);
            Object.Destroy(glow);
        }
    }
}
