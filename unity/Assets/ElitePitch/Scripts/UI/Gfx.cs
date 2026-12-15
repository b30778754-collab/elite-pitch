// Elite Pitch — текстуры, которые рисуются кодом: фон стадиона, поле, щит эмблемы, кубок
using System.Collections.Generic;
using UnityEngine;

namespace ElitePitch.UI
{
    public static class Gfx
    {
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        static Texture2D New(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            return t;
        }

        public static Color Hex(string hex, float a = 1f)
        {
            if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out var c)) { c.a = a; return c; }
            return new Color(.12f, .48f, .27f, a);
        }

        /// Ночное небо стадиона: тёмный градиент, светящиеся прожекторы и газон внизу
        public static Texture2D Stadium(bool withPitch)
        {
            string key = "stadium" + withPitch; if (cache.TryGetValue(key, out var c)) return c;
            int w = 270, h = 480; var t = New(w, h); var px = new Color[w * h];
            var top = Hex("#061009"); var mid = Hex("#0B1D14"); var low = Hex("#0F2A1B");
            Vector2[] lights = { new Vector2(.12f, .93f), new Vector2(.88f, .93f), new Vector2(.5f, .99f) };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float v = y / (float)(h - 1), u = x / (float)(w - 1);
                    Color col = v > .5f ? Color.Lerp(mid, top, (v - .5f) * 2f) : Color.Lerp(low, mid, v * 2f);
                    foreach (var L in lights)
                    {
                        float dx = (u - L.x) * 1.0f, dy = (v - L.y) * 1.7f; float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float g = Mathf.Clamp01(1f - d / .55f); g = g * g * .32f;
                        col += new Color(1f, .85f, .45f) * g;
                    }
                    if (withPitch && v < .30f)
                    {
                        float k = Mathf.Clamp01((.30f - v) / .30f);
                        bool stripe = ((int)((v * 30f) + Mathf.Pow(k, .6f) * 4f)) % 2 == 0;
                        var grass = Color.Lerp(Hex("#123C26"), Hex("#1E6A42"), k) * (stripe ? 1f : .9f); grass.a = 1;
                        col = Color.Lerp(col, grass, Mathf.SmoothStep(0, 1, Mathf.Clamp01(k * 3f)));
                    }
                    col.a = 1; px[y * w + x] = col;
                }
            t.SetPixels(px); t.Apply(); cache[key] = t; return t;
        }

        public const string Teal = "#1F7A6C";

        /// Светлая панель с лёгким оттенком цвета сверху
        public static Texture2D Panel(string hex, float k = .16f)
        {
            var c = Color.Lerp(Color.white, Hex(hex), k); c.a = 1;
            return Gradient("#" + ColorUtility.ToHtmlStringRGB(c), "#FFFFFF");
        }

        public static Color Header(string hex) => Hex(Teal);

        public static Texture2D Gradient(string topHex, string bottomHex)
        {
            string key = "g" + topHex + bottomHex; if (cache.TryGetValue(key, out var c)) return c;
            var t = New(4, 128); var a = Hex(topHex); var b = Hex(bottomHex);
            for (int y = 0; y < 128; y++) { var col = Color.Lerp(b, a, y / 127f); for (int x = 0; x < 4; x++) t.SetPixel(x, y, col); }
            t.Apply(); cache[key] = t; return t;
        }

        /// Футбольное поле сверху (вертикальное)
        public static Texture2D Pitch()
        {
            if (cache.TryGetValue("pitch", out var c)) return c;
            int w = 360, h = 504; var t = New(w, h); var px = new Color[w * h];
            var g1 = Hex("#33A55A"); var g2 = Hex("#2E9B53");
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = ((y / 42) % 2 == 0) ? g1 : g2;
            var line = new Color(1, 1, 1, .5f);
            void P(int x, int y) { if (x >= 0 && y >= 0 && x < w && y < h) px[y * w + x] = Color.Lerp(px[y * w + x], line, line.a * 1.6f); }
            void H(int x0, int x1, int y) { for (int x = x0; x <= x1; x++) { P(x, y); P(x, y + 1); } }
            void V(int x, int y0, int y1) { for (int y = y0; y <= y1; y++) { P(x, y); P(x + 1, y); } }
            int m = 12; H(m, w - m, m); H(m, w - m, h - m - 1); V(m, m, h - m); V(w - m - 1, m, h - m); H(m, w - m, h / 2);
            for (int a = 0; a < 720; a++) { float r = 46, an = a * Mathf.Deg2Rad * .5f; P((int)(w / 2 + Mathf.Cos(an) * r), (int)(h / 2 + Mathf.Sin(an) * r)); P((int)(w / 2 + Mathf.Cos(an) * (r + 1)), (int)(h / 2 + Mathf.Sin(an) * (r + 1))); }
            int bw = 180, bh = 72; H(w / 2 - bw / 2, w / 2 + bw / 2, m + bh); V(w / 2 - bw / 2, m, m + bh); V(w / 2 + bw / 2, m, m + bh);
            H(w / 2 - bw / 2, w / 2 + bw / 2, h - m - bh); V(w / 2 - bw / 2, h - m - bh, h - m); V(w / 2 + bw / 2, h - m - bh, h - m);
            int sw = 80, sh = 26; H(w / 2 - sw / 2, w / 2 + sw / 2, m + sh); V(w / 2 - sw / 2, m, m + sh); V(w / 2 + sw / 2, m, m + sh);
            H(w / 2 - sw / 2, w / 2 + sw / 2, h - m - sh); V(w / 2 - sw / 2, h - m - sh, h - m); V(w / 2 + sw / 2, h - m - sh, h - m);
            t.SetPixels(px); t.Apply(); cache["pitch"] = t; return t;
        }

        /// Горизонтальное поле (для экрана матча): то же поле, повёрнутое на 90°
        public static Texture2D PitchH()
        {
            if (cache.TryGetValue("pitchH", out var c)) return c;
            var v = Pitch(); int w = v.height, h = v.width; var t = New(w, h); var src = v.GetPixels(); var px = new Color[w * h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) px[y * w + x] = src[x * v.width + (v.width - 1 - y)];
            t.SetPixels(px); t.Apply(); cache["pitchH"] = t; return t;
        }

        /// Щит эмблемы клуба (сглаженный, со светлым бликом)
        public static Texture2D Shield(string hex)
        {
            string key = "sh" + hex; if (cache.TryGetValue(key, out var c)) return c;
            int w = 128, h = 148; var t = New(w, h); var px = new Color[w * h];
            var baseC = Hex(hex); Color.RGBToHSV(baseC, out var hh, out var ss, out var vv);
            var dark = Color.HSVToRGB(hh, Mathf.Min(1, ss * 1.05f), vv * .62f); var light = Color.HSVToRGB(hh, ss * .75f, Mathf.Min(1, vv * 1.18f + .06f));
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float d = ShieldDist(x + .5f, h - 1 - y + .5f, w, h);   // >0 внутри
                    float a = Mathf.Clamp01(d + .5f);
                    if (a <= 0) { px[y * w + x] = new Color(0, 0, 0, 0); continue; }
                    float v = (h - 1 - y) / (float)h;
                    Color col = d < 7 ? dark : Color.Lerp(light, baseC, Mathf.Clamp01(v * 1.4f));
                    if (d >= 7 && d < 10) col = Color.Lerp(col, Color.white, .35f);
                    if (d >= 10 && x + v * h * .55f < w * .62f) col = Color.Lerp(col, Color.white, .10f);
                    col.a = a; px[y * w + x] = col;
                }
            t.SetPixels(px); t.Apply(); cache[key] = t; return t;
        }

        // приблизительное расстояние до границы щита в пикселях (y сверху вниз)
        static float ShieldDist(float x, float y, int w, int h)
        {
            float cx = w / 2f; float top = 4, side = 4, bottom = h - 4;
            float shoulder = h * .58f;
            float dTop = y - top - (Mathf.Abs(x - cx) < w * .3f ? 0 : (Mathf.Abs(x - cx) - w * .3f) * -.15f);
            float tt = Mathf.Clamp01((y - shoulder) / (bottom - shoulder));
            float halfW = y < shoulder ? (cx - side) : (cx - side) * (1 - Mathf.Pow(tt, 1.7f));
            float dSide = halfW - Mathf.Abs(x - cx);
            if (y > shoulder) dSide *= .7f;
            float dBottom = bottom - y;
            return Mathf.Min(dTop, Mathf.Min(dSide, dBottom));
        }

        /// Золотой кубок для экрана победы
        public static Texture2D Trophy()
        {
            if (cache.TryGetValue("trophy", out var c)) return c;
            int w = 220, h = 256; var t = New(w, h); var px = new Color[w * h];
            var g0 = Hex("#9C6E08"); var g1 = Hex("#F2C230"); var g2 = Hex("#FFE48A");
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float fy = h - 1 - y, cx = w / 2f, dx = x - cx; bool inside = false;
                    if (fy > 20 && fy < 120) { float hw = 70 - Mathf.Pow((fy - 20) / 100f, 2) * 52; inside = Mathf.Abs(dx) < hw; }            // чаша
                    if (fy >= 118 && fy < 168) inside |= Mathf.Abs(dx) < 11;                                                                     // ножка
                    if (fy >= 166 && fy < 186) inside |= Mathf.Abs(dx) < 34 + (fy - 166) * .6f;                                                    // подставка
                    if (fy >= 186 && fy < 236) inside |= Mathf.Abs(dx) < 52;                                                                     // основание
                    if (fy > 30 && fy < 100) { float r = Mathf.Sqrt(Mathf.Pow(Mathf.Abs(dx) - 74, 2) + Mathf.Pow(fy - 60, 2)); inside |= r > 18 && r < 30 && Mathf.Abs(dx) > 62; }  // ручки
                    if (!inside) { px[y * w + x] = new Color(0, 0, 0, 0); continue; }
                    float k = (dx + cx) / w; Color col = k < .35f ? Color.Lerp(g0, g2, k / .35f) : Color.Lerp(g2, g0, (k - .35f) / .65f);
                    col = Color.Lerp(col, g1, .35f);
                    if (fy >= 196 && fy < 226 && Mathf.Abs(dx) < 40) col = Hex("#1E6A42");
                    col.a = 1; px[y * w + x] = col;
                }
            t.SetPixels(px); t.Apply(); cache["trophy"] = t; return t;
        }
    }
}
