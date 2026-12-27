using UnityEngine;

namespace DongHwa.Zone
{
    // Hand-pixelled on a 20 x 20 grid. The small icons all share a cool
    // outline, with a separate highlight ramp for red silk, metal and brass.
    internal static class RelicArt
    {
        public static void Draw(RunHudArt art, RelicId id)
        {
            if(id>=RelicId.Mirror)
            {
                var shape=id switch {
                    RelicId.Mirror=>"    ccc    |  cgSSSgc  | cgiwSdSgc | cgiSddSgc | cgSdSiigc |  cgSSSgc  |    cgc    |    bGb    |    cgc    |     G     ",
                    RelicId.Glove=>"  B  B     | cgc Gc B  | cgc Gc Gc | cgc Gc GcB|  ccccccGc |B  cGyGccc |cGcbbGbbcb | bccbbbcb  |  bccccc   |  GgyygG   ",
                    RelicId.Heart=>"           |  RxR  RxR | RXpxRRxXXR| xXpXxxXXxR| RXXxXXXxxr|  RxxXXXxr |   Rxxxxr  |    Rxxr   |     Rr    ",
                    RelicId.Napkin=>"    sw     |   swws    |  swwwws   | swwxxwws  | swxRXxwws |swwRrRxwwws|sswwRwwSSSs|  sSwwss   |    ss     ",
                    RelicId.Crown=>"     y     |y   cgc   y|gc  gyg  cg|cggcgGgcggc|cGgGcXcGgGc| cGcXRXcGc | cGgcXcgGc | cccGgGccc | GgyyyyygG ",
                    _=>"     R   T |  T XXR T  |  t RrRT   |   tTTt  l |  l t TTt  | T Tt   T  |  t T  T   |   TTtT    | lT t      "
                };
                var lines=shape.Split('|');
                art.Clear();
                for(int pass=0;pass<2;pass++)
                for(int y=0;y<lines.Length;y++)
                for(int x=0;x<lines[y].Length;x++)
                {
                    if(lines[y][x]==' ') continue;
                    if(pass==0) art.Gem(x+4,14-y,1,RunHudArt.Ink);
                    else art.Pixel(x+4,14-y,Dye(lines[y][x]));
                }
                art.Apply();
                return;
            }
            Rows(art, id switch
            {
                RelicId.Apple => Apple,
                RelicId.Whetstone => Whetstone,
                RelicId.Hourglass => Hourglass,
                RelicId.Bell => Bell,
                RelicId.Thimble => Thimble,
                RelicId.Thorn => Thorn,
                RelicId.Buckle => Buckle,
                RelicId.Thread => Thread,
                RelicId.Boots => Boots,
                RelicId.Knot => Knot,
                _ => null
            });
        }

        public static void DrawBottle(RunHudArt art) => Rows(art, Bottle);
        public static void DrawDoor(RunHudArt art) => Rows(art, Door);

        static Color32 Dye(char ink) => ink switch
        {
            'o' => new(26, 11, 25, 255),
            'r' => new(91, 17, 42, 255),  'R' => new(155, 24, 47, 255),
            'x' => new(220, 44, 54, 255), 'X' => new(253, 91, 76, 255),
            'p' => new(255, 165, 118, 255),
            'b' => new(80, 42, 42, 255),   'B' => new(134, 68, 41, 255),
            'c' => new(197, 112, 54, 255), 'G' => new(237, 165, 71, 255),
            'g' => new(255, 215, 120, 255),'y' => new(255, 241, 183, 255),
            'd' => new(48, 39, 65, 255),   'D' => new(82, 77, 105, 255),
            's' => new(130, 136, 160, 255),'S' => new(181, 203, 213, 255),
            'i' => new(221, 244, 239, 255),'w' => new(255, 251, 230, 255),
            't' => new(30, 77, 78, 255),   'T' => new(58, 133, 121, 255),
            'l' => new(133, 201, 127, 255),
            _ => default
        };

        static void Rows(RunHudArt art, string[] rows)
        {
            art.Clear();
            if (rows != null)
            {
                int top = (20 + rows.Length) / 2 - 1;
                for (int y = 0; y < rows.Length; y++)
                    for (int x = 0; x < rows[y].Length; x++)
                        art.Pixel(x, top-y, Dye(rows[y][x]));
            }
            art.Apply();
        }

