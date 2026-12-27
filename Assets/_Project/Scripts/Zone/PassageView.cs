using UnityEngine;
using static UnityEngine.Mathf;

namespace DongHwa.Zone
{
    // A matching sign at the threshold and on the minimap lets the player read
    // a return path, a new passage and the one-way royal entrance without hue.
    sealed class PassageView : System.IDisposable
    {
        public enum Mark { Shut, New, Visited, Crown, Home, Shop, Commander, Elite, Cache, Fang }
        readonly Mark[] marks = new Mark[4];
        readonly SpriteRenderer[] gates, signs = new SpriteRenderer[4], lights = new SpriteRenderer[4];
        readonly float[] litAt = new float[4];
        readonly Texture2D sheet;
        readonly Sprite jewel, check, crown, glow, coin, pennant, horns, flask, fang;
        static readonly Color Brass = new Color32(255,178,60,255);
        static readonly Color Cold = new Color32(95,214,229,255);
        static readonly Color Ruby = new Color32(255,24,36,255);

        public PassageView(SpriteRenderer[] gates)
        {
            this.gates=gates;
            const int n=96;
            var pixels=new Color32[n*n];
            for (int y=0; y<32; y++)
            for (int x=0; x<32; x++)
            {
                float d=Clamp01(1-Vector2.Distance(new Vector2(x,y),new Vector2(15.5f,15.5f))/16);
                pixels[y*n+x]=new Color(1,1,1,d*d);
            }

            void Carve(int ox,int oy,params string[] rows)
            {
                int w=rows[0].Length;
                for(int pass=0;pass<2;pass++)
                for(int y=0;y<rows.Length;y++)
                for(int x=0;x<rows[y].Length;x++)
                {
                    char m=rows[y][x];
                    if (m=='.') continue;
                    int pos=ox+16-w/2+x+(oy+16+rows.Length/2-y)*n;
                    if(pass==0)
                    {
                        for(int j=-1;j<=1;j++) for(int i=-1;i<=1;i++)
                            pixels[pos+i+j*n]=new Color32(24,12,24,245);
                    }
                    else pixels[pos]=m switch {
                        '*' => new Color32(255,250,211,255),
                        '+' => new Color32(244,169,62,255),
                        'o' => new Color32(247,28,70,255),
                        '-' => new Color32(149,80,44,255),
                        _ => new Color32(131,229,222,255)
                    };
                }
            }
            Carve(0,32,
                ".....*.....",
                "....*+*....",
                "...*+.+*...",
                "..*+...+*..",
                ".*+..*..+*.",
                "*+..***..+*",
                ".+...*...+.",
                "..+.....+..",
                "...+...+...",
                "....+.+....",
                ".....+.....");
            Carve(32,32,
                "..........**",
                ".........**x",
                "........**x.",
                ".......**x..",
                ".*....**x...",
                "***..**x....",
                ".*****x.....",
                "..***x......",
                "...xx.......");
            Carve(32,0,
                ".........*.........",
                "........*+*........",
                "*........*........*",
                "+*......*+*......*+",
                ".+*....*+++*....*+.",
                ".++*..*+---+*..*++.",
                "..++**+-+o+-+**++..",
                "..-+++++o*o+++++-..",
                "...-+++-+o+-+++-...",
                "...+-----------+...",
                "...*************...",
                "...+++++++++++++...");
            Carve(64,0,Seal(Mark.Shop));
            Carve(64,32,Seal(Mark.Commander));
            Carve(0,64,Seal(Mark.Elite));
            Carve(32,64,Seal(Mark.Cache));
            Carve(64,64,Seal(Mark.Fang));
            sheet=new Texture2D(n,n,TextureFormat.RGBA32,false)
            {
                name="Thorn gate heraldry",filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
            };
            sheet.SetPixels32(pixels);
            sheet.Apply(false,true);
            Sprite Cell(int x,int y)=>Sprite.Create(sheet,new Rect(x,y,32,32),Vector2.one*.5f,32,0,SpriteMeshType.FullRect);
            fang=Cell(64,64);
            coin=Cell(64,0); pennant=Cell(64,32); horns=Cell(0,64); flask=Cell(32,64);
            glow=Cell(0,0); crown=Cell(32,0); jewel=Cell(0,32); check=Cell(32,32);
            for(int i=0;i<gates.Length;i++)
            {
                var g=gates[i];
                SpriteRenderer Add(string name,int offset)
                {
                    var layer=new GameObject(name).AddComponent<SpriteRenderer>();
                    layer.transform.SetParent(g.transform,false);
                    layer.sortingLayerID=g.sortingLayerID;
                    layer.sortingOrder=g.sortingOrder+offset;
                    layer.enabled=false;
                    return layer;
                }
                signs[i]=Add("Story seal",2);
                lights[i]=Add("Threshold light",1);
                lights[i].sprite=glow;
            }
        }

