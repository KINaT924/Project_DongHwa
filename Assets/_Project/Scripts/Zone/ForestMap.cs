using UnityEngine;

namespace DongHwa.Zone
{
    // 원화의 좌상단 기준 좌표. 이동 판정은 발 위치 기준으로 줄기와 뿌리만 막는다.
    public static class ForestMap
    {
        public static Vector2 World(float x, float y) => new(x * (80f / 1672) - 40, 22.5f - y * (45f / 941));
        public static readonly Vector2 Start = World(306, 907);
        public static readonly Vector2 Door = World(1367, 256);

        // x, y, 가로 반경, 세로 반경
        static readonly Vector4[] Obstacles =
        {
            new(137,469,104,55), new(86,170,40,21), new(29,320,45,29), new(157,340,21,13),
            new(293,294,41,24), new(333,531,27,16), new(284,616,22,17), new(150,603,55,21),
            new(224,824,65,37), new(520,830,32,25), new(426,749,26,12), new(432,608,26,20),
            new(397,462,25,16), new(447,417,28,13), new(431,355,18,12), new(514,251,35,19),
            new(571,331,22,17), new(590,481,46,16), new(645,764,41,23), new(720,791,16,12),
            new(739,631,26,19), new(821,665,18,12), new(877,883,38,24), new(981,916,20,17),
            new(769,403,74,39), new(703,187,37,21), new(603,87,37,16), new(404,136,28,16),
            new(876,207,19,12), new(918,107,27,14), new(965,339,31,15), new(1048,286,46,20),
            new(1117,310,38,18), new(1120,166,42,21), new(960,402,20,11), new(946,600,58,31),
            new(1089,642,29,17), new(1081,461,23,18), new(1136,465,20,14), new(1162,585,18,11),
            new(985,730,29,17), new(1080,814,44,23), new(1190,704,27,15), new(1296,433,34,20),
            new(1418,448,64,18), new(1411,643,56,31), new(1312,747,38,21), new(1579,682,31,20),
            new(1584,868,61,30), new(1635,522,41,26), new(1546,211,27,14), new(1287,173,23,19),
            new(1503,254,50,17), new(905,52,36,18), new(26,753,35,21), new(47,540,31,17)
        };

        public static bool CanStand(Vector2 pos)
        {
            if (!ForestRoutes.Inside(pos)) return false;
            float x = (pos.x + 40) * (1672f / 80), y = (22.5f - pos.y) * (941f / 45);
            if (x < 22 || x > 1650 || y < 48 || y > 921) return false;
            if (x > 1286 && x < 1470 && y > 103 && y < 246) return false;
            foreach (var o in Obstacles)
            {
                float dx = (x - o.x) / (o.z + 5), dy = (y - o.y) / (o.w + 4);
                if (dx * dx + dy * dy <= 1) return false;
            }
            return true;
        }

        public static Vector2 Move(Vector2 p, Vector2 delta)
        {
            // 큰 프레임 간격에서도 회피와 찌르기가 얇은 장애물을 건너뛰지 않도록 나눈다.
            int steps = Mathf.Max(1, Mathf.CeilToInt(delta.magnitude / 0.12f));
            delta /= steps;
            for (int i = 0; i < steps; ++i)
            {
                Vector2 next = p + delta;
                if (CanStand(next)) p = next;
                else if (CanStand(new(next.x, p.y))) p.x = next.x;
                else if (CanStand(new(p.x, next.y))) p.y = next.y;
            }
            return p;
        }
    }
}