        static readonly string[] Apple =
        {
            "        oo   ooooo",
            "       oGbo oTllTo",
            "       oBcooTlTto",
            "        oboTTtto",
            "    oooooboToo",
            "   oXXxxobooXxRoo",
            "  oXpXXxRrrXXXxRRo",
            " opwpXXXRXXXXxxRro",
            " oXpXXXXXXXxxxRRrro",
            " oXXxxxxXxxxxxRRrro",
            " oXxxxxxxxxxxRRRrro",
            " oxxxxRRxxxRRRRrrRo",
            "  oxxRRRRRRRRRrrRo",
            "  oRxRRRRRRrrrRrro",
            "   oRRrrrrrrrRrro",
            "    oRrrrrrrrrro",
            "     orrrroorro",
            "      oooo  oo"
        };

        static readonly string[] Whetstone =
        {
            "              ooooo",
            "            ooSiiio",
            "           oiwiSSo",
            "          oiwiSSo",
            "   g     oiwiSso",
            "  gwg   oiwiSso",
            "   g   oiwiSso",
            "     ooiwiSso",
            "    ogowSSsooooo",
            "    oGgosDoiiiiioo",
            "    obGgoySssssssSo",
            "    oBbggoDssssDDDo",
            "   oBcoooGsDDDDDDdo",
            "  oBcoSsoooDDddDdo",
            " obcoDssDDDDDDdoo",
            "ogboDssDDDdddoo",
            "oGgoDddDdddoo",
            " oo oDDddoo",
            "     oooo"
        };

        static readonly string[] Hourglass =
        {
            "  oooooooooooooooo",
            "  oGyyggGGGGccGcBo",
            "   oBcccccccccBbo",
            "   ogowSSsssssogo",
            "   oGoiwstttSsoGo",
            "   oGoSiyggGgsoGo",
            "   ocoosggGcsooBo",
            "   oco osGcso oBo",
            "   oBo  oGgo  oBo",
            "   ogo  oGco  oGo",
            "   oGo oSgiso oco",
            "   ocooiTcttsooBo",
            "   oGoSiTgTtDsoBo",
            "   oGoiwygGTssoGo",
            "   ogoiggGGccsogo",
            "   oGooBccBcBooGo",
            "  oGyggGGGGGGccGco",
            "  oGBBBccBBccBBBbo",
            "  oooooooooooooooo"
        };

        static readonly string[] Bell =
        {
            "       ooooo",
            "      oiwSiso",
            "      oSo oDo",
            "      osdooso",
            "       ogGBo",
            "     ooSiissoo",
            "    oiwiSSssDDo",
            "   oiwiSSssDsDdo",
            "   oiiSSssDDsDdo",
            "   oiSSSssDdsDdo",
            "   oiSSSssDdsDdo",
            "  oiSSSsssDDssDdo",
            "  oggyggGGGcccBbo",
            " oiiSSSSSsssssDDdo",
            "owwiSSSsssssssssDdo",
            "osoDDddddddddddooso",
            " ooobbbGggcbbbbboo",
            "    oooGgBcooooo",
            "        ooo"
        };

        static readonly string[] Thimble =
        {
            "       oooooo",
            "     ooyyggGcoo",
            "    oygyggcGcBBo",
            "    ogyGcGcGcBbo",
            "    ogygGcccBcbo",
            "   oygcgBGBcBBbbo",
            "   ogygGcccBcBcbo",
            "   oygcgBGBcBBbbo",
            "   ogygGcccBcBcbo",
            "   oygcgBGBcBBbbo",
            "  ogyggGGGcccccBbo",
            "  ogGccccBBbbbbbbo",
            "  ogyggGGoocccGBbo",
            "  oGcGcooXXooBccbo",
            " ogygGcoXpxRocGBbbo",
            " oGggGGcoRRocccGBbo",
            " obBccGgGooGGBBBbbo",
            "  ooooobbbbbbboooo",
            "       ooooooo"
        };

        static readonly string[] Thorn =
        {
            "          o",
            "         ogo",
            "       ooyGoo   oo",
            "  oo oogGcgGcoooco",
            "  ogogGcooocGgcBo",
            "   oygorXXxRRoGco",
            "  oggoXXXXxxRRoGBo",
            "  oGoXXooXooxRroco",
            " oggoXXooXooxRroGoo",
            "oyGcRXXxxxxRRRrcGco",
            " ogGoXXooxooxRroBo",
            "  oGoXXooRooxRroBo",
            "  ocoRXxRRRRrroco",
            "   oGcoRRrrroGcGo",
            "   oGgGcooooGGoGBo",
            "  ogboogGggGoo oBo",
            " oo   ooGcoo    oo",
            "        oGo",
            "         o"
        };

