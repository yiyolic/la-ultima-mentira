using System.Collections.Generic;
using UnityEngine;

namespace LUM
{
    /// <summary>Dibuja por código las caras y el dorso de las cartas. El generador de prefabs las guarda como PNG en 02_Sprites/Cartas.</summary>
    public static class CardArt
    {
        public const int W = 200, H = 280;
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        static readonly Dictionary<char, string[]> Glyphs = new Dictionary<char, string[]>
        {
            {'A', new[]{".###.","#...#","#...#","#####","#...#","#...#","#...#"}},
            {'0', new[]{".###.","#...#","#..##","#.#.#","##..#","#...#",".###."}},
            {'1', new[]{"..#..",".##..","..#..","..#..","..#..","..#..",".###."}},
            {'2', new[]{".###.","#...#","....#","...#.","..#..",".#...","#####"}},
            {'3', new[]{"####.","....#","....#",".###.","....#","....#","####."}},
            {'4', new[]{"...#.","..##.",".#.#.","#..#.","#####","...#.","...#."}},
            {'5', new[]{"#####","#....","####.","....#","....#","#...#",".###."}},
            {'6', new[]{"..##.",".#...","#....","####.","#...#","#...#",".###."}},
            {'7', new[]{"#####","....#","...#.","..#..",".#...",".#...",".#..."}},
            {'8', new[]{".###.","#...#","#...#",".###.","#...#","#...#",".###."}},
            {'9', new[]{".###.","#...#","#...#",".####","....#","...#.",".##.."}},
            {'J', new[]{"..###","...#.","...#.","...#.","...#.","#..#.",".##.."}},
            {'Q', new[]{".###.","#...#","#...#","#...#","#.#.#","#..#.",".##.#"}},
            {'K', new[]{"#...#","#..#.","#.#..","##...","#.#..","#..#.","#...#"}},
            {'O', new[]{".###.","#...#","#...#","#...#","#...#","#...#",".###."}},
            {'E', new[]{"#####","#....","#....","####.","#....","#....","#####"}},
            {'R', new[]{"####.","#...#","#...#","####.","#.#..","#..#.","#...#"}},
        };

        static readonly Color32 Paper = new Color32(250, 246, 234, 255);
        static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        static readonly Color32 Ink = new Color32(30, 32, 48, 255);
        static readonly Color32 Red = new Color32(205, 32, 52, 255);
        static readonly Color32 Gold = new Color32(240, 190, 60, 255);
        static readonly Color32 Navy = new Color32(16, 20, 44, 255);
        static readonly Color32 Purple = new Color32(70, 30, 110, 255);
        static readonly Color32 FacePanel = new Color32(246, 226, 168, 255);

        class Canvas
        {
            public readonly Color32[] Px = new Color32[W * H];
            public bool Flip;

            public void Set(int x, int y, Color32 c)
            {
                if (Flip) { x = W - 1 - x; y = H - 1 - y; }
                if (x < 0 || y < 0 || x >= W || y >= H) return;
                Px[(H - 1 - y) * W + x] = c; // y desde arriba
            }

            public Color32 Get(int x, int y)
            {
                if (Flip) { x = W - 1 - x; y = H - 1 - y; }
                if (x < 0 || y < 0 || x >= W || y >= H) return Clear;
                return Px[(H - 1 - y) * W + x];
            }

            public void Blend(int x, int y, Color32 c, float a)
            {
                if (a <= 0f) return;
                if (a >= 1f) { Set(x, y, c); return; }
                Set(x, y, Color32.Lerp(Get(x, y), c, a));
            }

            public void Rect(int x0, int y0, int x1, int y1, Color32 c)
            {
                for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) Set(x, y, c);
            }
        }

        public static Texture2D Face(Card c, bool readable = false)
        {
            string key = c.IsJoker ? "JOKER" : c.Short;
            if (!readable && cache.TryGetValue(key, out var t)) return t;
            var cv = BaseCard(Paper, Ink);
            if (c.IsJoker) DrawJoker(cv);
            else DrawNormal(cv, c);
            t = ToTexture(cv, key, readable);
            if (!readable) cache[key] = t;
            return t;
        }

