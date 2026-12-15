// Elite Pitch — главный экран карьеры: обзор, состав, таблица, календарь, статистика
using System;
using System.Collections.Generic;
using System.Linq;
using ElitePitch.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElitePitch.UI
{
    public class HubScreen : Page
    {
        public static string Tab = "overview";
        static readonly (string id, string name)[] Tabs = { ("overview", "Обзор"), ("squad", "Состав"), ("table", "Таблица"), ("calendar", "Матчи"), ("stats", "Лучшие") };
        VisualElement content, tabsRow, playBtn;
        ScrollView scroll;
        int selSlot = -1;
        Career C => App.I.C;

        public override void Build(VisualElement r)
        {
            var t = C.My;
            // верхняя панель
            var top = U.E(r, "top");
            U.Crest(top, t, 96);
            var ti = U.E(top, "grow"); ti.style.marginLeft = 26;
            U.L(ti, t.name, "top-name ell");
            U.L(ti, $"{C.MyL.name} · {C.SeasonLabel()} · {(C.S.seasonDone ? "сезон завершён" : $"тур {C.S.round + 1} из {C.Rounds}")}", "top-sub ell");
            var mcol = U.E(top); mcol.style.alignItems = Align.FlexEnd;
            U.L(mcol, Career.Money(C.S.budget), "money"); U.L(mcol, "бюджет", "t-xs");
            var menu = U.E(top, "icon-btn"); menu.style.alignItems = Align.Center;
            for (int i = 0; i < 3; i++) { var bar = U.E(menu); bar.style.width = 40; bar.style.height = 5; bar.style.marginTop = bar.style.marginBottom = 4; bar.style.backgroundColor = Color.white; bar.pickingMode = PickingMode.Ignore; }
            U.Tap(menu, Menu);

            scroll = U.Scroll(r);
            content = U.E(scroll.contentContainer, "pad");

            // нижняя панель: кнопка матча и вкладки
            var bottom = U.E(r, "bottom");
            var br = U.E(bottom, "row");
            if (C.S.seasonDone)
            {
                playBtn = U.Btn(br, "Итоги сезона", () => App.I.Show(new SeasonScreen()), "btn-gold grow");
                playBtn.style.marginBottom = 0;
            }
            else
            {
                var quick = U.Btn(br, "Быстро", Quick, "btn-ghost"); quick.style.marginBottom = 0; quick.style.marginRight = 18; quick.style.width = 300;
                playBtn = U.Btn(br, "Играть матч", Play, "btn-gold grow"); playBtn.style.marginBottom = 0;
            }
            tabsRow = U.E(bottom, "tabs");
            foreach (var tb in Tabs)
            {
                var b = U.E(tabsRow, "tab" + (tb.id == Tab ? " on" : "")); U.E(b, "tab-dot"); U.L(b, tb.name, "tab-label");
                var id = tb.id; U.Tap(b, () => SetTab(id));
            }
            Render();
        }

        void SetTab(string id)
        {
            if (Tab == id) { scroll.scrollOffset = Vector2.zero; return; }
            Tab = id; selSlot = -1;
            int i = 0; foreach (var c in tabsRow.Children()) { c.EnableInClassList("on", Tabs[i++].id == id); }
            Render(); scroll.scrollOffset = Vector2.zero;
        }

        void Render()
        {
            content.Clear(); U.Space(content, 30);
            var body = U.E(content); U.FadeIn(body, 10);
            switch (Tab)
            {
                case "squad": Squad(body); break;
                case "table": Table(body, false); break;
                case "calendar": Calendar(body); break;
                case "stats": Stats(body); break;
                default: Overview(body); break;
            }
            U.Space(content, 40);
        }

        // ---------- обзор ----------
        void Overview(VisualElement c)
        {
            var f = C.MyNext;
            if (f != null)
            {
                var card = U.E(c, "card card-hero"); card.style.backgroundImage = new StyleBackground(Gfx.Gradient("#1E5A3A", "#0F2A1B"));
                var head = U.E(card, "row"); head.style.justifyContent = Justify.SpaceBetween;
                U.L(head, "Следующий матч", "t-sm gold"); U.L(head, $"Тур {C.S.round + 1} · {Career.FmtDate(C.RoundDate(C.S.round))}", "t-sm");
                var vs = U.E(card, "row"); vs.style.marginTop = 26;
                TeamCol(vs, C.T(f.h), f.h == C.S.my ? "дома" : "");
                var mid = U.E(vs, "center"); mid.style.width = 160; U.LC(mid, "VS", "h2 muted");
                TeamCol(vs, C.T(f.a), f.a == C.S.my ? "в гостях" : "");
                var opp = C.T(f.h == C.S.my ? f.a : f.h); int ro = C.TeamRating(opp), rm = C.TeamRating(C.My);
                U.L(card, ro > rm + 2 ? $"Соперник сильнее: рейтинг {ro} против {rm}." : ro < rm - 2 ? $"Вы фаворит: рейтинг {rm} против {ro}." : $"Равный матч: {rm} против {ro}.", "t-sm mid wrap").style.marginTop = 22;
            }
            // позиция и форма
            var st = C.Standings(); var me = st.First(x => x.id == C.S.my);
            var k = U.E(c, "card row"); k.style.paddingLeft = k.style.paddingRight = 10;
            Kpi(k, $"{C.MyPos}", $"место из {st.Count}");
            Kpi(k, $"{me.pts}", "очков");
            Kpi(k, $"{me.gf}:{me.ga}", "мячи");
            Kpi(k, $"{C.S.trust}%", "доверие");
            if (me.form.Length > 0)
            {
                var fr = U.E(c, "card row"); U.L(fr, "Форма", "t-sm grow");
                foreach (var ch in me.form) { var b = U.E(fr, "res res-" + ch); U.L(b, ch == 'W' ? "В" : ch == 'D' ? "Н" : "П", "res-l"); }
            }
            // мини-таблица
            Table(c, true);
            // лучшие в команде
            var sq = C.My.squad.Select(C.P).ToList();
            var sc = sq.OrderByDescending(p => p.goals).ThenByDescending(p => p.Rating).FirstOrDefault();
            var rt = sq.Where(p => p.rn > 0).OrderByDescending(p => p.Rating).FirstOrDefault();
            if (sc != null && (sc.goals > 0 || rt != null))
            {
                var card = U.E(c, "card card-tight"); var h = U.E(card, "card-head"); U.L(h, "Лидеры команды", "h3");
                if (sc.goals > 0) PersonRow(card, sc, "Бомбардир", $"{sc.goals} {Career.Plural(sc.goals, "гол", "гола", "голов")}", rt == null);
                if (rt != null) PersonRow(card, rt, "Лучшая оценка", rt.Rating.ToString("0.00"), true);
            }
            // новости
            if (C.S.news.Count > 0)
            {
                var card = U.E(c, "card card-tight"); var h = U.E(card, "card-head"); U.L(h, "Новости клуба", "h3");
                var list = C.S.news.Take(6).ToList();
                for (int i = 0; i < list.Count; i++) { var row = U.E(card, "li" + (i == list.Count - 1 ? " li-last" : "")); row.style.minHeight = 90; U.L(row, list[i], "wrap grow"); }
            }
        }

        void TeamCol(VisualElement parent, Team t, string note)
        {
            var col = U.E(parent, "grow center");
            U.Crest(col, t, 150);
            U.LB(col, t.name, "sb-name");
            if (note != "") U.L(col, note, "t-xs");
        }

        static void Kpi(VisualElement parent, string v, string l)
        {
            var k = U.E(parent, "kpi center"); U.L(k, v, "kpi-v"); U.L(k, l, "kpi-l mid");
        }

        void PersonRow(VisualElement card, Player p, string title, string val, bool last)
        {
            var row = U.E(card, "li" + (last ? " li-last" : ""));
            U.Avatar(row, p, C.My.color);
            var i = U.E(row, "grow"); U.L(i, title, "t-xs"); U.LB(i, p.name, "ell");
            U.LC(row, val, "h3 gold");
            U.Tap(row, () => PlayerCard(p));
        }

        // ---------- состав ----------
        void Squad(VisualElement c)
        {
            var t = C.My; C.EnsureXI(t); var slots = Ref.Form(t.form); int avg = C.TeamRating(t);
            U.L(c, "Схема", "t-sm gap-s");
            var fc = U.E(c, "chips gap-s");
            foreach (var f in Ref.FormNames) { var ff = f; U.Chip(fc, f, f == t.form, () => { t.form = ff; t.xi = new List<int>(); C.EnsureXI(t); App.I.Save(); Render(); }); }
            U.L(c, "Тактика", "t-sm gap-s");
            var tc = U.E(c, "chips");
            foreach (var tn in Ref.TacticNames) { var tt = tn; U.Chip(tc, tn, tn == t.tactic, () => { t.tactic = tt; App.I.Save(); Render(); }); }
            U.L(c, Ref.Tactic(t.tactic).desc, "t-sm wrap gap");

            // поле
            var pitch = U.E(c, "pitch gap"); pitch.style.backgroundImage = new StyleBackground(Gfx.Pitch());
            for (int i = 0; i < slots.Length; i++)
            {
                int id = t.xi[i]; var sl = slots[i]; int slot = i;
                var pp = U.E(pitch, "pp" + (id < 0 ? " pp-empty" : "") + (slot == selSlot ? " sel" : ""));
                pp.style.left = Length.Percent(sl.x); pp.style.top = Length.Percent(sl.y * .92f + 3);
                var shirt = U.E(pp, "pp-shirt"); shirt.style.backgroundColor = Gfx.Hex(sl.role == "GK" ? "#E5AC2E" : t.color);
                if (id >= 0)
                {
                    var p = C.P(id); U.L(shirt, p.num > 0 ? p.num.ToString() : "", "pp-num");
                    U.L(pp, LastName(p.name), "pp-name");
                    var o = U.L(pp, p.ovr.ToString(), "pp-ovr"); U.SetFont(o, U.Bold);
                    if (p.pos != sl.role) o.style.backgroundColor = Gfx.Hex("#EB5A50");
                }
                else U.L(pp, Ref.PosRu(sl.role), "pp-name");
                U.Tap(pp, () => { selSlot = selSlot == slot ? -1 : slot; Render(); });
            }
            if (selSlot >= 0)
            {
                var hint = U.E(c, "card row"); hint.style.borderTopColor = hint.style.borderBottomColor = hint.style.borderLeftColor = hint.style.borderRightColor = Gfx.Hex("#F2C230");
                U.L(hint, $"Выбрана позиция {Ref.PosRu(slots[selSlot].role)}. Нажмите на игрока ниже, чтобы поставить его на это место.", "wrap grow t-sm");
            }

            // список
            var card = U.E(c, "card card-tight");
            var th = U.E(card, "th"); U.L(th, "Игрок", "th-l grow"); U.L(th, "Свеж.", "th-l").style.width = 150; U.L(th, "OVR", "th-l num-w");
            var list = C.SortedSquad(t);
            var xiSet = new HashSet<int>(t.xi);
            string lastPos = null;
            foreach (var p in list.OrderBy(p => xiSet.Contains(p.id) ? 0 : 1).ThenBy(p => Ref.PosOrder(p.pos)).ThenByDescending(p => p.ovr))
            {
                bool inXi = xiSet.Contains(p.id);
                string grp = inXi ? "Основной состав" : "Запас";
                if (grp != lastPos) { var g = U.E(card, "th"); U.L(g, grp, "th-l gold"); lastPos = grp; }
                var row = U.E(card, "li");
                if (selSlot >= 0 && t.xi[selSlot] == p.id) row.AddToClassList("mine");
                U.PosBadge(row, p.pos);
                var info = U.E(row, "grow"); info.style.marginLeft = 22;
                var nm = U.LB(info, (p.num > 0 ? p.num + ". " : "") + p.name, "ell");
                string sub = $"{p.age} лет"; if (p.inj > 0) sub += $" · травма {p.inj} {Career.Plural(p.inj, "тур", "тура", "туров")}"; if (p.goals > 0) sub += $" · {p.goals} г."; if (p.rn > 0) sub += $" · {p.Rating:0.0}";
                var sl = U.L(info, sub, "t-xs"); if (p.inj > 0) sl.style.color = Gfx.Hex("#EB5A50");
                var fb = U.E(row); fb.style.width = 150; fb.style.marginRight = 10; U.Bar(fb, p.fit); U.L(fb, $"{Mathf.RoundToInt(p.fit)}%", "t-xs");
                U.Ovr(row, p.ovr, avg);
                var pid = p.id;
                U.Tap(row, () =>
                {
                    if (selSlot >= 0)
                    {
                        if (C.P(pid).inj > 0) { App.I.Toast("Игрок травмирован и не может выйти на поле"); return; }
                        C.SwapInXI(selSlot, pid); selSlot = -1; App.I.Save(); Render();
                    }
                    else PlayerCard(C.P(pid));
                });
            }
            U.Btn(c, "Автосостав", () => { t.xi = C.AutoXI(t); selSlot = -1; App.I.Save(); Render(); App.I.Toast("Лучший состав на поле"); }, "btn-ghost").style.marginTop = 10;
        }

        static string LastName(string n) { var p = n.Split(' '); return p[p.Length - 1]; }

        public void PlayerCard(Player p)
        {
            var t = C.T(p.team);
            App.I.Modal(s =>
            {
                var head = U.E(s, "row gap");
                var av = U.Avatar(head, p, t.color); av.style.width = av.style.height = 150; av.style.borderTopLeftRadius = av.style.borderTopRightRadius = av.style.borderBottomLeftRadius = av.style.borderBottomRightRadius = 75;
                var hi = U.E(head, "grow"); U.L(hi, p.name, "h2 wrap"); U.L(hi, $"{t.name} · {p.age} лет", "t-sm");
                U.Ovr(head, p.ovr, 70);
                var k = U.E(s, "card row"); k.style.paddingLeft = k.style.paddingRight = 6;
                Kpi(k, Ref.PosRu(p.pos), "позиция"); Kpi(k, p.apps.ToString(), "матчей"); Kpi(k, p.goals.ToString(), "голов"); Kpi(k, p.assists.ToString(), "передач");
                var k2 = U.E(s, "card row"); k2.style.paddingLeft = k2.style.paddingRight = 6;
                Kpi(k2, p.rn > 0 ? p.Rating.ToString("0.00") : "—", "ср. оценка"); Kpi(k2, $"{Mathf.RoundToInt(p.fit)}%", "свежесть"); Kpi(k2, p.pot.ToString(), "потенциал"); Kpi(k2, p.cGoals.ToString(), "голов за карьеру");
                if (p.inj > 0) U.L(s, $"Травма: пропустит ещё {p.inj} {Career.Plural(p.inj, "тур", "тура", "туров")}.", "red wrap gap");
                U.Btn(s, "Закрыть", () => App.I.CloseModal(), "btn-gold");
            });
        }

        // ---------- таблица ----------
        void Table(VisualElement c, bool mini)
        {
            var st = C.Standings(); int myI = st.FindIndex(x => x.id == C.S.my);
            var card = U.E(c, "card card-tight");
            var h = U.E(card, "card-head"); U.L(h, mini ? "Турнирная таблица" : $"{C.MyL.name}, {C.MyL.country}", "h3"); if (mini) { var all = U.L(h, "Вся таблица ›", "t-sm gold"); U.Tap(h, () => SetTab("table")); }
            var th = U.E(card, "th"); U.L(th, "#", "th-l").style.width = 60; U.L(th, "Клуб", "th-l grow");
            if (!mini) { U.L(th, "И", "th-l num"); U.L(th, "В", "th-l num"); U.L(th, "Н", "th-l num"); U.L(th, "П", "th-l num"); }
            U.L(th, "Мячи", "th-l num-w"); U.L(th, "О", "th-l num");
            IEnumerable<int> idx = Enumerable.Range(0, st.Count);
            if (mini) { int from = Mathf.Clamp(myI - 2, 0, Mathf.Max(0, st.Count - 5)); idx = Enumerable.Range(from, Mathf.Min(5, st.Count)); }
            var L = idx.ToList(); int n = st.Count;
            foreach (var i in L)
            {
                var r = st[i]; var t = C.T(r.id);
                var row = U.E(card, "li" + (r.id == C.S.my ? " mine" : "") + (i == L.Last() ? " li-last" : "")); row.style.minHeight = 96; row.style.paddingTop = row.style.paddingBottom = 14;
                var pos = U.LB(row, (i + 1).ToString(), ""); pos.style.width = 60;
                if (i == 0) pos.style.color = Gfx.Hex("#F2C230"); else if (i >= n - 2 && C.MyL.tier == 1) pos.style.color = Gfx.Hex("#EB5A50");
                U.Crest(row, t, 52).style.marginRight = 18;
                U.L(row, t.name, (r.id == C.S.my ? "b " : "") + "grow ell").style.fontSize = 32;
                if (!mini) { U.L(row, r.p.ToString(), "num t-sm"); U.L(row, r.w.ToString(), "num t-sm"); U.L(row, r.d.ToString(), "num t-sm"); U.L(row, r.l.ToString(), "num t-sm"); }
                U.L(row, $"{r.gf}:{r.ga}", "num-w t-sm"); U.LB(row, r.pts.ToString(), "num");
            }
        }

        // ---------- календарь ----------
        void Calendar(VisualElement c)
        {
            var card = U.E(c, "card card-tight");
            var h = U.E(card, "card-head"); U.L(h, $"Матчи клуба, {C.SeasonLabel()}", "h3");
            for (int r = 0; r < C.S.sched.Count; r++)
            {
                var f = C.S.sched[r].fx.FirstOrDefault(x => x.h == C.S.my || x.a == C.S.my); if (f == null) continue;
                bool home = f.h == C.S.my; var opp = C.T(home ? f.a : f.h);
                var row = U.E(card, "li" + (r == C.S.round && !C.S.seasonDone ? " mine" : "")); row.style.minHeight = 104;
                var rc = U.E(row); rc.style.width = 160; U.LB(rc, $"Тур {r + 1}", ""); U.L(rc, Career.FmtDate(C.RoundDate(r)), "t-xs");
                var hb = U.E(row, "badge"); hb.style.backgroundColor = Gfx.Hex(home ? "#2D4B3B" : "#1B3528"); U.L(hb, home ? "Д" : "Г", "badge-l"); hb.style.minWidth = 56; hb.style.marginRight = 20;
                U.Crest(row, opp, 52).style.marginRight = 18;
                U.L(row, opp.name, "grow ell");
                if (f.played)
                {
                    int gf = home ? f.hg : f.ag, ga = home ? f.ag : f.hg; string res = gf > ga ? "W" : gf == ga ? "D" : "L";
                    U.LC(row, $"{gf}:{ga}", "h3");
                    var b = U.E(row, "res res-" + res); U.L(b, res == "W" ? "В" : res == "D" ? "Н" : "П", "res-l");
                    var ff = f; U.Tap(row, () => FixtureCard(ff));
                }
                else U.L(row, r == C.S.round ? "следующий" : "", "t-xs gold");
            }
        }

        void FixtureCard(Fixture f)
        {
            App.I.Modal(s =>
            {
                var sb = U.E(s, "row gap");
                var a = U.E(sb, "sb-team"); U.Crest(a, C.T(f.h), 110); U.LB(a, C.T(f.h).name, "sb-name");
                U.LC(sb, $"{f.hg}:{f.ag}", "sb-score");
                var b = U.E(sb, "sb-team"); U.Crest(b, C.T(f.a), 110); U.LB(b, C.T(f.a).name, "sb-name");
                if (!string.IsNullOrEmpty(f.scorers))
                    foreach (var g in f.scorers.Split(';'))
                    {
                        var p = g.Split('|'); if (p.Length < 3) continue;
                        var row = U.E(s, "row gap-s"); row.style.justifyContent = p[1] == "0" ? Justify.FlexStart : Justify.FlexEnd;
                        U.L(row, $"{p[0]}'  {p[2]}", "t-sm");
                    }
                U.Space(s, 20);
                U.Btn(s, "Закрыть", () => App.I.CloseModal(), "btn-gold");
            });
        }

        // ---------- лучшие ----------
        void Stats(VisualElement c)
        {
            var pl = C.MyL.teams.SelectMany(t => C.T(t).squad).Select(C.P).ToList();
            Top(c, "Бомбардиры", pl.Where(p => p.goals > 0).OrderByDescending(p => p.goals).ThenByDescending(p => p.Rating).Take(10), p => p.goals.ToString());
            Top(c, "Ассистенты", pl.Where(p => p.assists > 0).OrderByDescending(p => p.assists).ThenByDescending(p => p.Rating).Take(10), p => p.assists.ToString());
            Top(c, "Средняя оценка", pl.Where(p => p.rn >= Math.Max(3, C.S.round / 3)).OrderByDescending(p => p.Rating).Take(10), p => p.Rating.ToString("0.00"));
            if (C.S.history.Count > 0 || C.S.trophies.Count > 0)
            {
                var card = U.E(c, "card card-tight"); var h = U.E(card, "card-head"); U.L(h, "История", "h3");
                foreach (var t in C.S.trophies) { var row = U.E(card, "li"); var cup = U.E(row); cup.style.width = 54; cup.style.height = 62; cup.style.marginRight = 18; cup.style.backgroundImage = new StyleBackground(Gfx.Trophy()); U.LB(row, t, "gold grow wrap"); }
                foreach (var r in C.S.history.AsEnumerable().Reverse()) { var row = U.E(card, "li"); U.LB(row, r.season, "").style.width = 170; U.L(row, $"{r.pos}-е место, {r.pts} очк. Чемпион: {r.champion}", "t-sm grow wrap"); }
            }
        }

        void Top(VisualElement c, string title, IEnumerable<Player> list, Func<Player, string> val)
        {
            var L = list.ToList(); if (L.Count == 0) { var e = U.E(c, "card"); U.L(e, title, "h3 gap-s"); U.L(e, "Пока нет данных — сыграйте несколько туров.", "t-sm wrap"); return; }
            var card = U.E(c, "card card-tight"); var h = U.E(card, "card-head"); U.L(h, title, "h3");
            for (int i = 0; i < L.Count; i++)
            {
                var p = L[i]; var t = C.T(p.team);
                var row = U.E(card, "li" + (p.team == C.S.my ? " mine" : "") + (i == L.Count - 1 ? " li-last" : "")); row.style.minHeight = 100; row.style.paddingTop = row.style.paddingBottom = 14;
                U.LB(row, (i + 1).ToString(), "").style.width = 56;
                U.Avatar(row, p, t.color);
                var info = U.E(row, "grow"); U.LB(info, p.name, "ell"); U.L(info, t.name, "t-xs ell");
                U.LC(row, val(p), "h3 gold");
                var pp = p; U.Tap(row, () => PlayerCard(pp));
            }
        }

        // ---------- действия ----------
        void Play()
        {
            var t = C.My; C.EnsureXI(t);
            if (t.xi.Count(x => x >= 0) < 11) { App.I.Toast("Не хватает здоровых игроков для состава"); }
            var m = C.StartMyMatch(); if (m == null) return;
            App.I.Show(new LiveScreen(m));
        }

        void Quick()
        {
            var res = C.FinishRound(null); App.I.Save();
            App.I.Show(new ResultScreen(res));
        }

        void Menu()
        {
            App.I.Modal(s =>
            {
                U.L(s, "Меню", "h2 gap");
                U.Btn(s, "Настройки", () => { App.I.CloseModal(); App.I.Later(MenuScreen.Settings, 280); });
                U.Btn(s, "Сохранить игру", () => { App.I.Save(); App.I.CloseModal(); App.I.Toast("Игра сохранена"); });
                U.Btn(s, "Выйти в главное меню", () => { App.I.Save(); App.I.CloseModal(); App.I.Show(new MenuScreen()); });
                U.Btn(s, "Закрыть", () => App.I.CloseModal(), "btn-gold");
            });
        }

        public override bool Back()
        {
            if (Tab != "overview") { SetTab("overview"); return true; }
            App.I.Save(); App.I.Show(new MenuScreen()); return true;
        }
    }
}