        static readonly string[] Buckle =
        {
            "               oooo",
            "           oooobcco",
            "         ooBcccBBbo",
            "     oooooBbBbBbbbo",
            "   ooGgyGGoooooobbo",
            "  ogyyggGGGGGGccoBo",
            " oggGooBBbbbooGcBo",
            " ogGoBccBBbBboGcBo",
            " ogGoBBoBBBooyygo",
            "ogygGgggggyyGgGco",
            "oBggGccccccooGcBo",
            "obgGoBBbBBbboGcbo",
            "oBgGoBbbbbbboGco",
            "ocbGGoooooooGcco",
            "oBboGyggGGGccBo",
            "obbboooGccBboo",
            "oBbbbboooooo",
            "obbooo",
            "ooo"
        };

        static readonly string[] Thread =
        {
            "     ooooooooo",
            "   ooyggGGGccBoo",
            "  oggGGcBBBBcGGBo",
            "  obBBcgGGccBBbbo",
            "   orrBbbbbbbbro",
            "   oXXXxxxxxRRro",
            "   oxxRRRRRrrRXo",
            "   oRrrrXXXxxxRo",
            "   oXpXXxxxxRRro",
            "   oRxxRRRRrrrro",
            "   oxrrrXXXxxxRo",
            "   oXXpxxxxxRRro",
            "   orrRRRRrrrxxoo",
            "  ogoRRrrrrrrRoGox",
            "  oygGcccccccgGBoXo",
            "  oBcGGGGGGGccbboRo",
            "   ooBbbbbbbbboo oxo",
            "     ooooooooxXxRRo",
            "          xxRroooo",
            "         oRo"
        };

        static readonly string[] Boots =
        {
            "  oooooooo",
            "  oGgGccBboooooo",
            " obGccBBboBBcGcBo",
            " obBbcbbboBBBcbbo",
            "  oBccBboBcBbbbo",
            "  oBccBboBcBbbbo",
            "  oGcGGcoGcGGcbo",
            "  oyGBgcoGGBgcoo",
            "  oBBGbboBBGboo",
            "  oBccBboBcBbo",
            "  oBcBcbobBcBboo",
            "  obBBbcboBbBcccoo",
            "  obbBbBccoBbBcBccGo",
            "  obBbBbBccoobbbBBoo",
            "  ooooobBBGcGcooooo",
            "  oBbbobbcBBBBo",
            "  ooooobbBbbbbo",
            "       ooooooo"
        };

        static readonly string[] Knot =
        {
            "      oo     oo",
            "     ogGo   ocgo",
            "    oGcco   oGcco",
            "  oogycBootobcGgBo",
            " oggGcooTllTooocgGo",
            " oGccooTlioTttooGco",
            "  oBBotlToooTtoBBo",
            "   ootlTogGGoTtoo",
            "  ootlTogyycBoTtoo",
            " olTtttogxXxBoTtTTo",
            " oTttTToGXRrBotTTto",
            "  oottTobGGootttoo",
            "    otTtoooottto",
            "   oGottTTTttooBo",
            "  oGcoootttooBGgBo",
            " ogGooBo oo obocGco",
            " oo oGco    ogo oo",
            "    oBo     oco",
            "    oo      oo"
        };

        static readonly string[] Bottle =
        {
            "       oooooo",
            "       ogGcBo",
            "       ocBBbo",
            "      owiSSsso",
            "      osDDDdDo",
            "       oiDtDo",
            "      ogggGcBo",
            "     oyooGRRcoo",
            "    oiSToGcoXxRo",
            "   oiwTTtBttorRo",
            "  oiwiSSSSSssRrso",
            "  oiwXpXXXxxRRrso",
            "  oiXXwpxXXxRrrso",
            "  oSXpXXXxxxRRrDo",
            "  oSxXxxxxRRRrrDo",
            "  oisxxRRRrrrrsDo",
            "   oSSsRrrrRRsDo",
            "    oSisSSSSsso",
            "     ooooooooo"
        };

        static readonly string[] Door =
        {
            "        oooo",
            "      ooGSiooo",
            "    oogGsoodDGoo",
            "   ogGSoddDdsoGco",
            "  ogGoDoDdDdddoBco",
            "  oGoDdDddDddDdoBo",
            "  oGoDdDddDddDdoBo",
            "  ocoDdDddDddDdoBo",
            "  ocoDdDddDddDdoBo",
            "  ocoDdDddDddDdoBo",
            "  oGoDdyddDddDdoBo",
            "  oGoDgGbdDddDdoBo",
            "  oGoDdbddDddDdoBo",
            "  ocoDdDddDddDdoBo",
            "  ocoDdDddDddDdoBo",
            "  ocoDdDddDddDdoBo",
            " oogooooooooooooboo",
            "oGSsssssssssDDDDDdo",
            "oooooooooooooooooooo"
        };
    }
}