        public static Texture2D Back(bool readable = false)
        {
            if (!readable && cache.TryGetValue("BACK", out var t)) return t;
            var cv = BaseCard(Navy, Gold);
            var line = new Color32(38, 50, 100, 255);
            for (int y = 16; y < H - 16; y++)
                for (int x = 16; x < W - 16; x++)
                    if ((x + y) % 18 < 2 || (x - y + 1000) % 18 < 2) cv.Set(x, y, line);
            // marco interior
            Frame(cv, 12, 12, W - 12, H - 12, 3, Gold);
            // medallón central
            DrawShape(cv, W / 2, H / 2, 42, (u, v) => u * u + v * v <= 1f, Gold);
            DrawShape(cv, W / 2, H / 2, 34, (u, v) => u * u + v * v <= 1f, Navy);
            DrawShape(cv, W / 2, H / 2, 28, Star, Gold);
            t = ToTexture(cv, "BACK", readable);
            if (!readable) cache["BACK"] = t;
            return t;
        }

        static Canvas BaseCard(Color32 fill, Color32 border)
        {
            var cv = new Canvas();
            const int r = 16;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, r, W - r), cy = Mathf.Clamp(y + 0.5f, r, H - r);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    if (d > r) { cv.Set(x, y, Clear); continue; }
                    cv.Set(x, y, d > r - 4 ? border : fill);
                }
            return cv;
        }

        static void Frame(Canvas cv, int x0, int y0, int x1, int y1, int th, Color32 c)
        {
            cv.Rect(x0, y0, x1, y0 + th, c);
            cv.Rect(x0, y1 - th, x1, y1, c);
            cv.Rect(x0, y0, x0 + th, y1, c);
            cv.Rect(x1 - th, y0, x1, y1, c);
        }

        static void DrawNormal(Canvas cv, Card c)
        {
            Color32 col = c.IsRed ? Red : Ink;
            string rank = Rules.RankSymbol(c.Rank);
            for (int pass = 0; pass < 2; pass++)
            {
                cv.Flip = pass == 1;
                int tw = TextWidth(rank, 4);
                int cxText = 30;
                DrawText(cv, rank, cxText - tw / 2, 14, 4, col);
                DrawShape(cv, cxText, 62, 13, SuitFn(c.Suit), col);
            }
            cv.Flip = false;

            if (c.Rank >= 11)
            {
                cv.Rect(52, 56, W - 52, H - 56, FacePanel);
                Frame(cv, 52, 56, W - 52, H - 56, 3, col);
                string L = rank;
                DrawText(cv, L, W / 2 - TextWidth(L, 10) / 2, H / 2 - 35, 10, col);
                DrawShape(cv, W / 2, 84, 16, SuitFn(c.Suit), col);
                DrawShape(cv, W / 2, H - 84, 16, SuitFn(c.Suit), col);
            }
            else
            {
                DrawShape(cv, W / 2, H / 2, 46, SuitFn(c.Suit), col);
                // pequeñas pipas según el valor (decorativas)
                int n = Mathf.Min(c.Rank, 10);
                for (int i = 0; i < n; i++)
                {
                    float a = (i / (float)n) * Mathf.PI * 2f + Mathf.PI / 2f;
                    int px = W / 2 + Mathf.RoundToInt(Mathf.Cos(a) * 68);
                    int py = H / 2 - Mathf.RoundToInt(Mathf.Sin(a) * 92);
                    DrawShape(cv, px, py, 9, SuitFn(c.Suit), col);
                }
            }
        }

        static void DrawJoker(Canvas cv)
        {
            cv.Rect(30, 40, W - 30, H - 40, Purple);
            Frame(cv, 30, 40, W - 30, H - 40, 4, Gold);
            DrawShape(cv, W / 2, H / 2 - 18, 52, Star, Gold);
            DrawText(cv, "JOKER", W / 2 - TextWidth("JOKER", 5) / 2, H / 2 + 50, 5, Gold);
            for (int pass = 0; pass < 2; pass++)
            {
                cv.Flip = pass == 1;
                DrawShape(cv, 20, 22, 11, Star, Purple);
            }
            cv.Flip = false;
        }

        static int TextWidth(string s, int scale) => s.Length * 6 * scale - scale;

        static void DrawText(Canvas cv, string s, int x, int y, int scale, Color32 col)
        {
            foreach (char ch in s)
            {
                if (Glyphs.TryGetValue(ch, out var g))
                {
                    for (int gy = 0; gy < 7; gy++)
                        for (int gx = 0; gx < 5; gx++)
                            if (g[gy][gx] == '#')
                                for (int sy = 0; sy < scale; sy++)
                                    for (int sx = 0; sx < scale; sx++)
                                        cv.Set(x + gx * scale + sx, y + gy * scale + sy, col);
                }
                x += 6 * scale;
            }
        }

        delegate bool Shape(float u, float v);

        static Shape SuitFn(Suit s)
        {
            switch (s)
            {
                case Suit.Hearts: return HeartShape;
                case Suit.Diamonds: return (u, v) => Mathf.Abs(u) / 0.72f + Mathf.Abs(v) <= 1f;
                case Suit.Spades: return SpadeShape;
                case Suit.Clubs: return ClubShape;
                default: return Star;
            }
        }

        static bool HeartImplicit(float x, float y)
        {
            float a = x * x + y * y - 1f;
            return a * a * a - x * x * y * y * y <= 0f;
        }

        static bool HeartShape(float u, float v) => HeartImplicit(u * 1.25f, v * 1.25f + 0.15f);

        static bool Stem(float u, float v) => v > -0.95f && v < -0.15f && Mathf.Abs(u) <= 0.07f + (-0.15f - v) * 0.38f;

        static bool SpadeShape(float u, float v)
        {
            const float k = 1.571f, c = 0.314f;
            return HeartImplicit(u * k, -(v - c) * k) || Stem(u, v);
        }

        static bool ClubShape(float u, float v)
        {
            bool Circle(float cx, float cy, float r) => (u - cx) * (u - cx) + (v - cy) * (v - cy) <= r * r;
            return Circle(0f, 0.42f, 0.33f) || Circle(-0.4f, -0.12f, 0.33f) || Circle(0.4f, -0.12f, 0.33f)
                   || Circle(0f, 0.05f, 0.2f) || Stem(u, v);
        }

        static bool Star(float u, float v)
        {
            float r = Mathf.Sqrt(u * u + v * v);
            float a = Mathf.Atan2(v, u);
            float t = a * 5f / (2f * Mathf.PI) + 0.75f;
            t -= Mathf.Floor(t);
            float d = Mathf.Abs(t - 0.5f) * 2f;
            float R = Mathf.Lerp(0.42f, 1f, d * d);
            return r <= R;
        }

        /// <summary>Dibuja una forma implícita centrada en (cx,cy) con semitamaño S y antialiasing 3x3.</summary>
        static void DrawShape(Canvas cv, int cx, int cy, int S, Shape fn, Color32 col)
        {
            for (int y = cy - S - 1; y <= cy + S + 1; y++)
                for (int x = cx - S - 1; x <= cx + S + 1; x++)
                {
                    int hits = 0;
                    for (int sy = 0; sy < 3; sy++)
                        for (int sx = 0; sx < 3; sx++)
                        {
                            float u = (x + (sx + 0.5f) / 3f - cx) / S;
                            float v = -(y + (sy + 0.5f) / 3f - cy) / S;
                            if (fn(u, v)) hits++;
                        }
                    if (hits > 0) cv.Blend(x, y, col, hits / 9f);
                }
        }

        static Texture2D ToTexture(Canvas cv, string name, bool readable)
        {
            var t = new Texture2D(W, H, TextureFormat.RGBA32, true);
            t.name = "Card_" + name;
            t.SetPixels32(cv.Px);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 4;
            t.Apply(true, !readable);
            return t;
        }
    }
}
