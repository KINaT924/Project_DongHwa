using UnityEngine;

namespace DongHwa.Zone
{
    // 1184 x 666 전체 지도에서 수관과 물가, 풀에 묻힌 길의 위치를 따로 지정한다.
    public static class WoodlandMask
    {
        const int W = 1184, H = 666;
        public static Vector2 World(Vector2 point) => new(point.x * 80 / W - 40, 22.5f - point.y * 45 / H);

        public static readonly Vector2[][] Trails = {
            new Vector2[] { new(250,514),new(255,490),new(265,463),new(259,435),new(220,405),
                new(186,397),new(167,377),new(182,351),new(209,342),new(246,350),new(282,356),
                new(325,349),new(366,362),new(382,384),new(389,409) },
            new Vector2[] { new(268,593),new(303,572),new(321,555),new(338,533),new(373,506),
                new(396,480),new(423,461),new(458,452),new(479,431),new(471,403),new(447,381),new(441,360) },
            new Vector2[] { new(574,335),new(602,348),new(623,378),new(620,410),new(602,438),
                new(624,453),new(664,462),new(711,451),new(738,430),new(748,396),new(770,369),
                new(802,355),new(839,323),new(855,294),new(842,250) }
        };

        public static Texture2D Build()
        {
            var pixels = new Color32[W * H];
            void Stamp(int channel, int x, int y, int w, int h)
            {
                for (int j = Mathf.Max(0,y-h); j <= Mathf.Min(H-1,y+h); j++)
                for (int i = Mathf.Max(0,x-w); i <= Mathf.Min(W-1,x+w); i++)
                {
                    float u = (float)(i-x)/w, v = (float)(j-y)/h;
                    float a = Mathf.Clamp01((1-u*u-v*v)*1.45f);
                    int k = (H-1-j)*W+i;
                    if (pixels[k][channel] < a*255) pixels[k][channel] = (byte)(255*a);
                }
            }
            Vector3Int[] crowns = {
                new(58,35,112),new(257,48,64),new(345,3,76),new(425,4,53),new(553,0,67),
                new(641,21,66),new(754,36,84),new(805,8,52),new(910,54,70),new(1032,12,97),
                new(1146,39,82),new(1098,101,53),new(787,81,66),new(742,142,81),new(496,89,69),
                new(363,129,80),new(204,148,67),new(18,155,108),new(113,198,45),new(6,266,75),
                new(296,211,56),new(324,248,64),new(284,280,45),new(546,203,96),new(683,198,64),
                new(922,254,64),new(998,236,38),new(1164,219,71),new(1148,319,86),new(805,311,42),
                new(760,293,49),new(672,362,88),new(773,402,50),new(992,400,85),new(1133,430,66),
                new(922,476,59),new(1113,558,92),new(970,620,58),new(765,529,77),new(707,479,54),
                new(691,635,47),new(622,576,77),new(458,496,76),new(523,386,64),new(365,532,51),
                new(324,643,67),new(165,515,87),new(37,605,82),new(15,455,85),new(199,387,55),
                new(235,322,48),new(14,340,56),new(605,252,6)
            };
            foreach (var c in crowns) Stamp(0,c.x,c.y,c.z,c.z*2/3);
            foreach (var trail in Trails)
            for (int j=1;j<trail.Length;j++)
            {
                int n = Mathf.CeilToInt(Vector2.Distance(trail[j-1],trail[j])/2);
                for (int k=0;k<n;k++)
                {
                    var p = Vector2.Lerp(trail[j-1],trail[j],(float)k/n);
                    int r = 9 + Mathf.RoundToInt(3*Mathf.Sin(p.x*.13f+p.y*.06f));
                    Stamp(1,(int)p.x,(int)p.y,r,r);
                }
            }
            foreach (Vector2Int p in new Vector2Int[] {new(273,580),new(251,508),new(350,484),
                new(406,434),new(392,393),new(566,337),new(610,296),new(723,261),new(839,247),new(896,208)})
                Stamp(2,p.x,p.y,39,35);
            Stamp(3,99,328,48,17);
            Stamp(3,119,341,29,17);
            var tex = new Texture2D(W,H,TextureFormat.RGBA32,false,true) {wrapMode=TextureWrapMode.Clamp};
            tex.SetPixels32(pixels);
            tex.Apply(false,true);
            return tex;
        }
    }
}
