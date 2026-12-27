using UnityEngine;

namespace DongHwa.Zone
{
    // Top-down pixel maps on a 22px canvas. A shared one-pixel outline keeps
    // both weapon sets readable over bright impact effects.
    internal static class CampIcons
    {
        static readonly string[] Dagger =
        {
            "",
            "",
            "                  w",
            "      g          wc",
            "    ggygg       wec",
            "      g        wecs",
            "              wecs",
            "     ag     wwecs",
            "     yg    weecs",
            "     gya  weecs",
            "      gyaweecs",
            "      agywecs",
            "       ayrgs",
            "      ybtgyga",
            "     gttb agyyg",
            "    ybtb   aag",
            "  agttb",
            "  yygb",
            "  gryg",
            "   gg"
        };

        static readonly string[] Twins =
        {
            "",
            "",
            "   w              w",
            "   ew            we",
            "  scew          wecs",
            "   scew        wecs",
            "    scew      wecs",
            "     scew    wecs",
            "      scew  wecs",
            "       scewwecs",
            "     y  scewcs  y",
            "     gy  scew  yg",
            "      gywescewyg",
            "       gycsscyg",
            "       ary  yra",
            "      ag gyyg ga",
            "     ag   yg   ga",
            "    ag    gg    ga",
            "   ag            ga",
            "  yg              gy",
            "",
            ""
        };

        static readonly string[] Sword =
        {
            "",
            "                ywwww",
            "               yewwwe",
            "              yweewes",
            "             yweebecs",
            "            yweebecs",
            "           yweebecs",
            "   yg     yweebecs",
            "   yg    yweebecs",
            "    yg  yweebecs",
            "    gyayweebecs",
            "     gyywwbecs",
            "     agyrgwes",
            "      yrxrgyyg",
            "     pyrrgaagygg",
            "    prraag   gygg",
            "   prr       ga",
            "  ygr",
            " yryg",
            "  gga"
        };

        static readonly string[] Evade =
        {
            "",
            "",
            "          gyyyyyygg",
            "          ygggggggu",
            "          atcecttkk",
            "          atctttkk",
            "     c    atcttkk",
            "    cc    atcttkk tt",
            "   cec    uaygya ttt",
            "  cec     uywwygt",
            " ceccccc  agyygk",
            "  cec     atcttk",
            "   cec   atccttk  tt",
            "    cc  atcccttk ttt",
            "     c atccctttk",
            "      cccectttkk gg",
            "     ccecttkkkak",
            "     ttttkkbbggg",
            "     gggggg",
            ""
        };

        static readonly string[] Parry =
        {
            "",
            "          yy",
            "         yggy",
            "      ggygttgygg",
            "   gyyggteeettggyyg",
            "   ygttctteettcttgy",
            "   ggctttceekktttgg",
            "   gcttktcwwckkttag",
            "   gctkkcwwwwckkkag",
            "   gctkcwwwwwwcktag",
            "   gctcwwwyywwwctag",
            "   gctkcwwwwwwcktag",
            "    gctkcwwwwcktag",
            "    gctkkcwwckktag",
            "     gcttceekkttg",
            "      gctteekttg",
            "       gcteeatg",
            "        gctttg",
            "         yggy",
            "          yy"
        };

        static readonly string[] Recall =
        {
            "",
            "            tttt",
            "        ttteeeecctk",
            "      tceewwwweeecck",
            "    tceewwett  ttttck",
            "   teewcet        ktk",
            "  tewet       g    tk",
            " tewet      gyy     k",
            " tcet   g  ywwc",
            "tcet    ggywwc",
            "tce     gygwc",
            "tct     kygyg     g",
            "tt     kt ag    gyg",
            "tk    yg        ggg",
            " k           ktt  g",
            " kt       tttcc  g",
            "  kt   ttccewwc",
            "   ktccceewwwwc",
            "     tccceeeewc",
            "       kttcccct",
            "             tt"
        };

        static readonly string[] Slam =
        {
            "",
            "   wwwy",
            "   ewwwy",
            "   cewwwy",
            "   scecewy",
            "    scecewy",
            "     scecewy    g",
            "      scecewy  yg",
            "gg     scecewyyg    g",
            " rg     scewyry   gg",
            "  rygg   scyrrgy gg",
            "  aryyr   yygyrryg",
            "   aryyg ggagraryyg",
            "   rrpyyygggg   gg",
            "rrrpgggywwwyyggrr",
            "   rywwwwwwwwwwwygr",
            "  ygggrrgygyygrgggy",
            " rg  rr  gyprr  r  g",
            " a   r   gp  rr   a",
            "        gr    a"
        };

        static readonly string[] Roll =
        {
            "",
            "             y",
            "       ggyyygyy",
            "     gyygggggyyy",
            "   gygg      yyg",
            "  gyg        yg",
            "  yg    tttt y",
            " gg   tceeeect",
            " gg  tcectttte",
            " g   tce  ct  gt",
            " g   tt  cec   gt  g",
            "     kk  tttk  tt  g",
            "      kt    kttt   g",
            "   y   kttttttk   yg",
            "  gy    kkkkkk   gyg",
            " gyy           gyyg",
            "gyyyggg     ggyygg",
            " gyygggyyyyyyygg",
            "  gy   gggggg",
            "   y"
        };

