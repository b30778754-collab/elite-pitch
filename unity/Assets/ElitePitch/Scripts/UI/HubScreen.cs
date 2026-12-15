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
        static readonly (string id, string name)[] Tabs = { ("overview", "Обзор"), ("squad", "Состав"), ("comp", "Турниры"), ("calendar", "Матчи"), ("transfers", "Трансферы") };
        VisualElement content, tabsRow, playBtn;
        ScrollView scroll;
        int selSlot = -1;
        Career C => App.I.C;

        public override void Build(VisualElement r)
        {
            var t = C.My;
            // вкладки сверху (бирюзовая полоса)
            tabsRow = U.E(r, "toptabs");
            var mb = U.E(tabsRow, "ttab"); mb.style.flexGrow = 0; mb.style.width = 100;
            U.Icon(mb, "menu", 52); U.Tap(mb, Menu);
            foreach (var tb in Tabs)
            {
                var b = U.E(tabsRow, "ttab" + (tb.id == Tab ? " on" : "")); U.Icon(b, TabIcon(tb.id), 46).AddToClassList("ico"); U.L(b, tb.name, "ttab-l");
                var id = tb.id; U.Tap(b, () => SetTab(id));
            }
            // карточка клуба
            var cc = U.E(r, "clubcard");
            var cb = U.E(cc, "crest-box"); U.Crest(cb, t, 110);
            var ti = U.E(cc, "grow"); ti.style.marginLeft = 24;
            U.LB(ti, t.name, "club-name ell");
            var pos = C.MyPos; U.L(ti, $"{pos}° {C.MyL.name}", "club-sub ell");
            var nmx = C.MyNext;
            U.LB(ti, C.S.seasonDone || nmx == null ? $"Сезон {C.SeasonLabel()} завершён" : nmx.compShort, "club-sub ell");
            if (nmx != null)
            {
                var nb = U.E(cc, "nextbox"); var vr = U.E(nb, "row"); U.Crest(vr, C.T(nmx.f.h), 54); var vsl = U.LB(vr, "VS", "t-sm"); vsl.style.marginLeft = 10; vsl.style.marginRight = 10; U.Crest(vr, C.T(nmx.f.a), 54);
                U.LB(nb, Career.FmtDate(nmx.date) + " " + nmx.date.Year, "nextbox-date");
            }
            // доверие, бюджет, состав
            var sr = U.E(r, "statsrow");
            var tcol = U.E(sr, "grow"); var trow = U.E(tcol, "row"); U.LB(trow, "Доверие", "grow"); U.LB(trow, C.S.trust.ToString(), "");
            var tb2 = U.E(tcol, "trust-bar"); var tf = U.E(tb2, "trust-fill"); tf.style.width = Length.Percent(C.S.trust);
            var mcol = U.E(sr); mcol.style.alignItems = Align.FlexEnd; mcol.style.marginLeft = 26; mcol.style.width = 260;
            U.LB(mcol, $"{t.squad.Count}/30 игроков", "t-sm"); U.LB(mcol, Career.Money(C.S.budget), "t-big").style.marginTop = 10;
            var b1 = U.E(sr, "sqbtn"); U.Icon(b1, "tactic", 48); U.LB(b1, "Тактика", "sqbtn-l").style.fontSize = 20; U.Tap(b1, () => SetTab("squad"));
            var b2 = U.E(sr, "sqbtn"); U.Icon(b2, "shop", 48); U.LB(b2, "Магазин", "sqbtn-l").style.fontSize = 20; U.Tap(b2, () => App.I.Show(new ShopScreen(() => new HubScreen())));

            scroll = U.Scroll(r);
            content = U.E(scroll.contentContainer, "pad");

            // нижняя панель: меню и большая кнопка «Играть»
            var bottom = U.E(r, "bottom"); bottom.style.paddingTop = 18; bottom.style.paddingBottom = 18;
            var br = U.E(bottom, "row");
            var ml = U.E(br, "menu-left"); U.Icon(ml, "menu", 44, Gfx.Teal).style.marginRight = 14; var mll = U.LB(ml, "Меню", "t-big"); mll.style.color = Gfx.Hex(Gfx.Teal); U.Tap(ml, Menu);
            if (C.S.seasonDone)
            {
                playBtn = U.E(br, "play-big"); U.LB(playBtn, "Итоги сезона", "play-big-l"); U.Tap(playBtn, () => App.I.Show(new SeasonScreen()));
            }
            else
            {
                var quick = U.E(br, "menu-left"); quick.style.width = 230; U.Icon(quick, "forward", 40, "#5F6F75").style.marginRight = 10; var ql = U.LB(quick, "Быстро", "t-big"); ql.style.color = Gfx.Hex("#5F6F75"); U.Tap(quick, Quick);
                playBtn = U.E(br, "play-big"); U.Icon(playBtn, "play", 52).style.marginRight = 18; U.LB(playBtn, "Играть", "play-big-l"); U.Tap(playBtn, Play);
            }
            Render();
        }

        static string TabIcon(string id) => id == "overview" ? "home" : id == "squad" ? "squad" : id == "comp" ? "trophy" : id == "calendar" ? "calendar" : "transfers";

        void SetTab(string id)
        {
            if (Tab == id) { scroll.scrollOffset = Vector2.zero; return; }
            Tab = id; selSlot = -1;
            int i = -1; foreach (var c in tabsRow.Children()) { if (i >= 0) c.EnableInClassList("on", Tabs[i].id == id); i++; }
            Render(); scroll.scrollOffset = Vector2.zero;
        }

        void Render()
        {
            content.Clear(); U.Space(content, 30);
            var body = U.E(content); U.FadeIn(body, 10);
            switch (Tab)
            {
                case "squad": Squad(body); break;
                case "comp": Comps(body); break;
                case "calendar": Calendar(body); break;
                case "transfers": Transfers(body); break;
                default: Overview(body); break;
            }
            U.Space(content, 40);
        }

        // ---------- обзор ----------
        void Overview(VisualElement c)
        {
            var nm = C.MyNext; var f = nm?.f;
            if (C.S.offers.Count > 0)
            {
                var oc = U.E(c, "card row"); oc.style.borderTopColor = oc.style.borderBottomColor = oc.style.borderLeftColor = oc.style.borderRightColor = Gfx.Hex("#D4921A");
                U.L(oc, $"Предложений о покупке ваших игроков: {C.S.offers.Count}", "grow wrap"); U.L(oc, "›", "h2 gold");
                U.Tap(oc, () => { tSeg = "offers"; SetTab("transfers"); });
            }
            if (f != null)
            {
                var card = U.E(c, "card card-hero"); card.style.backgroundImage = new StyleBackground(Gfx.Panel(C.My.color, .14f));
                var head = U.E(card, "row"); head.style.justifyContent = Justify.SpaceBetween;
                U.L(head, nm.cup ? nm.compShort : "Следующий матч", "t-sm"); U.L(head, $"{(nm.cup ? "" : nm.compShort + " · ")}{Career.FmtDate(nm.date)}", "t-sm");
                if (nm.cup) card.style.backgroundImage = new StyleBackground(Gfx.Panel(nm.c1));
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
            U.LC(row, val, "h3");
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
                if (id >= 0)
                {
                    var p = C.P(id);
                    var fcx = U.Face(pp, p, sl.role == "GK" ? "#F5C542" : t.color, 88); fcx.style.marginRight = 0;
                    if (slot == selSlot) { fcx.style.borderTopColor = fcx.style.borderBottomColor = fcx.style.borderLeftColor = fcx.style.borderRightColor = Gfx.Hex("#F5C542"); fcx.style.borderTopWidth = fcx.style.borderBottomWidth = fcx.style.borderLeftWidth = fcx.style.borderRightWidth = 5; }
                    U.L(pp, LastName(p.name), "pp-name");
                    var o = U.L(pp, p.ovr.ToString(), "pp-ovr"); U.SetFont(o, U.Bold);
                    if (p.pos != sl.role) o.style.backgroundColor = Gfx.Hex("#D9534F");
                    var fb = U.E(pp, "bar"); fb.style.width = 80; fb.style.height = 6; fb.style.marginTop = 4; var ff = U.E(fb, "bar-fill"); ff.style.width = Length.Percent(p.fit); ff.style.backgroundColor = Gfx.Hex(p.fit > 75 ? "#7CE0B5" : p.fit > 55 ? "#F5C542" : "#FF8A80");
                }
                else { var sh = U.E(pp, "pp-shirt"); U.L(sh, Ref.PosRu(sl.role), "pp-num").style.fontSize = 22; }
                U.Tap(pp, () => { selSlot = selSlot == slot ? -1 : slot; Render(); });
            }
            if (selSlot >= 0)
            {
                var hint = U.E(c, "card row"); hint.style.borderTopColor = hint.style.borderBottomColor = hint.style.borderLeftColor = hint.style.borderRightColor = Gfx.Hex("#D4921A");
                U.L(hint, $"Выбрана позиция {Ref.PosRu(slots[selSlot].role)}. Нажмите на игрока ниже, чтобы поставить его на это место.", "wrap grow t-sm");
            }

            // список
            var card = U.E(c, "card card-tight");
            var th = U.E(card, "th"); U.L(th, $"Игроки ({t.squad.Count})", "th-l grow"); U.L(th, "Поз", "th-l").style.width = 96; U.L(th, "Возр", "th-l num"); U.L(th, "Стоим.", "th-l").style.width = 130; U.L(th, "Сила", "th-l num-w");
            var list = C.SortedSquad(t);
            var xiSet = new HashSet<int>(t.xi);
            string lastPos = null; int topId = list.OrderByDescending(p => p.ovr).First().id;
            foreach (var p in list.OrderBy(p => xiSet.Contains(p.id) ? 0 : 1).ThenBy(p => Ref.PosOrder(p.pos)).ThenByDescending(p => p.ovr))
            {
                bool inXi = xiSet.Contains(p.id);
                string grp = inXi ? "Основной состав" : "Запас";
                if (grp != lastPos) { var g = U.E(card, "th"); U.LB(g, grp, "th-l"); lastPos = grp; }
                var row = U.E(card, "li"); row.style.paddingLeft = 18; row.style.paddingRight = 18;
                if (selSlot >= 0 && t.xi[selSlot] == p.id) row.AddToClassList("mine");
                U.Avatar(row, p, t.color).style.marginRight = 16;
                var info = U.E(row, "grow");
                var nm = U.LB(info, (p.legend ? "★ " : "") + p.name, "ell"); nm.style.fontSize = 28;
                U.Bar(info, p.fit, p.fit > 80 ? "#1F8A7A" : p.fit > 60 ? "#E8A23A" : "#D9534F", 220).style.marginTop = 8;
                string sub = p.inj > 0 ? $"травма {p.inj} {Career.Plural(p.inj, "тур", "тура", "туров")}" : (p.goals > 0 ? $"{p.goals} г." : "") + (p.rn > 0 ? $" {p.Rating:0.0}" : "");
                var sl = U.L(info, sub.Trim(), "t-xs"); if (p.inj > 0) sl.style.color = Gfx.Hex("#D9534F");
                var pb = U.E(row); pb.style.width = 96; U.PosBadge(pb, p.pos);
                U.L(row, p.age.ToString(), "num t-sm").style.color = Gfx.Hex(p.age >= 33 ? "#D9534F" : "#263238");
                var val = U.L(row, Career.Money(Career.Value(p)), "t-xs"); val.style.width = 130; val.style.color = Gfx.Hex("#3F4F55");
                var ow = U.E(row, "center"); ow.style.width = 90; U.Ovr(ow, p.ovr, avg);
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
                var av = U.Face(head, p, t.color, 150);
                var hi = U.E(head, "grow"); U.L(hi, p.name, "h2 wrap"); U.L(hi, $"{t.name} · {p.age} лет", "t-sm");
                U.Ovr(head, p.ovr, 70);
                var k = U.E(s, "card row"); k.style.paddingLeft = k.style.paddingRight = 6;
                Kpi(k, Ref.PosRu(p.pos), "позиция"); Kpi(k, p.apps.ToString(), "матчей"); Kpi(k, p.goals.ToString(), "голов"); Kpi(k, p.assists.ToString(), "передач");
                var k2 = U.E(s, "card row"); k2.style.paddingLeft = k2.style.paddingRight = 6;
                Kpi(k2, p.rn > 0 ? p.Rating.ToString("0.00") : "—", "ср. оценка"); Kpi(k2, $"{Mathf.RoundToInt(p.fit)}%", "свежесть"); Kpi(k2, p.pot.ToString(), "потенциал"); Kpi(k2, p.cGoals.ToString(), "голов за карьеру");
                if (p.inj > 0) U.L(s, $"Травма: пропустит ещё {p.inj} {Career.Plural(p.inj, "тур", "тура", "туров")}.", "red wrap gap");
                if (p.team == C.S.my)
                {
                    float sp = C.SellPrice(p); string block = C.SellBlock(p);
                    U.Btn(s, $"Продать за {Career.Money(sp)}", () =>
                    {
                        if (block != null) { App.I.Toast(block); return; }
                        var buyer = C.FindBuyer(p, sp); if (buyer == null) { App.I.Toast("Сейчас никто не готов купить игрока"); return; }
                        C.Sell(p, buyer, sp); App.I.Save(); App.I.CloseModal(); App.I.Toast($"{p.name} продан в «{buyer.name}» за {Career.Money(sp)}"); Render();
                    });
                }
                else
                {
                    float price = C.AskPrice(p); string block = C.BuyBlock(p);
                    U.L(s, $"Стоимость {Career.Money(Career.Value(p))} · клуб просит {Career.Money(price)}" + (C.IsKey(p) ? " (ключевой игрок)" : ""), "t-sm wrap gap-s");
                    U.Btn(s, $"Купить за {Career.Money(price)}", () =>
                    {
                        if (block != null) { App.I.Toast(block); return; }
                        C.Buy(p); App.I.Save(); App.I.CloseModal(); App.I.Sfx.Cheer(); App.I.Toast($"{p.name} теперь в вашем клубе!"); Render();
                    }, block == null ? "btn-gold" : "");
                    if (block != null) U.L(s, block, "t-sm red wrap gap");
                }
                U.Btn(s, "Закрыть", () => App.I.CloseModal(), p.team == C.S.my ? "btn-gold" : "btn-ghost");
            });
        }

        // ---------- таблица ----------
        void Table(VisualElement c, bool mini, string lid = null)
        {
            lid = lid ?? C.S.lg; var lg = C.L(lid);
            var st = C.Standings(lid); int myI = st.FindIndex(x => x.id == C.S.my);
            var card = U.E(c, "card card-tight");
            var h = U.E(card, "card-head"); U.L(h, mini ? "Турнирная таблица" : $"{lg.name}, {lg.country}", "h3"); if (mini) { U.L(h, "Вся таблица ›", "t-sm gold"); U.Tap(h, () => { cSeg = "league"; SetTab("comp"); }); }
            var th = U.E(card, "th"); U.L(th, "#", "th-l").style.width = 60; U.L(th, "Клуб", "th-l grow");
            if (!mini) { U.L(th, "И", "th-l num"); U.L(th, "В", "th-l num"); U.L(th, "Н", "th-l num"); U.L(th, "П", "th-l num"); }
            U.L(th, "Мячи", "th-l num-w"); U.L(th, "О", "th-l num");
            IEnumerable<int> idx = Enumerable.Range(0, st.Count);
            if (mini) { int from = Mathf.Clamp(myI - 2, 0, Mathf.Max(0, st.Count - 5)); idx = Enumerable.Range(from, Mathf.Min(5, st.Count)); }
            int down = lg.down; int up = lg.tier == 2 ? (C.S.leagues.FirstOrDefault(x => x.sub == lid)?.down ?? 0) : 0;
            var L = idx.ToList(); int n = st.Count;
            foreach (var i in L)
            {
                var r = st[i]; var t = C.T(r.id);
                var row = U.E(card, "li" + (r.id == C.S.my ? " mine" : "") + (i == L.Last() ? " li-last" : "")); row.style.minHeight = 96; row.style.paddingTop = row.style.paddingBottom = 14;
                var pos = U.LB(row, (i + 1).ToString(), ""); pos.style.width = 60;
                if (i == 0 || i < up) pos.style.color = Gfx.Hex(i == 0 ? "#D4921A" : "#1F8A5B"); else if (down > 0 && i >= n - down) pos.style.color = Gfx.Hex("#EB5A50");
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
            int shownNext = 0;
            for (int di = 0; di < C.S.days.Count; di++)
            {
                var d = C.S.days[di]; Fixture f = null; string label, sub = Career.FmtDate(C.DayDate(di)); string cupColor = null;
                if (d.t == "L") { f = C.MyLS.sched[d.i].fx.FirstOrDefault(x => x.h == C.S.my || x.a == C.S.my); label = $"Тур {d.i + 1}"; }
                else if (d.t == "E" || d.t == "W")
                {
                    var ct = C.Cont(d.t == "W" ? "cwc" : d.cup); if (ct == null || !ct.Has(C.S.my)) continue;
                    CupRound rr = d.i < ct.md ? (d.i < ct.lp.Count ? ct.lp[d.i] : null) : (d.i - ct.md < ct.ko.Count ? ct.ko[d.i - ct.md] : null);
                    if (rr == null) continue;
                    f = rr.fx.FirstOrDefault(x => x.h == C.S.my || x.a == C.S.my); label = ct.shortName; sub = d.i < ct.md ? (ct.mode == "grp" ? "группа, " : "") + rr.name : rr.name; cupColor = ct.c1;
                }
                else
                {
                    var cs = C.Cup(d.cup); if (cs == null || d.i >= cs.rounds.Count) continue;
                    f = cs.rounds[d.i].fx.FirstOrDefault(x => x.h == C.S.my || x.a == C.S.my); label = cs.shortName; sub = cs.rounds[d.i].name; cupColor = cs.c1;
                }
                if (f == null) continue;
                bool home = f.h == C.S.my; var opp = C.T(home ? f.a : f.h);
                bool isNext = di == C.S.day && !C.S.seasonDone;
                var row = U.E(card, "li" + (isNext ? " mine" : "")); row.style.minHeight = 104;
                var rc = U.E(row); rc.style.width = 190; var ll = U.LB(rc, label, "ell"); U.L(rc, sub, "t-xs ell");
                if (cupColor != null) ll.style.color = Gfx.Hex("#D4921A");
                var hb = U.E(row, "badge"); hb.style.backgroundColor = Gfx.Hex(home ? "#2D4B3B" : "#1B3528"); U.L(hb, home ? "Д" : "Г", "badge-l"); hb.style.minWidth = 56; hb.style.marginRight = 20;
                U.Crest(row, opp, 52).style.marginRight = 18;
                U.L(row, opp.name, "grow ell");
                if (f.played)
                {
                    int gf = home ? f.hg : f.ag, ga = home ? f.ag : f.hg;
                    string res = d.t == "C" ? (f.w == C.S.my ? "W" : "L") : gf > ga ? "W" : gf == ga ? "D" : "L";
                    U.LC(row, $"{gf}:{ga}" + (f.ps != "" ? "*" : ""), "h3");
                    var b = U.E(row, "res res-" + res); U.L(b, res == "W" ? "В" : res == "D" ? "Н" : "П", "res-l");
                    var ff = f; U.Tap(row, () => FixtureCard(ff));
                }
                else if (isNext && shownNext++ == 0) U.L(row, "следующий", "t-xs gold");
            }
            U.L(c, "* — победа или поражение в серии пенальти", "t-xs").style.marginTop = 4;
        }

        void FixtureCard(Fixture f)
        {
            App.I.Modal(s =>
            {
                var sb = U.E(s, "row gap");
                var a = U.E(sb, "sb-team"); U.Crest(a, C.T(f.h), 110); U.LB(a, C.T(f.h).name, "sb-name");
                var scl = U.LC(sb, $"{f.hg}:{f.ag}", "sb-score");
                if (f.ps != "") U.L(s, $"Серия пенальти {f.ps}", "t-sm gold mid gap-s");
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
            U.L(c, "Лучшие игроки лиги", "h3 gap-s");
            var pl = C.MyL.teams.SelectMany(t => C.T(t).squad).Select(C.P).ToList();
            Top(c, "Бомбардиры", pl.Where(p => p.goals > 0).OrderByDescending(p => p.goals).ThenByDescending(p => p.Rating).Take(10), p => p.goals.ToString());
            Top(c, "Ассистенты", pl.Where(p => p.assists > 0).OrderByDescending(p => p.assists).ThenByDescending(p => p.Rating).Take(10), p => p.assists.ToString());
            Top(c, "Средняя оценка", pl.Where(p => p.rn >= Math.Max(3, C.LeagueRound / 3)).OrderByDescending(p => p.Rating).Take(10), p => p.Rating.ToString("0.00"));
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
                U.LC(row, val(p), "h3");
                var pp = p; U.Tap(row, () => PlayerCard(pp));
            }
        }

        // ---------- турниры: лига, кубки, лучшие, другие лиги ----------
        static string cSeg = "league", cLeague = null; static string tSeg = "market", tPos = null; static bool tAfford = true;

        void Comps(VisualElement c)
        {
            var chips = U.E(c, "chips gap-s");
            U.Chip(chips, C.MyL.name, cSeg == "league", () => { cSeg = "league"; Render(); });
            foreach (var cs in C.S.cups) { var id = cs.id; U.Chip(chips, cs.shortName, cSeg == "cup:" + id, () => { cSeg = "cup:" + id; Render(); }); }
            foreach (var ct in C.S.conts.OrderByDescending(x => x.Has(C.S.my))) { var id = ct.id; U.Chip(chips, ct.shortName + (ct.Has(C.S.my) ? " •" : ""), cSeg == "ct:" + id, () => { cSeg = "ct:" + id; Render(); }); }
            U.Chip(chips, "Лучшие", cSeg == "stats", () => { cSeg = "stats"; Render(); });
            U.Chip(chips, "Другие лиги", cSeg == "other", () => { cSeg = "other"; Render(); });
            U.Space(c, 10);
            if (cSeg == "stats") Stats(c);
            else if (cSeg.StartsWith("cup:")) CupView(c, C.Cup(cSeg.Substring(4)));
            else if (cSeg.StartsWith("ct:")) ContView(c, C.Cont(cSeg.Substring(3)));
            else if (cSeg == "other")
            {
                var lc = U.E(c, "chips gap-s");
                if (cLeague == null || cLeague == C.S.lg) cLeague = C.S.leagues.First(l => l.id != C.S.lg).id;
                foreach (var l in C.S.leagues.Where(l => l.id != C.S.lg)) { var id = l.id; U.Chip(lc, $"{l.name} · {l.code}", cLeague == id, () => { cLeague = id; Render(); }); }
                Table(c, false, cLeague);
            }
            else Table(c, false);
        }

        void CupView(VisualElement c, CupState cs)
        {
            if (cs == null) { cSeg = "league"; Table(c, false); return; }
            var hero = U.E(c, "card card-hero"); hero.style.backgroundImage = new StyleBackground(Gfx.Panel(cs.c1));
            var hr = U.E(hero, "row");
            var cup = U.E(hr); cup.style.width = 110; cup.style.height = 128; cup.style.backgroundImage = new StyleBackground(Gfx.Trophy());
            var hi = U.E(hr, "grow"); hi.style.marginLeft = 26; U.L(hi, cs.name, "h2 wrap");
            bool inCup = cs.alive.Contains(C.S.my) && cs.winner < 0;
            string state = cs.winner >= 0 ? $"Победитель: {C.T(cs.winner).name}" : inCup ? $"Вы в турнире · осталось {cs.alive.Count} команд" : $"Вы выбыли · осталось {cs.alive.Count} команд";
            U.L(hi, state, "t-sm wrap");
            U.L(hi, $"{cs.total} участников · призовые победителю {Career.Money(cs.pz * 3 + .2f)}", "t-xs");
            for (int k = cs.rounds.Count - 1; k >= 0; k--)
            {
                var rd = cs.rounds[k];
                var card = U.E(c, "card card-tight"); var h = U.E(card, "card-head"); U.L(h, Cap(rd.name), "h3"); U.L(h, rd.done ? "сыграно" : "впереди", "t-sm " + (rd.done ? "" : "gold"));
                var list = rd.fx.OrderByDescending(f => f.h == C.S.my || f.a == C.S.my).ToList();
                foreach (var f in list)
                {
                    bool mine = f.h == C.S.my || f.a == C.S.my;
                    var row = U.E(card, "li" + (mine ? " mine" : "")); row.style.minHeight = 90; row.style.paddingTop = row.style.paddingBottom = 10;
                    var a = U.L(row, C.T(f.h).name, "grow ell right"); a.style.fontSize = 30; if (f.played && f.w == f.h) U.SetFont(a, U.Bold);
                    var sc = U.LC(row, f.played ? $"{f.hg}:{f.ag}" : "–", "h3 mid"); sc.style.width = 170;
                    if (f.ps != "") { sc.text = $"{f.hg}:{f.ag}\nпен. {f.ps}"; sc.style.fontSize = 30; }
                    var b = U.L(row, C.T(f.a).name, "grow ell"); b.style.fontSize = 30; if (f.played && f.w == f.a) U.SetFont(b, U.Bold);
                }
                if (rd.byes.Count > 0) { var row = U.E(card, "li li-last"); U.L(row, $"Без игры проходят: {rd.byes.Count} команд" + (rd.byes.Contains(C.S.my) ? ", в том числе ваша" : ""), "t-sm wrap"); }
            }
        }

        void ContView(VisualElement c, ContState cs)
        {
            if (cs == null) { cSeg = "league"; Table(c, false); return; }
            var hero = U.E(c, "card card-hero"); hero.style.backgroundImage = new StyleBackground(Gfx.Panel(cs.c1));
            var hr = U.E(hero, "row");
            var cup = U.E(hr); cup.style.width = 110; cup.style.height = 128; cup.style.backgroundImage = new StyleBackground(Gfx.Trophy());
            var hi = U.E(hr, "grow"); hi.style.marginLeft = 26; U.L(hi, cs.name + (cs.year > 0 ? " " + cs.year : ""), "h2 wrap");
            string state = cs.winner >= 0 ? $"Победитель: {C.T(cs.winner).name}" : cs.Has(C.S.my) ? "Вы участвуете" : "Вы не участвуете — турнир идёт без вас";
            U.L(hi, state, "t-sm wrap"); U.L(hi, $"{cs.teams.Count} клубов · победителю {Career.Money(cs.pr[8])}", "t-xs");
            for (int k = cs.ko.Count - 1; k >= 0; k--) RoundCard(c, Cap(cs.ko[k].name), cs.ko[k]);
            if (cs.mode == "grp")
            {
                foreach (var g in cs.groups.OrderByDescending(g => g.teams.Contains(C.S.my)))
                    MiniTable(c, g.name, C.Sorted(g.table), 2, 0);
            }
            else
            {
                var st = C.Sorted(cs.table);
                MiniTable(c, "Общий этап · 1–8 сразу в 1/8, 9–24 стыки", st, 8, 24);
            }
            for (int k = cs.lp.Count - 1; k >= 0; k--)
            {
                var my = cs.lp[k].fx.FirstOrDefault(f => f.h == C.S.my || f.a == C.S.my);
                if (my == null) continue;
                var rd = new CupRound { name = cs.lp[k].name, done = cs.lp[k].done }; rd.fx.Add(my);
                RoundCard(c, (cs.mode == "grp" ? "Группа, " : "Общий этап, ") + cs.lp[k].name, rd);
            }
        }

        void RoundCard(VisualElement c, string title, CupRound rd)
        {
            var card = U.E(c, "card card-tight"); var h = U.E(card, "card-head"); U.L(h, title, "h3"); U.L(h, rd.done ? "сыграно" : "впереди", "t-sm " + (rd.done ? "" : "gold"));
            foreach (var f in rd.fx.OrderByDescending(f => f.h == C.S.my || f.a == C.S.my))
            {
                bool mine = f.h == C.S.my || f.a == C.S.my;
                var row = U.E(card, "li" + (mine ? " mine" : "")); row.style.minHeight = 90; row.style.paddingTop = row.style.paddingBottom = 10;
                var a = U.L(row, C.T(f.h).name, "grow ell right"); a.style.fontSize = 30; if (f.played && f.w == f.h) U.SetFont(a, U.Bold);
                var sc = U.LC(row, f.played ? $"{f.hg}:{f.ag}" : "–", "h3 mid"); sc.style.width = 170;
                if (f.ps != "") { sc.text = $"{f.hg}:{f.ag}\nпен. {f.ps}"; sc.style.fontSize = 30; }
                var b = U.L(row, C.T(f.a).name, "grow ell"); b.style.fontSize = 30; if (f.played && f.w == f.a) U.SetFont(b, U.Bold);
            }
        }

        void MiniTable(VisualElement c, string title, List<Row> st, int green, int blue)
        {
            var card = U.E(c, "card card-tight"); var h = U.E(card, "card-head"); U.L(h, title, "h3 wrap grow");
            var th = U.E(card, "th"); U.L(th, "#", "th-l").style.width = 60; U.L(th, "Клуб", "th-l grow"); U.L(th, "И", "th-l num"); U.L(th, "Мячи", "th-l num-w"); U.L(th, "О", "th-l num");
            for (int i = 0; i < st.Count; i++)
            {
                var r = st[i]; var t = C.T(r.id);
                var row = U.E(card, "li" + (r.id == C.S.my ? " mine" : "") + (i < green ? " zone-g" : i < blue ? " zone-b" : "")); row.style.minHeight = 84; row.style.paddingTop = row.style.paddingBottom = 8;
                U.LB(row, (i + 1).ToString(), "").style.width = 52;
                U.Crest(row, t, 46).style.marginRight = 16;
                var nm = U.L(row, t.name, "grow ell"); nm.style.fontSize = 30; if (r.id == C.S.my) U.SetFont(nm, U.Bold);
                U.L(row, r.p.ToString(), "num t-sm"); U.L(row, $"{r.gf}:{r.ga}", "num-w t-sm"); U.LB(row, r.pts.ToString(), "num");
            }
        }

        static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

        // ---------- трансферы ----------
        void Transfers(VisualElement c)
        {
            var k = U.E(c, "card row"); k.style.paddingLeft = k.style.paddingRight = 10;
            Kpi(k, Career.Money(C.S.budget), "бюджет"); Kpi(k, C.My.squad.Count.ToString(), "в составе"); Kpi(k, C.S.bought.ToString(), "куплено"); Kpi(k, C.S.sold.ToString(), "продано");
            var seg = U.E(c, "chips gap-s");
            U.Chip(seg, "Рынок", tSeg == "market", () => { tSeg = "market"; Render(); });
            U.Chip(seg, "Продать", tSeg == "sell", () => { tSeg = "sell"; Render(); });
            U.Chip(seg, $"Предложения{(C.S.offers.Count > 0 ? " · " + C.S.offers.Count : "")}", tSeg == "offers", () => { tSeg = "offers"; Render(); });
            if (tSeg == "sell") { SellList(c); return; }
            if (tSeg == "offers") { Offers(c); return; }
            var pc = U.E(c, "chips");
            foreach (var (code, name) in new[] { ((string)null, "Все"), ("GK", "ВР"), ("DEF", "ЗЩ"), ("MID", "ПЗ"), ("FWD", "НП") })
            { var cc = code; U.Chip(pc, name, tPos == code, () => { tPos = cc; Render(); }); }
            U.Chip(pc, "По карману", tAfford, () => { tAfford = !tAfford; Render(); });
            U.Space(c, 10);
            var list = C.Market(tPos, tAfford, 50); int avg = C.TeamRating(C.My);
            if (list.Count == 0) { var e = U.E(c, "card"); U.L(e, "Нет подходящих игроков. Снимите фильтр «По карману» или продайте кого-нибудь.", "t-sm wrap"); return; }
            var card = U.E(c, "card card-tight");
            for (int i = 0; i < list.Count; i++)
            {
                var p = list[i]; var t = C.T(p.team);
                var row = U.E(card, "li" + (i == list.Count - 1 ? " li-last" : ""));
                U.PosBadge(row, p.pos);
                var info = U.E(row, "grow"); info.style.marginLeft = 22; U.LB(info, p.name, "ell"); U.L(info, $"{t.name} · {p.age} лет", "t-xs ell");
                var pr = U.E(row); pr.style.alignItems = Align.FlexEnd; pr.style.marginRight = 20; U.LB(pr, Career.Money(C.AskPrice(p)), "green"); U.L(pr, C.IsKey(p) ? "ключевой" : "цена", "t-xs");
                U.Ovr(row, p.ovr, avg);
                var pp = p; U.Tap(row, () => PlayerCard(pp));
            }
        }

        void SellList(VisualElement c)
        {
            var card = U.E(c, "card card-tight"); var list = C.SortedSquad(C.My); int avg = C.TeamRating(C.My);
            for (int i = 0; i < list.Count; i++)
            {
                var p = list[i]; var row = U.E(card, "li" + (i == list.Count - 1 ? " li-last" : ""));
                U.PosBadge(row, p.pos);
                var info = U.E(row, "grow"); info.style.marginLeft = 22; U.LB(info, p.name, "ell"); U.L(info, $"{p.age} лет · {p.apps} матчей", "t-xs");
                var pr = U.E(row); pr.style.alignItems = Align.FlexEnd; pr.style.marginRight = 20; U.LB(pr, Career.Money(C.SellPrice(p)), "green"); U.L(pr, "продажа", "t-xs");
                U.Ovr(row, p.ovr, avg);
                var pp = p; U.Tap(row, () => PlayerCard(pp));
            }
        }

        void Offers(VisualElement c)
        {
            if (C.S.offers.Count == 0) { var e = U.E(c, "card"); U.L(e, "Пока предложений нет. Клубы присылают их по ходу сезона за ваших лучших игроков.", "t-sm wrap"); return; }
            foreach (var o in C.S.offers.ToList())
            {
                var p = C.P(o.pid); var t = C.T(o.team);
                var card = U.E(c, "card");
                var r = U.E(card, "row gap-s"); U.Crest(r, t, 80); var i = U.E(r, "grow"); i.style.marginLeft = 24;
                U.LB(i, $"«{t.name}» хочет купить", "wrap"); U.L(i, $"{p.name}, {Ref.PosRu(p.pos)}, OVR {p.ovr}, {p.age} лет", "t-sm wrap");
                U.L(card, $"Предлагают {Career.Money(o.price)} · стоимость игрока {Career.Money(Career.Value(p))}", "green gap-s");
                var br = U.E(card, "row");
                var ok = U.Btn(br, "Продать", () => { C.AcceptOffer(o); App.I.Save(); App.I.Sfx.Cheer(); App.I.Toast($"{p.name} продан за {Career.Money(o.price)}"); Render(); }, "btn-gold btn-sm grow"); ok.style.marginRight = 14;
                U.Btn(br, "Отказать", () => { C.DeclineOffer(o); App.I.Save(); Render(); }, "btn-sm grow");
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
            var res = C.FinishDay(null); App.I.Save();
            App.I.Show(new ResultScreen(res));
        }

        void Menu()
        {
            App.I.Modal(s =>
            {
                U.L(s, "Меню", "h2 gap");
                var cr = U.E(s, "row gap"); U.L(cr, "Ваши монеты", "grow t-sm"); App.CoinPill(cr, App.I.Acc.coins, null);
                U.Btn(s, "Магазин и инвентарь", () => { App.I.CloseModal(); App.I.Show(new ShopScreen(() => new HubScreen())); }, "btn-gold");
                U.Btn(s, "Промокод", () => { App.I.CloseModal(); App.I.Show(new ShopScreen(() => new HubScreen(), "promo")); });
                U.Btn(s, "Настройки", () => { App.I.CloseModal(); App.I.Later(MenuScreen.Settings, 280); });
                U.Btn(s, "Сохранить игру", () => { App.I.Save(); App.I.CloseModal(); App.I.Toast("Игра сохранена"); });
                U.Btn(s, "Выйти в главное меню", () => { App.I.Save(); App.I.CloseModal(); App.I.Show(new MenuScreen()); });
                U.Btn(s, "Закрыть", () => App.I.CloseModal(), "btn-ghost");
            });
        }

        public override void OnShow() { App.I.GrantTrophyCoins(); }

        public override bool Back()
        {
            if (Tab != "overview") { SetTab("overview"); return true; }
            App.I.Save(); App.I.Show(new MenuScreen()); return true;
        }
    }
}
