using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DongHwa.Zone
{
    // Forest apothecary. The painted stall, stock, sign and light share one point-filtered sheet.
    internal sealed class WoodsMerchant : IDisposable
    {
        sealed class Painter
        {
            public const int W = 192, H = 192;
            public readonly Color32[] Pixels = new Color32[W * H];
            const int Ink = 0x100c1b, Pitch = 0x161120, Rust = 0x753526, Bark = 0x3a1e28,
                Oak = 0x53262a, Copper = 0xa55930, Brass = 0xd18a41, Gold = 0xfbc468,
                Gleam = 0xffedb3, Wine = 0x481629, Claret = 0x772038, Silk = 0xa33745,
                Night = 0x211c31, Ash = 0x3b364d, Grey = 0x665775, Pine = 0x103137,
                Leaf = 0x1d5852, Mint = 0x5da98b, Glass = 0x9ce0be;

            // Coordinates begin at the top left. Lines stop at authored pixels, without antialiasing.
            void Dot(int x, int y, int c, int a = 255)
            {
                Pixels[x + (H - 1 - y) * W] = new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, (byte)a);
            }

            void Box(int x, int y, int width, int height, int c)
            {
                for (int row = y; row < y + height; row++)
                    for (int col = x; col < x + width; col++) Dot(col, row, c);
            }

            void Line(int x, int y, int endX, int endY, int c, int thick = 1)
            {
                int dx = endX - x, dy = endY - y;
                int count = Math.Max(1, Math.Max(Math.Abs(dx), Math.Abs(dy)));
                for (int i = 0; i <= count; i++)
                    Box(x + (int)Math.Round(dx * (double)i / count), y + (int)Math.Round(dy * (double)i / count),
                        thick, thick, c);
            }

            void Oval(int x, int y, int w, int h, int c)
            {
                for (int i = -h; i <= h; i++)
                {
                    int a = (int)Math.Round(w * Math.Sqrt(1 - i * i / (double)(h * h)));
                    Box(x - a, y + i, 2 * a + 1, 1, c);
                }
            }

            void Jewel(int x, int y, int r, int c)
            {
                for (int i = -r; i <= r; i++)
                    Box(x - r + Math.Abs(i), y + i, (r - Math.Abs(i)) * 2 + 1, 1, c);
            }

            void Star(int x, int y, int r)
            {
                Line(x, y-r, x, y+r, Brass);
                Line(x-r, y, x+r, y, Brass);
                Jewel(x, y, r-1, Gold);
                Jewel(x, y, r-2, Gleam);
            }

            void Braid(int x, int y, int length)
            {
                Line(x-1, y, x-1, y+length, Ink, 2);
                for (int i = 0; i <= length; i++)
                    Dot(x+(i%4 < 2 ? 0 : -1), y+i, i%2 == 0 ? Brass : Rust);
            }

            void Vial(int x, int y, int r, bool red)
            {
                int top = y - 2*r;
                Box(x-2, top-4, 5, 6, Ink);
                Box(x-1, top-4, 3, 2, Copper);
                Box(x-2, top-2, 5, 1, Brass);
                Box(x-1, top-1, 3, 3, Mint);
                Oval(x, y-r, r, r, Ink);
                Oval(x, y-r, r-1, r-1, red ? 0x762238 : Pine);
                Box(x-r+1, y-r-1, r*2-1, 2, red ? 0xe63c43 : Mint);
                Oval(x, y-r+1, r-2, r-2, red ? 0xb11b33 : 0x16766b);
                Line(x-r+1, y-r, x-r+1, y-r+1, red ? 0xff7963 : Glass);
                Line(x-r+2, top+2, x-r+2, top+3, Gleam);
                Dot(x+1, y-2, red ? 0xff7162 : Glass);
            }

            void Cupboard()
            {
                // Waxed timber. Each plank has a different grain and metal peg.
                Box(25, 20, 141, 82, Ink);
                for (int i = 0; i < 15; i++)
                {
                    int x = 29 + i*9;
                    Box(x, 31, 8, 52, (i%3) switch { 0 => 0x2a1726, 1 => 0x231524, _ => 0x321b26 });
                    Line(x, 38, x, 66-i%5, 0x46212a);
                    Line(x+2, 64-i%4, x+3, 48, Bark);
                    Box(x+6, 43+i%4, 1, 7, Pitch);
                    Dot(x+2, 44, Rust);
                }

                for (int side = 0; side < 2; side++)
                {
                    int x = side == 0 ? 28 : 153;
                    Box(x-2, 18, 14, 89, Ink);
                    Box(x, 27, 9, 79, Oak);
                    Box(x+1, 38, 2, 60, Rust);
                    Box(x+1, 45, 1, 17, Copper);
                    Line(x+6, 42, x+5, 63, Bark);
                    Line(x+7, 64, x+5, 83, Bark);
                    foreach (int row in new[] { 39, 73, 99 })
                    {
                        Box(x-2, row, 13, 6, Ink);
                        Box(x-1, row+1, 11, 3, Bark);
                        Box(x-1, row+1, 9, 1, Copper);
                        Dot(x+2, row+1, Gold);
                        Dot(x+8, row+3, Copper);
                    }

                    int shelf = side == 0 ? 38 : 125;
                    Box(shelf, 58, 27, 5, Ink);
                    Box(shelf, 58, 27, 1, Rust);
                    Box(shelf, 59, 21, 1, Oak);
                    for (int j = 0; j < 3; j++)
                        Vial(shelf+4+j*8, 57, j == 1 ? 4 : 3, j == side);
                    for (int j = 0; j < 4; j++)
                    {
                        int bx = shelf+2+j*6, by = 66+j%3;
                        int tint = j==0 ? Leaf : j==2 ? Claret : Rust;
                        Box(bx, by, 5, 13, tint);
                        Line(bx, by, bx, by+11, Bark);
                        Box(bx+1, by+1, 3, 1, Brass);
                        Box(bx+1, by+8, 3, 1, Copper);
                    }
                }
            }

            void Merchant()
            {
                // Black silk hood, copper rim and two worn shoulders.
                Oval(96, 78, 32, 17, Ink);
                Oval(96, 77, 29, 15, Night);
                Oval(96, 55, 19, 21, Ink);
                Oval(96, 54, 17, 19, Night);
                for (int side = -1; side <= 1; side += 2)
                {
                    int X(int n) => 96+side*n;
                    Line(X(3), 36, X(12), 40, Ash, 2);
                    Line(X(11), 40, X(15), 47, Ash, 2);
                    Line(X(15), 48, X(17), 58, 0x35293f, 2);
                    Line(X(16), 50, X(18), 59, side == -1 ? 0x966442 : Grey);
                    Line(X(13), 60, X(9), 67, Ash, 3);
                    Line(X(15), 66, X(26), 71, Ash, 2);
                    Line(X(18), 66, X(27), 71, Copper);
                    Line(X(24), 72, X(16), 74, 0x17111e, 2);
                    Line(X(14), 68, X(17), 74, Grey);
                    Line(X(18), 71, X(24), 76, 0x524459);
                    Line(X(22), 73, X(29), 75, Rust);
                    Line(X(28), 74, X(29), 79, 0x80503b);
                    Line(X(13), 65, X(4), 72, Ink, 3);
                    Line(X(14), 64, X(6), 71, Brass);
                    Line(X(5), 72, X(0), 74, Copper);
                    Dot(X(13), 65, Gleam);
                    Dot(X(9), 70, Gold);
                }
                // Pointed arch. Keep the face dark even beneath the awning.
                for (int j = 0; j <= 24; j++)
                {
                    int w = j<10 ? 2+j : j<17 ? 12 : 12-(j-17);
                    int y = 41+j;
                    Box(95-w, y, 2*w+3, 1, Ash);
                    Box(96-w, y, 2*w+1, 1, j<13 ? 0x0d0a13 : 0x100c19);
                    Dot(95-w, y, j%6 == 0 ? Gold : Copper);
                    Dot(97+w, y, Rust);
                    if (j > 11) Dot(98-w, y, Wine);
                }
                Line(90, 61, 96, 65, 0x312031);
                Line(96, 65, 102, 61, 0x322136);
                Line(91, 65, 99, 68, 0x0d0a13, 2);
                Line(107, 63, 94, 70, 0x392d41);
                Line(105, 66, 99, 68, Grey);
                Line(82, 61, 94, 70, 0x504054);
                Line(88, 66, 95, 69, 0x806047);
                Jewel(96, 74, 5, Ink);
                Jewel(96, 74, 4, Copper);
                Jewel(96, 74, 3, Gold);
                Jewel(96, 74, 2, Mint);
                Dot(96, 73, Gleam);
                Dot(96, 75, Pine);
                Jewel(96, 39, 3, Ink);
                Jewel(96, 39, 2, Brass);
                Dot(96, 38, Gleam);
            }

            void Awning()
            {
                // Striped sides stretch toward the eaves, with a sagging seam in each panel.
                Box(5, 25, 182, 7, Ink);
                Box(5, 26, 182, 2, Oak);
                Box(7, 26, 178, 1, Copper);
                for (int i = 0; i < 9; i++)
                {
                    bool blue = (i & 1) == 1;
                    int shade = blue ? Pine : Wine;
                    int fabric = blue ? 0x224847 : 0x6f2033;
                    int fold = blue ? 0x325856 : 0x953045;
                    int light = blue ? 0x54716a : 0xb24a4e;
                    int left = 15 + i*18;
                    int rise = Math.Abs(i-4)*2;
                    for (int t = 0; t <= 21; t++)
                    {
                        int inset = 21-t;
                        int x = left + (4-i)*inset/6;
                        int length = 18 - inset/6;
                        int y = 4+rise+t;
                        Box(x-1, y, length+2, 1, Ink);
                        Box(x, y, length, 1, shade);
                        Box(x+1, y, length-4, 1, fabric);
                        Box(x+2, y, 3+t/7, 1, fold);
                        if (t > 3 && t < 13) Box(x+2, y, 2, 1, light);
                        Dot(x+length-4, y, fold);
                        if (t > 17) Box(x+3, y, length-4, 1, shade);
                        if (t == 1) Box(x, y, length-1, 1, light);
                    }
                    for (int u = 0; u < 18; u++)
                    {
                        int y = 22 + rise, x = left+u, wave = Math.Min(u,17-u);
                        int join = y+wave/3;
                        int bottom = y+7+Math.Min(5,(wave+1)*2/3);
                        Box(x, y, 1, bottom-y+2, Ink);
                        Box(x, y, 1, join-y+1, fabric);
                        Box(x, join+1, 1, bottom-join-1, wave <= 1 ? Pitch : shade);
                        if (wave>3) Box(x, join+2, 1, bottom-join-3, fabric);
                        Dot(x, join, wave < 3 ? Copper : Brass);
                        Dot(x, bottom-1, wave < 3 ? Rust : Brass);
                        if (wave==6 || wave==7) Dot(x, bottom-1, Gold);
                    }
                    // On the brighter folds the broken gold stitch catches the lantern light.
                    for (int j = 0; j < 4; j++)
                    {
                        int t = 5+j*4, x = left+(4-i)*(21-t)/6, y = 4+rise+t;
                        if (j != 3) Box(x+1, y, 1, 2, j == 0 ? Brass : Copper);
                        Dot(x+10, y, light);
                        Dot(x+10, y+1, fold);
                        Dot(x+11, y+1, shade);
                        Dot(x+9, y+2, shade);
                    }
                    if (i != 4) Jewel(left+9, 30+rise, 2, Brass);
                    Dot(left+9, 29+rise, Gleam);
                    if (i < 4 || i > 5)
                    {
                        Braid(left, 30+rise, 8);
                        Jewel(left, 37+rise, 2, Brass);
                        Dot(left, 36+rise, Gold);
                    }
                }
                // A lunar brass clasp above the hood.
                Jewel(96, 20, 14, Ink);
                Jewel(96, 20, 13, Copper);
                Jewel(96, 20, 12, Brass);
                Jewel(96, 20, 11, Pine);
                Jewel(96, 20, 9, Pitch);
                Oval(95, 20, 6, 6, Brass);
                Oval(95, 19, 6, 5, Gold);
                Oval(98, 17, 5, 5, Pitch);
                Star(99, 18, 2);
                Dot(91, 19, Gleam);
                Star(96, 6, 4);
                for (int i = 0; i <= 1; i++)
                {
                    int x = i == 0 ? 9 : 182;
                    Braid(x, 30, 12);
                    Jewel(x, 43, 3, Ink);
                    Jewel(x, 43, 2, Gold);
                    Line(x, 45, x-1, 52, Claret, 2);
                    Line(x, 46, x-1, 50, Silk);
                    Jewel(x, 27, 4, Ink);
                    Jewel(x, 27, 3, Copper);
                    Jewel(x, 27, 2, Brass);
                    Dot(x-1, 26, Gleam);
                }
            }

            void Counter()
            {
                // Counter's timber frame, dovetails and two studded legs.
                Box(30, 81, 132, 29, Ink);
                Box(33, 90, 125, 16, Bark);
                for (int i = 0; i < 13; i++)
                {
                    int x = 34+i*9;
                    Box(x, 95, 8, 10, i%3==0 ? Oak : 0x4a2129);
                    Box(x+2, 97+i%4, 1, 5, Rust);
                    Line(x+5, 96, x+6, 102, Bark);
                    Dot(x+3, 103, Copper);
                }
                for (int side = 0; side < 2; side++)
                {
                    int x = side == 0 ? 31 : 149;
                    Box(x, 90, 12, 23, Ink);
                    Box(x+1, 95, 10, 16, Oak);
                    Box(x+2, 94, 2, 16, Copper);
                    Box(x+8, 94, 2, 16, Bark);
                    Box(x, 104, 12, 5, Night);
                    Box(x+1, 104, 10, 1, Brass);
                    Box(x+2, 105, 8, 2, Rust);
                    Dot(x+3, 105, Gold);
                    Jewel(x+6, 99, 3, Ink);
                    Jewel(x+6, 99, 2, Brass);
                    Dot(x+5, 98, Gleam);
                }
                for (int i = 0; i <= 10; i++)
                {
                    int x = 30-i/2, w = 192-2*x;
                    Box(x-1, 78+i, w+2, 1, Ink);
                    Box(x, 78+i, w, 1, i%4==0 ? Oak : i%4==1 ? 0x955135 : Rust);
                    Box(x+4+i%6*5, 78+i, i+5, 1, i%4==0 ? Rust : Copper);
                    Box(151-i*3, 78+i, 8+i, 1, i%4==0 ? Bark : Oak);
                }
                Box(24, 89, 144, 6, Ink);
                Box(25, 89, 142, 2, Copper);
                Box(27, 89, 138, 1, Brass);
                Box(26, 91, 140, 2, Oak);
                Box(31, 92, 53, 1, Rust);
                Box(98, 91, 34, 1, Rust);
                // Deep red runner edged with embroidery. The middle point hangs lower.
                for (int i = -30; i <= 30; i++)
                {
                    int x = 96+i, d = Math.Abs(i), tip = 112-d/3;
                    Box(x, 78, 1, tip-76, Ink);
                    int crease = d%9;
                    Box(x, 78, 1, 11, d < 28 ? Claret : Wine);
                    Box(x, 89, 1, tip-89, crease < 3 ? Wine : 0x5b1729);
                    Box(x, 89, 1, 1, Silk);
                    if (crease == 4) Box(x, 91, 1, tip-92, Claret);
                    Dot(x, tip-1, Copper);
                    Dot(x, tip-3, Brass);
                    if (d%6 == 0)
                    {
                        Line(x, tip, x, tip+3, Rust);
                        Dot(x, tip+2, Gold);
                    }
                    if (d == 28 || d == 26) Box(x, 78, 1, tip-78, Brass);
                }
                foreach (int side in new[] {-1, 1})
                {
                    int x = 96+side*17;
                    Jewel(x, 97, 4, Copper);
                    Jewel(x, 97, 3, Wine);
                    Dot(x, 97, Gold);
                    Line(96+side*7, 100, x, 93, Brass);
                    Line(x, 93, 96+side*26, 97, Brass);
                    int hand = 96+side*16;
                    Oval(hand, 80, 8, 3, Ink);
                    Oval(hand, 79, 7, 3, Ash);
                    Oval(hand+side*3, 79, 4, 3, Night);
                    for (int i = 0; i < 3; i++)
                        Line(hand-side*(i*2), 79, hand-side*(i*2+1), 81, i == 0 ? Brass : Grey);
                    Line(hand-3, 76, hand+4, 76, Copper);
                }
                for (int i = -2; i <= 2; i++)
                {
                    int x=96+i*10;
                    Jewel(x, 85, 2, Wine);
                    Dot(x, 85, Silk);
                    Dot(x+5, 85, Copper);
                    Dot(x-3, 84, Silk);
                    Dot(x-5, 90, Copper);
                    if (i!=0)
                    {
                        Dot(x, 104-Math.Abs(i), Silk);
                        Dot(x+1, 104-Math.Abs(i), Copper);
                    }
                }
                // Tiny brass studs and scratches on the case.
                for (int i=0; i<6; i++)
                {
                    int x=32+i*24;
                    if (x>=65 && x<127) continue;
                    Box(x-1, 90, 3, 3, Bark);
                    Dot(x, 91, Brass);
                    Dot(x, 90, Gold);
                    Line(x+5, 90, x+8, 89, Gold);
                }
                Jewel(96, 98, 9, Ink);
                Jewel(96, 98, 8, Copper);
                Jewel(96, 98, 7, Gold);
                Jewel(96, 98, 6, Wine);
                Star(96, 98, 4);
            }

            void Balance()
            {
                Oval(63, 80, 8, 2, Ink);
                Box(57, 78, 12, 2, Copper);
                Box(58, 78, 9, 1, Gold);
                Box(61, 43, 5, 35, Ink);
                Box(62, 44, 3, 34, Copper);
                Box(62, 45, 1, 32, Gold);
                Line(50, 50, 75, 46, Ink, 3);
                Line(50, 50, 76, 46, Brass);
                Line(51, 51, 68, 49, Copper);
                Jewel(63, 48, 4, Ink);
                Jewel(63, 48, 3, Brass);
                Jewel(63, 48, 2, Rust);
                Dot(62, 47, Gleam);
                Jewel(63, 43, 2, Gold);
                foreach (int side in new[] {-1, 1})
                {
                    int x = 63+side*12, y = 65-side*2;
                    Line(x, y-16, x-8, y, Brass);
                    Line(x, y-16, x+8, y, Copper);
                    Line(x, y-16, x, y, Copper);
                    Oval(x, y, 9, 3, Ink);
                    Oval(x, y, 8, 2, Copper);
                    Box(x-8, y-2, 17, 2, Gold);
                    Box(x-7, y-2, 9, 1, Gleam);
                    Box(x-5, y+1, 8, 1, Rust);
                    Dot(x-2, y, Gold);
                }
            }

            void Candle(int x, int y, int h)
            {
                Oval(x, y, 5, 2, Ink);
                Box(x-4, y-1, 9, 1, Brass);
                Box(x-3, y-h, 7, h-1, Rust);
                Box(x-2, y-h, 5, h-2, Brass);
                Box(x-2, y-h, 2, h-2, Gold);
                Box(x-2, y-h, 5, 2, Gleam);
                Box(x, y-h+1, 1, 4, Gleam);
                Line(x, y-h-2, x, y-h, Bark);
            }

            void Lantern()
            {
                Braid(18, 32, 22);
                Jewel(18, 57, 8, Ink);
                Jewel(18, 57, 6, Copper);
                Jewel(18, 57, 5, Rust);
                Box(10, 57, 17, 22, Ink);
                Box(10, 58, 17, 2, Brass);
                Box(11, 60, 15, 17, Oak);
                Box(12, 60, 13, 16, 0xf46e32);
                Box(13, 62, 11, 13, Gold);
                Box(16, 64, 5, 8, Gleam);
                for (int x=11; x<=25; x+=7)
                    Line(x, 60, x, 76, Rust);
                Line(11, 60, 18, 66, Copper);
                Line(11, 76, 18, 70, Copper);
                Line(25, 60, 18, 66, Copper);
                Line(25, 76, 18, 70, Copper);
                Jewel(18,68,3, Rust);
                Jewel(18,68,1, Gold);
                Box(11, 76, 15, 1, Copper);
                Jewel(18, 80, 3, Rust);
                Dot(18, 81, Gold);
                for (int i = 0; i < 3; i++)
                    Line(16+i*2, 83, 15+i*2, 88+i, i==0 ? Silk : Claret);
            }

            void Coin(int x, int y, int r)
            {
                Oval(x, y, r, r, Ink);
                Oval(x, y, r-1, r-1, Copper);
                Oval(x, y-1, r-2, r-2, Gold);
                Oval(x, y-1, r-3, r-3, Brass);
                Oval(x, y, r-4, r-4, Rust);
                Star(x, y-1, r-5);
            }

            public Painter()
            {
                Cupboard();
                Merchant();
                Awning();
                Lantern();
                Counter();
                Balance();
                Candle(37, 86, 13);
                Candle(44, 87, 8);
                Candle(152, 86, 16);
                Candle(159, 87, 11);
                for (int n = 0; n < 5; n++)
                {
                    int x = 124+n*5;
                    Box(x, 83, 5, 4, Ink);
                    for (int k=0; k<=n%3; k++)
                    {
                        Box(x, 85-k*2, 5, 1, Rust);
                        Box(x, 84-k*2, 5, 1, Brass);
                        Box(x, 84-k*2, 2, 1, Gold);
                    }
                }
                // The sign and both sale items move independently of the stall.
                Braid(12, 129, 17);
                Jewel(12, 146, 4, Rust);
                Coin(12, 157, 11);
                Line(5, 152, 8, 149, Gleam);
                for (int i=0; i<12; i++)
                {
                    double phi = 2*Math.PI*i/12.0;
                    int dx = (int)Math.Round(Math.Cos(phi)*9), dy = (int)Math.Round(Math.Sin(phi)*9);
                    Dot(12+dx, 156+dy, i%3 == 0 ? Gleam : Rust);
                }
                Jewel(12, 170, 2, Brass);

                Vial(37, 151, 8, true);
                Box(34, 136, 7, 2, Copper);
                Box(34, 136, 5, 1, Gold);
                Box(32, 138, 2, 3, Gleam);
                Dot(34, 137, 0xff9590);
                Line(31, 143, 33, 146, 0xe63c43);
                Dot(39, 148, 0xff5c45);
                Dot(40, 147, 0xff5c45);
                Jewel(37, 143, 3, Rust);
                Jewel(37, 143, 2, Gold);
                Dot(37,143,Gleam);

                Box(50, 146, 19, 4, Ink);
                Box(51, 146, 17, 3, Copper);
                Box(52, 146, 15, 1, Brass);
                Box(53, 147, 13, 2, Bark);
                Jewel(59, 139, 8, Ink);
                Jewel(59, 139, 7, Brass);
                Jewel(59, 139, 6, Gold);
                Jewel(59, 139, 5, Pine);
                Jewel(59, 139, 4, Leaf);
                Line(56, 139, 59, 139, Mint);
                Line(59, 139, 59, 136, Mint);
                Dot(61, 141, Glass);
                Dot(60, 142, Glass);
                Jewel(58, 137, 2, Glass);
                Jewel(58, 136, 1, Gleam);
                Dot(59,142, Mint);

                // Eyes, glow and four candle frames.
                Box(75, 131, 3, 1, Gold);
                Box(84, 131, 3, 1, Gold);
                Dot(77, 132, Brass);
                Dot(84, 132, Brass);
                Dot(76, 131, Gleam);
                Dot(85, 131, Gleam);
                for (int i=0; i<4; i++)
                {
                    int x = 76+i*10, y = 146, dx = i==0 ? -1 : i==2 ? 1 : 0;
                    Oval(x, y, 2, 3, 0xff6d2a);
                    Line(x, y-2, x+dx, y-6-i%2, 0xff7626);
                    Line(x-1, y-1, x+dx-1, y-4, Gold, 2);
                    Box(x-1, y, 3, 2, Gold);
                    Box(x, y-2, 1, 4, 0xfffbd7);
                }
                for (int y=0; y<64; y++)
                for (int x=0; x<64; x++)
                {
                    double u=(x-31.5)/32, v=(y-31.5)/32;
                    double a=Math.Max(0,1-Math.Sqrt(u*u+v*v));
                    Dot(128+x, 128+y, 0xffffff, (int)(255*a*a));
                }
            }
        }

        readonly Transform root = new GameObject("Moonlit apothecary").transform;
        readonly Texture2D sheet;
        readonly List<Sprite> sprites = new();
        readonly SpriteRenderer stall, eyes, sign, tonic, relic, shadow, lamp, warmth, jewelLight;
        readonly SpriteRenderer[] flames = new SpriteRenderer[4], halos = new SpriteRenderer[4];
        readonly Sprite[] flameFrames = new Sprite[4];
        Player player;
        float alpha = 1, attention;
        int frame = -1;

        Sprite Cut(int x, int y, int w, int h, int pivotX=0, int pivotY=0)
        {
            var sprite = Sprite.Create(sheet, new Rect(x, Painter.H-y-h, w, h),
                new Vector2(pivotX/(float)w, 1-pivotY/(float)h), 32, 0, SpriteMeshType.FullRect);
            sprites.Add(sprite);
            return sprite;
        }

        SpriteRenderer Place(string name, Sprite sprite, int x, int y, int order)
        {
            var part = new GameObject(name).AddComponent<SpriteRenderer>();
            part.sprite = sprite;
            part.sortingOrder = order;
            part.transform.SetParent(root, false);
            part.transform.localPosition = new Vector3((x-96)/32f, (112-y)/32f, 0);
            return part;
        }

        public WoodsMerchant()
        {
            root.gameObject.SetActive(false);
            sheet = new Texture2D(Painter.W, Painter.H, TextureFormat.RGBA32, false)
            {
                name = "Moonlit apothecary", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            sheet.SetPixels32(new Painter().Pixels);
            sheet.Apply(false, true);

            var glow = Cut(128,128,64,64,32,32);
            shadow = Place("Canopy shadow", glow, 96, 107, -6000);
            shadow.transform.localScale = new Vector3(3.75f, .71f, 1);
            stall = Place("Black velvet and brass", Cut(0,0,192,128), 0, 0, -3);
            eyes = Place("The merchant's gaze", Cut(74,130,14,4), 89, 54, -2);
            sign = Place("Gilded token", Cut(0,128,25,46,12), 172, 32, -2);
            tonic = Place("Rosehip tonic", Cut(28,128,19,25,9,23), 56, 87, -2);
            relic = Place("Jade pendant", Cut(49,128,21,24,10,21), 125, 85, -2);
            jewelLight = Place("Pendant gleam", glow, 125, 75, -1);
            lamp = Place("Hanging lantern", glow, 18, 68, -1);
            warmth = Place("Pool of amber", glow, 29, 110, -5000);
            warmth.transform.localScale = new Vector3(2.15f, .78f, 1);
            for (int i=0; i<4; i++)
            {
                flameFrames[i] = Cut(72+i*10, 136, 9, 16, 4, 14);
                int x = i switch { 0 => 37, 1 => 44, 2 => 152, _ => 159 };
                int y = i switch { 0 => 72, 1 => 78, 2 => 69, _ => 75 };
                flames[i] = Place("Candle", flameFrames[i], x, y, -1);
                halos[i] = Place("Candlelight", glow, x, y-4, -2);
            }
        }

        public void Set(bool visible)
        {
            if (visible && !player) player = Object.FindFirstObjectByType<Player>();
            root.gameObject.SetActive(visible);
            frame = -1;
            alpha = 1;
            attention = 0;
        }

        public void Draw(bool near, bool tonicSold, bool relicSold)
        {
            if (!root || !root.gameObject.activeSelf) return;
            var feet = player ? player.transform.position : Vector3.down;
            bool behind = feet.y > .03f && feet.y < 3.58f && Mathf.Abs(feet.x) < 2.95f;
            alpha = Mathf.MoveTowards(alpha, behind ? .25f : 1, Time.deltaTime * 7);
            attention = Mathf.MoveTowards(attention, near ? 1 : 0, Time.deltaTime * 4);
            var color = new Color(1, 1, 1, alpha);
            stall.color = eyes.color = sign.color = tonic.color = relic.color = color;
            tonic.enabled = !tonicSold;
            relic.enabled = jewelLight.enabled = !relicSold;
            shadow.color = new Color(.043f, .02f, .06f, .96f * alpha);

            float now = Time.time;
            int tick = Mathf.FloorToInt(now * 12);
            if (frame == tick) return;
            frame = tick;
            float t = tick / 12f;
            float gust = Mathf.PerlinNoise(11, t * 2);
            sign.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t*1.65f) * (2+gust*3));
            eyes.enabled = tick % 59 != 19;
            int gaze = near && Mathf.Abs(feet.x) > .45f ? feet.x > 0 ? 1 : -1 : 0;
            eyes.transform.localPosition = new Vector3((gaze-7)/32f, 58/32f);
            jewelLight.transform.localScale = Vector3.one * .76f;
            jewelLight.color = new Color(.36f,1,.8f,alpha*(.19f+.3f*attention+.12f*Mathf.Sin(4*t)));
            lamp.color = new Color(1,.45f,.09f,alpha*(.47f+.23f*gust));
            lamp.transform.localScale = Vector3.one * (1.45f+.18f*gust);
            warmth.color = new Color(1,.42f,.09f,alpha*(.29f+.10f*gust));
            for (int i=0; i<4; i++)
            {
                float spark = Mathf.PerlinNoise(i+1, t*5.4f);
                flames[i].sprite = flameFrames[(tick + 3*i + (int)(spark*4)) % 4];
                flames[i].color = color;
                halos[i].transform.localScale = Vector3.one * (.84f+.35f*spark+.18f*attention);
                halos[i].color = new Color(1,.4f,.11f,alpha*(.41f+.28f*spark+.12f*attention));
            }
        }

        public void Dispose()
        {
            if (root) Object.Destroy(root.gameObject);
            foreach (var sprite in sprites) if (sprite) Object.Destroy(sprite);
            if (sheet) Object.Destroy(sheet);
        }
    }
}
