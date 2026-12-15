// Elite Pitch — маленькие помощники для построения интерфейса из кода
using System;
using ElitePitch.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElitePitch.UI
{
    public static class U
    {
        public static Font Body, Bold, Cond, CondMid;

        public static VisualElement E(VisualElement parent, string cls = null)
        {
            var e = new VisualElement(); if (!string.IsNullOrEmpty(cls)) foreach (var c in cls.Split(' ')) e.AddToClassList(c);
            parent?.Add(e); return e;
        }

        public static Label L(VisualElement parent, string text, string cls = null)
        {
            var l = new Label(text); if (!string.IsNullOrEmpty(cls)) foreach (var c in cls.Split(' ')) l.AddToClassList(c);
            l.pickingMode = PickingMode.Ignore;
            if (cls != null)
            {
                if (cls.Contains("sb-score") || cls.Contains("menu-title") || cls.Contains("lc-ovr") || cls.Contains("lc-ini") || cls.Contains("h-xl"))
                    SetFont(l, Cond);
                else if (cls.Contains("h1") || cls.Contains("h2") || cls.Contains("h3") || cls.Contains("kpi-v") || cls.Contains("ovr-l") || cls.Contains("pp-num") || cls.Contains("crest-txt") || cls.Contains("top-name")
                    || cls.Contains("btn-label") || cls.Contains("badge-l") || cls.Contains("chip-label") || cls.Contains("res-l") || cls.Contains("money") || cls.Contains("ev-tag-l") || cls.Contains("avatar-l") || cls.Contains("pp-ovr")
                    || cls.Contains("goal-word") || cls.Contains("lc-name") || cls.Contains("b "))
                    SetFont(l, Bold);
            }
            parent?.Add(l); return l;
        }

        public static Label LB(VisualElement parent, string text, string cls = null) { var l = L(parent, text, cls); SetFont(l, Bold); return l; }
        public static Label LC(VisualElement parent, string text, string cls = null) { var l = L(parent, text, cls); if (cls == null || !(cls.Contains("sb-score") || cls.Contains("lc-"))) SetFont(l, Bold); else SetFont(l, Cond); return l; }

        public static void SetFont(VisualElement e, Font f) { if (f != null) e.style.unityFontDefinition = FontDefinition.FromFont(f); }

        /// Нажимаемый элемент: подсветка при нажатии, звук, действие. Не захватывает указатель, поэтому список можно прокручивать.
        public static void Tap(VisualElement el, Action action, bool sound = true)
        {
            el.AddToClassList("tap");
            Vector2 start = Vector2.zero; bool down = false;
            el.RegisterCallback<PointerDownEvent>(e => { down = true; start = e.position; el.AddToClassList("pressed"); });
            el.RegisterCallback<PointerMoveEvent>(e => { if (down && ((Vector2)e.position - start).sqrMagnitude > 900) { down = false; el.RemoveFromClassList("pressed"); } });
            el.RegisterCallback<PointerLeaveEvent>(e => { el.RemoveFromClassList("pressed"); });
            el.RegisterCallback<PointerUpEvent>(e => { el.RemoveFromClassList("pressed"); });
            el.RegisterCallback<ClickEvent>(e =>
            {
                if (!down) return; down = false; e.StopPropagation();
                if (sound) App.I.Sfx.Click();
                try { action?.Invoke(); } catch (Exception ex) { Debug.LogException(ex); }
            });
        }

        public static VisualElement Btn(VisualElement parent, string text, Action action, string cls = "")
        {
            var b = E(parent, "btn " + cls); L(b, text, "btn-label"); Tap(b, action); return b;
        }

        public static VisualElement Chip(VisualElement parent, string text, bool on, Action action)
        {
            var c = E(parent, "chip" + (on ? " on" : "")); L(c, text, "chip-label"); Tap(c, action); return c;
        }

        public static void FadeIn(VisualElement e, long delayMs = 20)
        {
            e.AddToClassList("fade");
            e.schedule.Execute(() => e.AddToClassList("in")).StartingIn(delayMs);
        }

        public static VisualElement Crest(VisualElement parent, Team t, float size)
        {
            var c = E(parent, "crest");
            c.style.width = size; c.style.height = size * 148f / 128f; c.style.flexShrink = 0;
            c.style.backgroundImage = new StyleBackground(Gfx.Shield(t.color));
            var l = L(c, Career.Short(t.name), "crest-txt"); l.style.fontSize = size * .3f; if (Light(t.color)) l.style.color = Gfx.Hex("#263238");
            return c;
        }

        public static bool Light(string hex) { var c = Gfx.Hex(hex); return c.r * .3f + c.g * .59f + c.b * .11f > .72f; }

        public static VisualElement PosBadge(VisualElement parent, string pos)
        {
            var b = E(parent, "badge b-" + pos.ToLower()); L(b, Ref.PosRu(pos), "badge-l"); return b;
        }

        public static VisualElement Ovr(VisualElement parent, int ovr, int teamAvg)
        {
            var o = E(parent, "ovr" + (ovr >= teamAvg + 4 ? " hi" : ovr < teamAvg - 4 ? " lo" : "")); L(o, ovr.ToString(), "ovr-l"); return o;
        }

        public static VisualElement Bar(VisualElement parent, float pct, string color = null, float width = 0)
        {
            var b = E(parent, "bar"); if (width > 0) b.style.width = width;
            var f = E(b, "bar-fill"); f.style.width = Length.Percent(Mathf.Clamp(pct, 0, 100));
            f.style.backgroundColor = Gfx.Hex(color ?? (pct > 80 ? "#3CC173" : pct > 60 ? "#E5AC2E" : "#EB5A50"));
            return b;
        }

        static readonly System.Collections.Generic.Dictionary<string, Texture2D> tex = new System.Collections.Generic.Dictionary<string, Texture2D>();
        public static Texture2D Tex(string path)
        {
            if (!tex.TryGetValue(path, out var t)) { t = Resources.Load<Texture2D>("ElitePitch/" + path); tex[path] = t; }
            return t;
        }

        /// Иконка из Resources/ElitePitch/Icons, перекрашенная в нужный цвет
        public static VisualElement Icon(VisualElement parent, string name, float size, string color = "#FFFFFF")
        {
            var e = E(parent); e.style.width = size; e.style.height = size; e.style.flexShrink = 0; e.pickingMode = PickingMode.Ignore;
            var t = Tex("Icons/" + name); if (t != null) e.style.backgroundImage = new StyleBackground(t);
            e.style.unityBackgroundImageTintColor = Gfx.Hex(color);
            return e;
        }

        static string FaceGroup(string np)
        {
            switch (np)
            {
                case "eng": case "fra": case "ger": return "eu";
                case "esp": case "ita": return "sp";
                case "bra": return "br";
                case "afr": return "af";
                case "kaz": case "kgz": case "uzb": case "tjk": return "ca";
                case "chn": case "kor": case "jpn": return "ea";
                default: return "ru";
            }
        }

        /// Лицо игрока: светлый фон, футболка цвета клуба и нарисованная голова
        public static VisualElement Avatar(VisualElement parent, Player p, string teamColor) => Face(parent, p, teamColor, 72);

        public static VisualElement Face(VisualElement parent, Player p, string teamColor, float size)
        {
            var a = E(parent, "face"); a.style.width = size; a.style.height = size; a.style.flexShrink = 0;
            a.style.borderTopLeftRadius = a.style.borderTopRightRadius = a.style.borderBottomLeftRadius = a.style.borderBottomRightRadius = size / 2;
            a.style.backgroundImage = new StyleBackground(Gfx.Gradient("#F4F6F3", "#CFD8DA"));
            if (p.legend) a.style.backgroundImage = new StyleBackground(p.special ? Gfx.Gradient("#CFE6FF", "#4D8FE0") : Gfx.Gradient("#FFF4CF", "#E2B33F"));
            int h = 0; foreach (char ch in p.name) h = unchecked(h * 31 + ch);
            int idx = (int)((uint)(h ^ (p.id * 7919)) % 36);
            float z = size * 1.18f, off = -(z - size) / 2;
            var shirt = E(a); shirt.pickingMode = PickingMode.Ignore; shirt.style.position = Position.Absolute; shirt.style.left = off; shirt.style.top = off + size * .04f; shirt.style.width = z; shirt.style.height = z;
            var st = Tex("Faces/shirt"); if (st != null) shirt.style.backgroundImage = new StyleBackground(st);
            shirt.style.unityBackgroundImageTintColor = Gfx.Hex(teamColor);
            var head = E(a); head.pickingMode = PickingMode.Ignore; head.style.position = Position.Absolute; head.style.left = off; head.style.top = off + size * .04f; head.style.width = z; head.style.height = z;
            var ht = Tex($"Faces/{FaceGroup(p.np)}_{idx}"); if (ht != null) head.style.backgroundImage = new StyleBackground(ht);
            if (st == null || ht == null) { var parts = p.name.Split(' '); var l = L(a, (parts.Length >= 2 ? $"{parts[0][0]}{parts[parts.Length - 1][0]}" : p.name.Substring(0, Math.Min(2, p.name.Length))).ToUpper(), "avatar-l"); l.style.color = Gfx.Hex("#263238"); }
            return a;
        }

        public static ScrollView Scroll(VisualElement parent)
        {
            var s = new ScrollView(ScrollViewMode.Vertical); s.AddToClassList("scroll");
            s.verticalScrollerVisibility = ScrollerVisibility.Hidden; s.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            s.touchScrollBehavior = ScrollView.TouchScrollBehavior.Elastic;
            s.scrollDecelerationRate = .135f; s.elasticity = .1f;
            parent?.Add(s); return s;
        }

        public static void Space(VisualElement parent, float h) { var e = E(parent); e.style.height = h; e.style.flexShrink = 0; }
    }
}