        // The same silhouettes are stamped on the minimap and over the gate.
        static readonly string[] Coin = {
            "....+++++....","..+*****++...",".+**++++*++..","++*+---+*+++.",
            "+*+--+--+*++-","+*+-+*+-+*++-","+*+-+*+-+*++-","+*+--+--+*++-",
            "++*+---+*+++-",".++****+++--.","..+++++++--..","....-----...."
        };
        static readonly string[] Banner = {
            "..*..........",".*+*.........","..+********..","..+o+oooooo+.",
            "..+oo+oo*ooo+","..+ooo+***o+.","..+ooooo*o+..","..+oooooo+...",
            "..+******....","..+..........","..+..........","..+..........","..+.........."
        };
        static readonly string[] Antlers = {
            "*...........*","*+.........+*","+*...o.....*+","**+..oo...+**",
            ".+*+.ooo.+*+.","..+*******+..","...*ooooo*...","...*.*o*.*...",
            "....+ooo+....",".....*o*.....",".....+*+....."
        };
        static readonly string[] Vial = {
            "....+++....","...*****...","....*.*....","....*.*....","...*...*...",
            "..*..x..*..",".*.xxxxx.*.","*.*xxxxxxx*","*.*xxxxxxx*","*.xxxxxxx.*",
            ".*xxxxxxx*.","..*******.."
        };
        static readonly string[] Tooth = {
            "...+++++...",".+**ooo**+.","+*ooooooo*+","**oo**ooo**","+*oo*oooo*+",
            ".+*ooooo*+.","..++ooo++..","...+***+...","...+**+....","...**+.....","..**......."
        };
        internal static string[] Seal(Mark mark) => mark switch {
            Mark.Shop=>Coin, Mark.Elite=>Antlers, Mark.Commander=>Banner, Mark.Cache=>Vial, Mark.Fang=>Tooth, _=>null
        };
        internal static Mark Symbol(TrialMap.Node node) => node.Kind switch {
            RoomKind.Shop=>Mark.Shop,
            _ when node.Drop.HasValue=>Mark.Fang,
            _ when node.Cleared=>Mark.Visited,
            _ when node.HasCommander=>Mark.Commander,
            RoomKind.Elite=>Mark.Elite,
            RoomKind.Cache or RoomKind.Shrine=>Mark.Cache,
            _=>Mark.New
        };

        public void Set(int i,Mark mark)
        {
            marks[i]=mark;
            var gate=gates[i];
            var sign=signs[i];
            var light=lights[i];
            bool home=mark==Mark.Home, royal=mark==Mark.Crown, seen=mark==Mark.Visited;
            litAt[i]=Time.time;
            light.enabled=mark==Mark.Home;
            sign.enabled=light.enabled && !home;
            if(mark==Mark.Shut)return;
            float inv=1/gate.transform.localScale.x;
            light.transform.localPosition=new Vector2(0,.08f);
            light.transform.localScale=new Vector3(4.8f,1.32f,1);
            sign.sprite=mark switch {
                Mark.Crown=>crown, Mark.Visited=>check, Mark.Shop=>coin, Mark.Commander=>pennant,
                Mark.Elite=>horns, Mark.Cache=>flask, Mark.Fang=>fang, _=>jewel
            };
            sign.transform.localScale=Vector3.one*inv*(royal?1.36f:seen?.88f:1.02f);
        }

        public void Draw(Vector2? observer=null,Vector2[] exits=null)
        {
            for(int i=0;i<marks.Length;i++)
            {
                if(!gates[i].enabled || marks[i]==Mark.Shut)continue;
                bool close=!observer.HasValue || (observer.Value-(exits??ZoneRun.Thresholds)[i]).sqrMagnitude<12.25f;
                lights[i].enabled=close;
                signs[i].enabled=close && marks[i]!=Mark.Home;
                if(!close)continue;
                bool royal=marks[i]==Mark.Crown, seen=marks[i]==Mark.Visited;
                float age=Time.time-litAt[i];
                float pulse=.5f+.5f*Sin(3.6f*Time.time+.81f*i);
                var tint=royal||marks[i]==Mark.Shop?Brass:seen||marks[i]==Mark.Cache?Cold:Ruby;
                tint.a=(royal?.64f:seen?.20f:.38f)+pulse*.13f+.21f*Clamp01(1-age/.46f);
                lights[i].color=tint;
                if(!signs[i].enabled)continue;
                float reveal=SmoothStep(0,1,age/.22f);
                float y=(royal?1.62f:1.43f)+.08f*pulse-.41f*(1-reveal);
                signs[i].transform.localPosition=new Vector2(0,Round(y*32)/32);
                signs[i].color=new Color(1,1,1,reveal*(seen?.75f:1f));
            }
        }
        public void Dispose()
        {
            foreach(var sign in signs) if(sign)Object.Destroy(sign.gameObject);
            foreach(var light in lights) if(light)Object.Destroy(light.gameObject);
            Object.Destroy(fang);
            Object.Destroy(coin);
            Object.Destroy(pennant);
            Object.Destroy(horns);
            Object.Destroy(flask);
            Object.Destroy(glow);
            Object.Destroy(jewel);
            Object.Destroy(check);
            Object.Destroy(crown);
            Object.Destroy(sheet);
        }
    }
}
