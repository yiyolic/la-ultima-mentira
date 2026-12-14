using UnityEngine;

namespace LUM
{
    /// <summary>
    /// Genera por código las texturas del camarote (el generador de prefabs las guarda como PNG en 06_textura/Texturas).
    /// </summary>
    public static class TexturasProcedurales
    {
        // ───────────────────────── Utilidades ─────────────────────────

        static float Fbm(float x, float y, int oct = 4)
        {
            float a = 0.5f, s = 0f, f = 1f, n = 0f;
            for (int i = 0; i < oct; i++)
            {
                s += a * Mathf.PerlinNoise(x * f, y * f);
                n += a;
                a *= 0.5f;
                f *= 2.03f;
            }
            return s / n;
        }

        static float Hash(int x, int y) { float h = Mathf.Sin(x * 127.1f + y * 311.7f) * 43758.5453f; return h - Mathf.Floor(h); }

        static Texture2D Make(int w, int h, Color32[] px, bool repeat)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true);
            t.SetPixels32(px);
            t.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            t.Apply(true, false);
            return t;
        }

        static Color32 C(Color c) => (Color32)c;

        // ───────────────────────── Madera ─────────────────────────

        /// <summary>Tablones de madera con veta, juntas y nudos. Tablones horizontales (a lo largo de X).</summary>
        public static Texture2D Madera(Color baseColor, int tablones = 6, int seed = 1, int size = 512)
        {
            var px = new Color32[size * size];
            float tabH = size / (float)tablones;
            for (int y = 0; y < size; y++)
            {
                int t = Mathf.FloorToInt(y / tabH);
                float ty = (y - t * tabH) / tabH;
                float tono = 0.82f + Hash(t, seed) * 0.35f;
                float desf = Hash(t, seed + 7) * 1000f;
                // junta de testa en un punto aleatorio del tablón
                float juntaX = Hash(t, seed + 3) * size;
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;
                    float warp = Fbm(u * 3f + desf, v * 12f, 3) * 6f;
                    float veta = Mathf.Sin((v * tablones * 9f + warp) * Mathf.PI * 2f) * 0.5f + 0.5f;
                    veta = Mathf.Pow(veta, 3f);
                    float grano = Fbm(u * 60f + desf, v * 4f, 2);
                    float k = tono * (0.78f + veta * 0.18f + grano * 0.14f);
                    // nudos
                    float nx = Hash(t, seed + 11) * size, ny = t * tabH + tabH * 0.5f;
                    float dn = Vector2.Distance(new Vector2(x, y), new Vector2(nx, ny)) / (tabH * 0.35f);
                    if (dn < 1f) k *= 0.65f + 0.35f * dn;
                    // juntas
                    if (ty < 0.035f || ty > 0.965f) k *= 0.35f;
                    float dx = Mathf.Abs(x - juntaX);
                    if (dx < 1.5f) k *= 0.4f;
                    var c = baseColor * k;
                    c.a = 1f;
                    px[y * size + x] = C(c);
                }
            }
            return Make(size, size, px, true);
        }

        // ───────────────────────── Cuero ─────────────────────────

        public static Texture2D Cuero(Color baseColor, bool emblemaCalavera = false, int size = 512)
        {
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size;
                    float n = Fbm(u * 18f, v * 18f, 4);
                    float grieta = Mathf.Abs(Mathf.PerlinNoise(u * 40f, v * 40f) - 0.5f);
                    float k = 0.75f + n * 0.4f - (grieta < 0.03f ? 0.18f : 0f);
                    // borde con tachuelas
                    float bx = Mathf.Min(u, 1 - u), by = Mathf.Min(v, 1 - v);
                    float borde = Mathf.Min(bx, by);
                    if (borde < 0.05f) k *= 0.75f;
                    var c = baseColor * k;
                    c.a = 1f;
                    px[y * size + x] = C(c);
                }
            if (emblemaCalavera) DibujarCalavera(px, size, size, size / 2, (int)(size * 0.55f), size * 0.2f, new Color(0.75f, 0.55f, 0.32f), true);
            // tachuelas de latón
            for (int i = 0; i < 24; i++)
            {
                float a = i / 24f;
                Punto(px, size, size, (int)(size * 0.04f), (int)(a * size), 5, new Color(0.85f, 0.65f, 0.3f));
                Punto(px, size, size, (int)(size * 0.96f), (int)(a * size), 5, new Color(0.85f, 0.65f, 0.3f));
                Punto(px, size, size, (int)(a * size), (int)(size * 0.04f), 5, new Color(0.85f, 0.65f, 0.3f));
                Punto(px, size, size, (int)(a * size), (int)(size * 0.96f), 5, new Color(0.85f, 0.65f, 0.3f));
            }
            return Make(size, size, px, false);
        }

        static void Punto(Color32[] px, int w, int h, int cx, int cy, int r, Color c)
        {
            for (int y = cy - r; y <= cy + r; y++)
                for (int x = cx - r; x <= cx + r; x++)
                {
                    if (x < 0 || y < 0 || x >= w || y >= h) continue;
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)) / r;
                    if (d <= 1f) px[y * w + x] = C(c * (1.1f - d * 0.5f));
                }
        }

        /// <summary>Calavera con tentáculos (pirata alienígena). cx,cy en píxeles; y crece hacia arriba.</summary>
        static void DibujarCalavera(Color32[] px, int w, int h, int cx, int cy, float r, Color col, bool relieve)
        {
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = (x - cx) / r, v = (y - cy) / r;
                    bool craneo = u * u + (v - 0.1f) * (v - 0.1f) * 1.1f < 1f && v > -0.55f;
                    bool mandibula = Mathf.Abs(u) < 0.55f && v <= -0.4f && v > -1.0f;
                    bool ojoI = (u + 0.38f) * (u + 0.38f) + (v - 0.05f) * (v - 0.05f) < 0.07f;
                    bool ojoD = (u - 0.38f) * (u - 0.38f) + (v - 0.05f) * (v - 0.05f) < 0.07f;
                    bool nariz = Mathf.Abs(u) < 0.12f - (v + 0.35f) * 0.25f && v < -0.2f && v > -0.42f;
                    bool dientes = v < -0.62f && v > -0.9f && Mathf.Repeat((u + 0.55f) * 6f, 1f) < 0.12f && Mathf.Abs(u) < 0.5f;
                    // tentáculos bajo la calavera
                    bool tent = false;
                    for (int k = 0; k < 6; k++)
                    {
                        float ox = (k - 2.5f) * 0.32f;
                        float tv = -(v + 0.95f);
                        if (tv < 0f || tv > 1.5f) continue;
                        float curva = ox + Mathf.Sin(tv * 3.2f + k) * 0.18f * tv + ox * tv * 0.8f;
                        float grosor = 0.13f * (1f - tv / 1.6f);
                        if (Mathf.Abs(u - curva) < grosor) tent = true;
                    }
                    bool hueso = (craneo || mandibula || tent) && !(ojoI || ojoD || nariz || dientes);
                    if (!hueso) continue;
                    int i = y * w + x;
                    if (relieve)
                    {
                        var b = (Color)px[i];
                        px[i] = C(Color.Lerp(b, col, 0.55f));
                    }
                    else px[i] = C(col);
                }
        }

        // ───────────────────────── Pergamino / mapas ─────────────────────────

        /// <summary>Mapa del tesoro: tierra y mar, rosa de los vientos, ruta punteada y una X.</summary>
        public static Texture2D MapaTesoro(int seed = 3, int w = 768, int h = 512)
        {
            var px = Pergamino(w, h, seed);
            var tinta = new Color(0.28f, 0.18f, 0.1f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w, v = y / (float)h;
                    float n = Fbm(u * 3.2f + seed, v * 2.2f + seed * 2, 5);
                    float t = 0.52f;
                    int i = y * w + x;
                    var b = (Color)px[i];
                    if (n > t) b = Color.Lerp(b, new Color(0.62f, 0.55f, 0.36f), 0.45f);
                    if (Mathf.Abs(n - t) < 0.006f) b = Color.Lerp(b, tinta, 0.85f);
                    else if (n < t && Mathf.Abs(n - t + 0.03f) < 0.003f) b = Color.Lerp(b, tinta, 0.35f);
                    // cuadrícula
                    if (Mathf.Repeat(u * 8f, 1f) < 0.004f || Mathf.Repeat(v * 6f, 1f) < 0.005f) b = Color.Lerp(b, tinta, 0.18f);
                    px[i] = C(b);
                }
            RosaVientos(px, w, h, (int)(w * 0.82f), (int)(h * 0.24f), h * 0.16f, tinta);
            // ruta punteada y X
            Vector2 a = new Vector2(w * 0.15f, h * 0.2f), m = new Vector2(w * 0.45f, h * 0.7f), z = new Vector2(w * 0.68f, h * 0.55f);
            for (int s = 0; s < 60; s += 2)
            {
                float k = s / 60f;
                var p = (1 - k) * (1 - k) * a + 2 * (1 - k) * k * m + k * k * z;
                Punto(px, w, h, (int)p.x, (int)p.y, 3, new Color(0.55f, 0.1f, 0.08f));
            }
            for (int d = -14; d <= 14; d++)
            {
                Punto(px, w, h, (int)z.x + d, (int)z.y + d, 3, new Color(0.6f, 0.08f, 0.05f));
                Punto(px, w, h, (int)z.x + d, (int)z.y - d, 3, new Color(0.6f, 0.08f, 0.05f));
            }
            return Make(w, h, px, false);
        }

        /// <summary>Carta estelar: pergamino oscuro con estrellas, constelaciones y círculos.</summary>
        public static Texture2D CartaEstelar(int size = 512)
        {
            var px = new Color32[size * size];
            var fondo = new Color(0.1f, 0.12f, 0.2f);
            var oro = new Color(0.85f, 0.7f, 0.4f);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size - 0.5f, v = y / (float)size - 0.5f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    var c = fondo * (0.85f + Fbm(u * 6, v * 6, 3) * 0.3f);
                    if (Mathf.Abs(Mathf.Repeat(r * 10f, 1f)) < 0.025f && r < 0.48f) c = Color.Lerp(c, oro, 0.5f);
                    float ang = Mathf.Atan2(v, u);
                    if (Mathf.Repeat(ang / (Mathf.PI * 2f) * 24f, 1f) < 0.03f && r < 0.48f) c = Color.Lerp(c, oro, 0.25f);
                    c.a = 1f;
                    px[y * size + x] = C(c);
                }
            for (int i = 0; i < 160; i++)
                Punto(px, size, size, (int)(Hash(i, 1) * size), (int)(Hash(i, 2) * size), 1 + (int)(Hash(i, 3) * 3), new Color(1f, 0.95f, 0.8f));
            return Make(size, size, px, false);
        }

        static Color32[] Pergamino(int w, int h, int seed)
        {
            var px = new Color32[w * h];
            var papel = new Color(0.86f, 0.77f, 0.58f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w, v = y / (float)h;
                    float mancha = Fbm(u * 5f + seed * 3, v * 5f, 4);
                    float borde = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v));
                    float k = 0.85f + mancha * 0.25f - Mathf.Clamp01(0.08f - borde) * 4f;
                    var c = papel * k;
                    c.a = 1f;
                    px[y * w + x] = C(c);
                }
            return px;
        }

        static void RosaVientos(Color32[] px, int w, int h, int cx, int cy, float r, Color tinta)
        {
            for (int y = (int)(cy - r); y <= cy + r; y++)
                for (int x = (int)(cx - r); x <= cx + r; x++)
                {
                    if (x < 0 || y < 0 || x >= w || y >= h) continue;
                    float u = (x - cx) / r, v = (y - cy) / r;
                    float d = Mathf.Sqrt(u * u + v * v);
                    float a = Mathf.Atan2(v, u);
                    float star = Mathf.Abs(Mathf.Cos(a * 2f));
                    float star2 = Mathf.Abs(Mathf.Cos(a * 2f + Mathf.PI / 4f));
                    bool punta = d < Mathf.Pow(star, 8f) * 1f || d < Mathf.Pow(star2, 8f) * 0.6f;
                    bool aro = Mathf.Abs(d - 0.55f) < 0.03f;
                    if (punta || aro) px[y * w + x] = C(Color.Lerp(px[y * w + x], tinta, 0.8f));
                }
        }

        // ───────────────────────── Alfombra persa ─────────────────────────

        public static Texture2D Alfombra(int w = 768, int h = 512)
        {
            var px = new Color32[w * h];
            var rojo = new Color(0.42f, 0.08f, 0.08f);
            var azul = new Color(0.08f, 0.1f, 0.22f);
            var oro = new Color(0.72f, 0.52f, 0.24f);
            var crema = new Color(0.78f, 0.68f, 0.5f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w, v = y / (float)h;
                    float bx = Mathf.Min(u, 1 - u) * w / h, by = Mathf.Min(v, 1 - v);
                    float b = Mathf.Min(bx, by);
                    Color c;
                    if (b < 0.03f) c = azul;
                    else if (b < 0.045f) c = oro;
                    else if (b < 0.12f)
                    {
                        float m = Mathf.Sin(u * 80f) * Mathf.Sin(v * 80f);
                        c = m > 0.2f ? oro : azul * 1.2f;
                    }
                    else if (b < 0.135f) c = crema;
                    else
                    {
                        float cu = (u - 0.5f) * w / h, cv = v - 0.5f;
                        float r = Mathf.Abs(cu) + Mathf.Abs(cv);
                        float motivo = Mathf.Sin(cu * 40f) * Mathf.Cos(cv * 40f);
                        c = rojo;
                        if (motivo > 0.75f) c = Color.Lerp(rojo, azul, 0.7f);
                        if (Mathf.Abs(Mathf.Repeat(r * 9f, 1f) - 0.5f) < 0.06f && r < 0.36f) c = oro;
                        if (r < 0.12f) c = Color.Lerp(azul, oro, Mathf.Abs(Mathf.Sin(r * 60f)) * 0.6f);
                    }
                    float ruido = 0.8f + Fbm(u * 90f, v * 90f, 2) * 0.35f;
                    var f = c * ruido;
                    f.a = 1f;
                    px[y * w + x] = C(f);
                }
            return Make(w, h, px, false);
        }

        // ───────────────────────── Bandera pirata ─────────────────────────

        /// <summary>Bandera negra raída con calavera y tentáculos (alfa recortado en los bordes).</summary>
        public static Texture2D Bandera(int w = 512, int h = 384)
        {
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w, v = y / (float)h;
                    float k = 0.10f + Fbm(u * 10f, v * 10f, 3) * 0.08f;
                    // jirones en el borde inferior y agujeros
                    float jiron = Fbm(u * 14f, 0.5f, 3) * 0.22f + (Mathf.Repeat(u * 9f, 1f) < 0.25f ? 0.08f : 0f);
                    bool agujero = Fbm(u * 6f + 9f, v * 6f, 3) > 0.74f;
                    byte a = (byte)((v < jiron || agujero) ? 0 : 255);
                    px[y * w + x] = new Color32((byte)(k * 255), (byte)(k * 255), (byte)(k * 255), a);
                }
            DibujarCalavera(px, w, h, w / 2, (int)(h * 0.62f), h * 0.2f, new Color(0.85f, 0.82f, 0.74f), false);
            return Make(w, h, px, false);
        }

        // ───────────────────────── Cielo de tormenta ─────────────────────────

        public static Texture2D CieloTormenta(int w = 1024, int h = 512)
        {
            var px = new Color32[w * h];
            var arriba = new Color(0.02f, 0.03f, 0.06f);
            var horizonte = new Color(0.12f, 0.15f, 0.2f);
            Vector2 luna = new Vector2(w * 0.66f, h * 0.72f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w, v = y / (float)h;
                    var c = Color.Lerp(horizonte, arriba, Mathf.Pow(v, 0.7f));
                    float nubes = Fbm(u * 4f + 2f, v * 2.5f, 5);
                    nubes = Mathf.SmoothStep(0.35f, 0.75f, nubes);
                    float dl = Vector2.Distance(new Vector2(x, y), luna) / h;
                    float halo = Mathf.Exp(-dl * 7f);
                    c += new Color(0.35f, 0.4f, 0.5f) * halo;
                    c = Color.Lerp(c, new Color(0.18f, 0.2f, 0.26f) * (0.6f + halo * 2f), nubes * 0.85f);
                    c.a = 1f;
                    px[y * w + x] = C(c);
                }
            return Make(w, h, px, false);
        }
    }
}