        static readonly string[] Hood =
        {
            "",
            "         rrrr",
            "       rpppprr",
            "      rppgrrrrr",
            "     rpgrrrrrrar",
            "    rpprraaarraar",
            "    rprraaaaaarar",
            "   rprraaaaaaaaraa",
            "   rprradxxxxdaara",
            "   rrradxxxxxxdara",
            "   rrraxxxxxxxxara",
            "   rpradxxxxxxdara",
            "    rpradxxxxdarr",
            "     rprraaaarrp",
            "    rrarrgyygrrarr",
            "   rprrrauyyarararr",
            "   rprarrrggrrraarr",
            "  rprrarrrarrarrarr",
            "  rraarrrraarraarrr",
            "  aaaarrrraarraarra",
            "     aaa     aaa"
        };

        static readonly string[] Scarf =
        {
            "",
            "",
            "",
            "        tttttttt",
            "      tceeettttctt",
            "     tecckbbbbkkcet",
            "    tcckkkxxxxxxkte",
            "    tccctkkkxxkktet",
            "    tcttccettttectk",
            "    kctbktteeecttkk",
            "     kcttkkkktttkb",
            "     ckkctttttkkb",
            "    tctkkbbbbbb",
            " tttcecttkkttt",
            "ctyttcckctect",
            "tywyttkkcetkk",
            "ctytkkktgttk",
            "ttkk ktywyk",
            "    ttecttk",
            "    tttkkk",
            "    tk"
        };

        static readonly string[] Dash =
        {
            "                      ",
            "                gyyw  ",
            "             ryeeww   ",
            "           ryewwwg    ",
            "         ryeewwwg   p ",
            "    dddrppewwwgg  rr  ",
            "        wwwegg  rpp   ",
            "      wyewgg   rp     ",
            "    g  wwgg  pp       ",
            "  gyyggy   yy  rrr    ",
            "  ugrwyg  wp rpp      ",
            "   grggygyrpp         ",
            "  uwug gyg       rr   ",
            " gyu  g yg  r rpp     ",
            " gy  ug  g rpp        ",
            "   rrr   pp      r    ",
            "       yr     rrr     ",
            "     pg     rr        ",
            "   pp     r           ",
            "  r                   ",
            "                      ",
            "                      "
        };

        static readonly string[] Ring =
        {
            "                      ",
            "     rrppyyggg        ",
            "   rpgyyywwwyygg      ",
            "  rpyy   rrrppyyg     ",
            " ry     r  r  rpyg    ",
            " r     g  gy    ryy   ",
            "        g yy  g  pyy  ",
            "   p    gywygg    pyg ",
            "  rpggyyywwwyyygg  py ",
            " py    gyywyg      ry ",
            " yy   g gywy g      p ",
            " gy     yyy      r  r ",
            " gy    gg y     rp  r ",
            "  yy      g    py     ",
            "  gyg        rpyg  p  ",
            "   gyygpprrppywg  pr  ",
            "    gyyyywwwyg   pp   ",
            "     rrpppp    ppr    ",
            "          rrrr        ",
            "                      ",
            "                      ",
            "                      "
        };

        static readonly string[] Fork =
        {
            "                      ",
            "    w           w     ",
            "   wg           gw    ",
            "  wy             yw   ",
            "  wy             yw   ",
            " ywg             gwy  ",
            " ywg    p   p    gwy  ",
            " ywg   py   yp   gwy  ",
            " gywg   y   y   gwyg  ",
            "  ywyg   w w   gywy   ",
            "  gwwyg  gwg  gywwg   ",
            "   gywwygywgygwwyg    ",
            "    gyywyywyywyyg     ",
            "     rppywyywypr      ",
            "    p   ywwwy   p     ",
            "   r  pgwwywwgp  r    ",
            "     rywg w gwyr      ",
            "    pgg   g   ggp     ",
            "   rg     r     gr    ",
            "                      ",
            "                      ",
            "                      "
        };

        public static Color32 GradeColor(LootGrade grade) => grade switch
        {
            LootGrade.Rare => new(119,213,255,255),
            LootGrade.Unique => new(221,164,255,255),
            LootGrade.Legendary => new(255,188,81,255),
            _ => new(241,231,204,255)
        };

        static Color32 Dye(char key) => key switch
        {
            'w' => new(255,249,222,255),
            'e' => new(196,238,255,255),
            'c' => new(112,222,204,255),
            't' => new(56,143,146,255),
            'k' => new(40,80,103,255),
            'b' => new(33,48,72,255),
            's' => new(94,118,154,255),
            'a' => new(117,31,52,255),
            'd' => new(66,22,48,255),
            'g' => new(224,152,69,255),
            'y' => new(255,225,148,255),
            'u' => new(149,83,46,255),
            'p' => new(255,100,77,255),
            'r' => new(206,35,61,255),
            'x' => new(24,14,33,255),
            _ => RunHudArt.Ink
        };

        public static void Paint(RunHudArt a,int index,bool hood,RSkillKind skill=RSkillKind.Strike,int blade=0)
        {
            string[] map = index switch
            {
                0 => !hood ? Dagger : blade switch { 1=>Dagger, 2=>Twins, _=>Sword },
                1 => hood ? Parry : Evade,
                2 => !hood ? Recall : skill switch { RSkillKind.Dash=>Dash, RSkillKind.Ring=>Ring, RSkillKind.Fork=>Fork, _=>Slam },
                3 => Roll,
                _ => hood ? Scarf : Hood
            };
            a.Clear();
            for (int y=0; y<map.Length; y++)
            for (int x=0; x<map[y].Length; x++)
                if (map[y][x]!=' ') a.Gem(x,21-y,1,RunHudArt.Ink);
            for (int y=0; y<map.Length; y++)
            for (int x=0; x<map[y].Length; x++)
                if (map[y][x]!=' ') a.Pixel(x,21-y,Dye(map[y][x]));
            a.Apply();
        }
    }
}
