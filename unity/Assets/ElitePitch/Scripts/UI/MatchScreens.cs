using System;
// Elite Pitch — живой матч, итоги матча и итоги сезона
using System.Collections.Generic;
using System.Linq;
using ElitePitch.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElitePitch.UI
{
    public class LiveScreen : Page
    {
        readonly Match m; Career C => App.I.C;
        readonly NextMatch nm;
        int mySide; int shown; float acc; bool paused = true, holding, finished, started; int speed = 1;
        IVisualElementScheduledItem timer;
        Label pauseLabel, minLabel, bigLabel, tacLabel, spdLabel; VisualElement minFill, body, goalOv;
        ScrollView scroll; string view = "my";
        readonly List<(Fixture f, Match mm)> all = new List<(Fixture, Match)>();
        readonly Dictionary<Match, (Label score, VisualElement box, VisualElement ico, Label who, Label min)> rows = new Dictionary<Match, (Label, VisualElement, VisualElement, Label, Label)>();
        readonly Dictionary<Match, int> seen = new Dictionary<Match, int>();
        VisualElement feed, seg; Label myScore, possL; VisualElement possH;

        public LiveScreen(Match match) { m = match; nm = App.I.C.MyNext; }

        public override void Build(VisualElement r)
        {
            mySide = m.hId == C.S.my ? 0 : 1;
            bool ko = C.DayIsKo();
            C.Pre.Clear();
            foreach (var f in C.DayFixtures())
            {
                bool mine = f.h == C.S.my || f.a == C.S.my;
                var mm = mine ? m : new Match(C, f.h, f.a) { ko = ko };
                if (!mine) C.Pre[f] = mm;
                all.Add((f, mm)); seen[mm] = 0;
            }
            all.Sort((x, y) => (y.mm == m).CompareTo(x.mm == m));

            // минута и турнир
            var head = U.E(r); head.style.backgroundColor = Color.white; head.style.paddingLeft = head.style.paddingRight = 24; head.style.paddingTop = 22; head.style.paddingBottom = 18;
            head.style.borderBottomWidth = 1; head.style.borderBottomColor = Gfx.Hex("#DDE3E6");
            var mr = U.E(head, "row");
            var bar = U.E(mr, "minbar"); minFill = U.E(bar, "minbar-fill"); minFill.style.width = Length.Percent(0); minLabel = U.LB(minFill, "0'", "minbar-l");
            var skip = U.E(mr, "sqbtn"); skip.style.width = 100; skip.style.height = 84; U.LB(skip, "»", "sqbtn-l").style.fontSize = 40; U.Tap(skip, SkipToEnd);
            var cr = U.E(head, "row"); cr.style.marginTop = 16;
            var badge = U.E(cr, "center"); badge.style.width = 84; badge.style.height = 84; badge.style.borderTopLeftRadius = badge.style.borderTopRightRadius = badge.style.borderBottomLeftRadius = badge.style.borderBottomRightRadius = 14;
            badge.style.backgroundColor = Gfx.Hex(nm?.c1 ?? Gfx.Teal); U.LB(badge, Career.Short(nm?.comp ?? "Матч"), "t-sm").style.color = Color.white;
            var ci = U.E(cr, "grow"); ci.style.marginLeft = 20;
            var parts = (nm?.comp ?? "").Split(new[] { ", " }, 2, StringSplitOptions.None);
            U.LB(ci, parts[0], "h3").style.color = Gfx.Hex(Gfx.Teal); U.LB(ci, parts.Length > 1 ? Cap(parts[1]) : "", "t-big").style.color = Gfx.Hex(Gfx.Teal);
            if (nm != null) U.L(cr, Career.FmtDate(nm.date) + " " + nm.date.Year, "t-sm").style.color = Gfx.Hex(Gfx.Teal);
            seg = U.E(head, "chips"); seg.style.marginTop = 16; seg.style.marginBottom = -8;
            U.Chip(seg, "Мой матч", true, () => SetView("my"));
            U.Chip(seg, $"Все матчи ({all.Count})", false, () => SetView("all"));

            scroll = U.Scroll(r); body = U.E(scroll.contentContainer, "pad"); body.style.paddingTop = 18;

            // низ: тактика, скорость, главная кнопка
            var bottom = U.E(r, "bottom"); var br = U.E(bottom, "row");
            var tc = U.E(br, "card"); tc.style.marginBottom = 0; tc.style.marginRight = 12; tc.style.width = 250; tc.style.paddingTop = tc.style.paddingBottom = 14;
            U.LB(tc, "Тактика", "t-sm"); tacLabel = U.LB(tc, Short(m.tac[mySide]), ""); tacLabel.style.color = Gfx.Hex(Gfx.Teal); tacLabel.style.marginTop = 4;
            U.Tap(tc, () => TacticSheet(false));
            var sp = U.E(br, "card"); sp.style.marginBottom = 0; sp.style.marginRight = 12; sp.style.width = 170; sp.style.paddingTop = sp.style.paddingBottom = 14;
            U.LB(sp, "Скорость", "t-sm"); spdLabel = U.LB(sp, "x1", ""); spdLabel.style.color = Gfx.Hex(Gfx.Teal); spdLabel.style.marginTop = 4;
            U.Tap(sp, () => { speed = speed == 1 ? 2 : speed == 2 ? 4 : 1; spdLabel.text = "x" + speed; });
            var big = U.E(br, "play-big"); bigLabel = U.LB(big, "Начать матч", "play-big-l"); U.Tap(big, MainButton);

            goalOv = U.E(r, "goal-ov"); goalOv.pickingMode = PickingMode.Ignore;
            Render();
        }

        static string Short(string t) => t == "Сбалансированная" ? "Баланс" : t == "Высокий прессинг" ? "Прессинг" : t;
        static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

        void SetView(string v)
        {
            view = v; int i = 0;
            foreach (var ch in seg.Children()) ch.EnableInClassList("on", (i++ == 0) == (v == "my"));
            Render(); scroll.scrollOffset = Vector2.zero;
        }

        void MainButton()
        {
            if (finished) { Finish(); return; }
            if (!started) { started = true; paused = false; App.I.Sfx.Whistle(); App.I.Sfx.Ambience(true); bigLabel.text = "Пауза"; return; }
            paused = !paused; bigLabel.text = paused ? "Продолжить" : "Пауза";
        }

        // ---------- отрисовка ----------
        void Render()
        {
            body.Clear(); rows.Clear(); feed = null; myScore = null;
            if (view == "all") RenderAll(); else RenderMy();
        }

        void RenderAll()
        {
            VisualElement list = null;
            foreach (var (f, mm) in all)
            {
                bool mine = mm == m;
                if (!mine && list == null) { list = U.E(body, "card card-tight"); }
                var row = U.E(mine ? body : list, "fxrow" + (mine ? " mine" : ""));
                var meta = U.E(row, "row"); U.L(meta, $"{Attendance(f.h):N0} зрителей".Replace(',', ' '), "fx-meta"); 
                var line = U.E(row, "row"); line.style.marginTop = 6;
                var hn = U.L(line, C.T(f.h).name, "fx-team right"); U.Crest(line, C.T(f.h), 56).style.marginLeft = 10;
                var box = U.E(line, "scorebox"); var sl = U.LB(box, $"{mm.hg} - {mm.ag}", "scorebox-l");
                U.Crest(line, C.T(f.a), 56).style.marginRight = 10; U.L(line, C.T(f.a).name, "fx-team");
                var evc = U.E(line, "evcol row"); var ico = U.E(evc, "ev-ico"); ico.style.display = DisplayStyle.None;
                var who = U.LB(evc, "", "ell grow"); who.style.fontSize = 26; var mn = U.L(evc, "", "t-sm"); mn.style.marginLeft = 8;
                rows[mm] = (sl, box, ico, who, mn);
                UpdateRow(mm);
                if (mine) U.Tap(row, () => SetView("my"));
            }
        }

        void UpdateRow(Match mm)
        {
            if (!rows.TryGetValue(mm, out var r)) return;
            r.score.text = mm.psH >= 0 ? $"{mm.hg} - {mm.ag} ({mm.psH}:{mm.psA})" : $"{mm.hg} - {mm.ag}";
            var last = mm.ev.LastOrDefault(e => e.type == Ev.Goal || e.type == Ev.Yellow || e.type == Ev.Red);
            if (last == null) return;
            r.ico.style.display = DisplayStyle.Flex;
            bool goal = last.type == Ev.Goal;
            r.ico.style.backgroundColor = Gfx.Hex(goal ? "#1F8A7A" : last.type == Ev.Red ? "#D9534F" : "#F5C542");
            r.ico.style.width = goal ? 30 : 24; r.ico.style.borderTopLeftRadius = r.ico.style.borderTopRightRadius = r.ico.style.borderBottomLeftRadius = r.ico.style.borderBottomRightRadius = goal ? 15 : 4; r.ico.style.height = goal ? 30 : 34;
            r.who.text = ShortName(C.P(last.pid).name); r.min.text = last.min + "'";
        }

        static string ShortName(string n) { var p = n.Split(' '); return p.Length >= 2 ? $"{p[0][0]}. {p[p.Length - 1]}" : n; }
        int Attendance(int home) { var t = C.T(home); return (int)(Math.Min(80000, 4000 + t.budget * 450) * (0.85 + (home * 37 % 15) / 100.0)); }

        void RenderMy()
        {
            var h = C.T(m.hId); var a = C.T(m.aId);
            var top = U.E(body, "card"); top.style.paddingTop = top.style.paddingBottom = 20;
            var tr = U.E(top, "row");
            var hc = U.E(tr, "grow"); hc.style.alignItems = Align.FlexEnd; U.LB(hc, h.name, "h3 right"); U.L(hc, $"{Short(m.tac[0])} | {h.form}", "t-xs right");
            U.Crest(tr, h, 76).style.marginLeft = 14;
            myScore = U.LB(tr, "", "h1 mid"); myScore.style.width = 200; myScore.style.color = Gfx.Hex("#263238");
            U.Crest(tr, a, 76).style.marginRight = 14;
            var ac = U.E(tr, "grow"); U.LB(ac, a.name, "h3"); U.L(ac, $"{a.form} | {Short(m.tac[1])}", "t-xs");
            var pr = U.E(top, "row"); pr.style.marginTop = 16; possL = U.L(pr, "", "t-sm grow"); 
            var poss = U.E(top, "poss"); possH = U.E(poss); possH.style.backgroundColor = Gfx.Hex(h.color); var pa = U.E(poss); pa.style.flexGrow = 1; pa.style.backgroundColor = Gfx.Hex(a.color);
            // поле с обоими составами
            var pitch = U.E(body); pitch.style.height = 760; pitch.style.borderTopLeftRadius = pitch.style.borderTopRightRadius = pitch.style.borderBottomLeftRadius = pitch.style.borderBottomRightRadius = 14; pitch.style.overflow = Overflow.Hidden; pitch.style.marginBottom = 16;
            pitch.style.backgroundImage = new StyleBackground(Gfx.PitchH());
            for (int sd = 0; sd < 2; sd++)
            {
                var t = C.T(m.Team(sd)); var x = m.x[sd]; var sl = m.s[sd];
                for (int i = 0; i < x.Length; i++)
                {
                    if (x[i] < 0) continue; var p = C.P(x[i]);
                    float px = (100 - sl[i].y) * .48f + 1, py = sl[i].x; if (sd == 1) { px = 100 - px; py = 100 - py; }
                    var pp = U.E(pitch, "pp"); pp.style.left = Length.Percent(px); pp.style.top = Length.Percent(py * .86f + 7); pp.AddToClassList("pp-s");
                    var shirt = U.E(pp, "pp-shirt"); shirt.style.width = shirt.style.height = 64; shirt.style.borderTopLeftRadius = shirt.style.borderTopRightRadius = shirt.style.borderBottomLeftRadius = shirt.style.borderBottomRightRadius = 32;
                    shirt.style.backgroundColor = Gfx.Hex(sl[i].role == "GK" ? "#F5C542" : t.color); U.L(shirt, p.num > 0 ? p.num.ToString() : "", "pp-num").style.fontSize = 24;
                    var o = U.LB(pp, p.ovr.ToString(), "pp-ovr"); o.style.right = 22;
                    var nmL = U.L(pp, LastName(p.name), "pp-name"); nmL.style.fontSize = 19; nmL.style.maxWidth = 150;
                    var fb = U.E(pp, "bar"); fb.style.width = 70; fb.style.height = 6; fb.style.marginTop = 4; var ff = U.E(fb, "bar-fill"); ff.style.width = Length.Percent(p.fit); ff.style.backgroundColor = Gfx.Hex(p.fit > 75 ? "#7CE0B5" : p.fit > 55 ? "#F5C542" : "#FF8A80");
                }
            }
            // события
            var ec = U.E(body, "card card-tight"); var eh = U.E(ec, "card-head"); U.L(eh, "События матча", "h3");
            feed = U.E(ec);
            foreach (var e in m.ev.Where(Important)) AddFeed(e, false);
            // запасные
            var bc = U.E(body, "card"); U.LB(bc, "Скамейка", "t-sm gap-s");
            var bw = U.E(bc, "row"); bw.style.flexWrap = Wrap.Wrap;
            foreach (var id in m.bench[mySide])
            {
                var p = C.P(id); var bp = U.E(bw, "bench-p"); U.Avatar(bp, p, C.My.color).style.marginRight = 0;
                U.PosBadge(bp, p.pos).style.marginTop = 6; var n = U.L(bp, LastName(p.name), "t-xs ell"); n.style.maxWidth = 160;
            }
            U.Space(body, 30);
            RefreshMy();
        }

        static string LastName(string n) { var p = n.Split(' '); return p[p.Length - 1]; }
        static bool Important(MatchEvent e) => e.type == Ev.Goal || e.type == Ev.Yellow || e.type == Ev.Red || e.type == Ev.Sub || e.type == Ev.Injury || e.type == Ev.PenMiss || e.type == Ev.Shootout || e.type == Ev.Half || e.type == Ev.Full;

        void RefreshMy()
        {
            if (myScore == null) return;
            myScore.text = m.psH >= 0 ? $"{m.hg} - {m.ag}\n({m.psH}:{m.psA})" : $"{m.hg} - {m.ag}";
            int ph = m.Poss; possL.text = $"Владение {ph}% — {100 - ph}% · удары {m.shots[0]}–{m.shots[1]} · в створ {m.sot[0]}–{m.sot[1]}";
            possH.style.width = Length.Percent(ph);
        }

        void AddFeed(MatchEvent e, bool anim)
        {
            if (feed == null) return;
            var it = new VisualElement(); it.AddToClassList("li"); it.style.minHeight = 72; it.style.paddingTop = it.style.paddingBottom = 10;
            feed.Insert(0, it);
            U.LB(it, e.min + "'", "ev-min");
            var ico = U.E(it, "ev-ico"); string col = e.type == Ev.Goal ? "#1F8A7A" : e.type == Ev.Yellow ? "#F5C542" : e.type == Ev.Red || e.type == Ev.Injury ? "#D9534F" : e.type == Ev.Sub ? "#4A8FD6" : "#A0ABB0";
            ico.style.backgroundColor = Gfx.Hex(col); bool round = e.type == Ev.Goal || e.type == Ev.Sub;
            ico.style.width = round ? 28 : 22; ico.style.height = round ? 28 : 32; ico.style.borderTopLeftRadius = ico.style.borderTopRightRadius = ico.style.borderBottomLeftRadius = ico.style.borderBottomRightRadius = round ? 14 : 4;
            string team = e.side >= 0 ? C.T(m.Team(e.side)).name + ": " : "";
            var tx = U.L(it, (e.type == Ev.Goal ? "ГОЛ! " : "") + team + e.text, "ev-txt");
            if (e.big) U.SetFont(tx, U.Bold);
            if (e.type == Ev.Goal && e.side == mySide) it.style.backgroundColor = Gfx.Hex("#E6F4F1");
        }

        // ---------- ход матча ----------
        public override void OnShow() { timer = Root.schedule.Execute(Tick).Every(40); }
        public override void OnHide() { timer?.Pause(); App.I.Sfx.Ambience(false); }

        void Tick()
        {
            if (!started || paused || holding || finished) return;
            acc += 40; float per = 330f / speed;
            if (acc < per) return; acc = 0;
            m.SimMinute(false);
            foreach (var (f, mm) in all) if (mm != m) { if (!mm.done) mm.SimMinute(true); CheckOther(mm); }
            Step();
        }

        void CheckOther(Match mm)
        {
            int n = mm.ev.Count(e => e.type == Ev.Goal);
            if (n != seen[mm]) { seen[mm] = n; if (rows.TryGetValue(mm, out var r)) { r.box.AddToClassList("flash"); var b = r.box; App.I.Later(() => b.RemoveFromClassList("flash"), 2500); } }
            UpdateRow(mm);
        }

        void Step()
        {
            minFill.style.width = Length.Percent(Mathf.Max(10, Mathf.Min(100, m.min / 90f * 100)));
            minLabel.text = m.done ? "Конец" : m.min + "'";
            RefreshMy(); UpdateRow(m);
            AddEvents();
        }

        void AddEvents()
        {
            while (shown < m.ev.Count)
            {
                var e = m.ev[shown++];
                if (Important(e)) AddFeed(e, true);
                if (e.type == Ev.Goal) Goal(e);
                else if (e.type == Ev.Half) { App.I.Sfx.Whistle(); holding = true; App.I.Later(() => TacticSheet(true), 500); }
                else if (e.type == Ev.Full) End();
                else if (e.type == Ev.Red || e.type == Ev.Penalty) { App.I.Sfx.Whistle(); Sfx.Vibrate(); }
                else if (e.type == Ev.Save && e.side == mySide) App.I.Sfx.Crowd();
            }
        }

        void Goal(MatchEvent e)
        {
            holding = true; if (e.side == mySide) App.I.Sfx.GoalFor(); else App.I.Sfx.GoalAgainst();
            goalOv.Clear();
            var box = U.E(goalOv, "goal-box");
            var t = C.T(m.Team(e.side));
            box.style.borderBottomColor = Gfx.Hex(e.side == mySide ? "#1F8A7A" : "#D9534F");
            U.Crest(box, t, 84);
            U.LB(box, "ГОЛ", "goal-word");
            var info = U.E(box, "grow"); U.LB(info, $"{C.P(e.pid).name}, {e.min}'", "goal-who"); U.L(info, $"{t.name} · {m.hg}:{m.ag}" + (e.aid >= 0 ? $" · передача {C.P(e.aid).name}" : ""), "t-sm wrap");
            goalOv.schedule.Execute(() => goalOv.AddToClassList("show")).StartingIn(20);
            int hold = speed >= 4 ? 900 : 1700;
            App.I.Later(() => goalOv.RemoveFromClassList("show"), hold);
            App.I.Later(() => holding = false, hold + 150);
        }

        bool sheetHalf, resumePaused;

        void TacticSheet(bool half)
        {
            if (!App.I.CloseModal()) { resumePaused = paused; sheetHalf = half; }
            paused = true; if (bigLabel != null && started) bigLabel.text = "Продолжить";
            var t = C.My;
            App.I.Modal(s =>
            {
                U.L(s, sheetHalf ? $"Перерыв · {m.hg}:{m.ag}" : $"Тактика и замены · {m.min}'", "h2 gap-s");
                if (sheetHalf) U.L(s, $"Владение {m.Poss}% — {100 - m.Poss}% · удары {m.shots[0]} — {m.shots[1]} · в створ {m.sot[0]} — {m.sot[1]}", "t-sm wrap gap-s");
                var tc = U.E(s, "chips"); var chips = new List<VisualElement>();
                foreach (var tn in Ref.TacticNames)
                {
                    var tt = tn; VisualElement ch = null;
                    ch = U.Chip(tc, tn, tn == m.tac[mySide], () => { m.tac[mySide] = tt; t.tactic = tt; foreach (var x in chips) x.RemoveFromClassList("on"); ch.AddToClassList("on"); });
                    chips.Add(ch);
                }
                int left = 5 - m.subs[mySide];
                U.L(s, left > 0 ? $"Нажмите на игрока, чтобы заменить его или поменять позицию. Замен осталось: {left}" : "Замены закончились — можно только менять игроков местами", "t-sm wrap gap-s").style.marginTop = 6;
                var sc = U.Scroll(s); sc.style.height = 860; sc.style.flexGrow = 0;
                var list = sc.contentContainer;
                for (int i = 0; i < m.x[mySide].Length; i++)
                {
                    int slot = i, id = m.x[mySide][i]; string role = m.s[mySide][i].role;
                    var row = U.E(list, "card row"); row.style.paddingTop = row.style.paddingBottom = 16; row.style.marginBottom = 12;
                    U.PosBadge(row, role);
                    var info = U.E(row, "grow"); info.style.marginLeft = 20;
                    if (id < 0) { U.L(info, "Удалён — место пустое", "red"); continue; }
                    var p = C.P(id); string warn = p.pos != role ? " · не своя позиция" : "";
                    U.LB(info, p.name, "ell"); var sub = U.L(info, $"OVR {p.ovr}{warn}" + (m.yc.ContainsKey(id) ? " · жёлтая" : ""), "t-xs");
                    if (warn != "") sub.style.color = Gfx.Hex("#E5AC2E");
                    var fb = U.E(row); fb.style.width = 140; U.Bar(fb, p.fit); U.L(fb, $"{Mathf.RoundToInt(p.fit)}%", "t-xs");
                    U.Tap(row, () => SubPick(slot));
                }
                U.Btn(s, sheetHalf ? "Второй тайм" : "Продолжить матч", () =>
                {
                    App.I.CloseModal(); bool h = sheetHalf; paused = resumePaused && !h; holding = false; sheetHalf = false;
                    if (bigLabel != null && started) bigLabel.text = paused ? "Продолжить" : "Пауза"; if (tacLabel != null) tacLabel.text = Short(m.tac[mySide]); if (view == "my") Render();
                    if (h) App.I.Sfx.Whistle();
                }, "btn-gold").style.marginTop = 14;
            });
        }

        void SubPick(int slot)
        {
            int outId = m.x[mySide][slot]; var outP = C.P(outId); string role = m.s[mySide][slot].role;
            App.I.Modal(s =>
            {
                U.L(s, $"{outP.name} · {Ref.PosRu(role)}", "h2 wrap gap-s");
                U.L(s, $"Свежесть {Mathf.RoundToInt(outP.fit)}% · OVR {outP.ovr}", "t-sm gap-s");
                var sc = U.Scroll(s); sc.style.height = 1000; sc.style.flexGrow = 0; var list = sc.contentContainer;
                if (m.subs[mySide] < 5)
                {
                    U.L(list, "Выпустить вместо него", "t-sm gold gap-s");
                    foreach (var bid in m.bench[mySide].OrderByDescending(x => m.Eff(C.P(x), role)).ToList())
                    {
                        var bp = C.P(bid); int b = bid;
                        var row = U.E(list, "card row"); row.style.paddingTop = row.style.paddingBottom = 16; row.style.marginBottom = 12;
                        U.PosBadge(row, bp.pos);
                        var info = U.E(row, "grow"); info.style.marginLeft = 20; U.LB(info, bp.name, "ell");
                        U.L(info, $"{bp.age} лет" + (bp.pos != role ? $" · сыграет не на своей позиции" : ""), "t-xs");
                        var fb = U.E(row); fb.style.width = 120; fb.style.marginRight = 14; U.Bar(fb, bp.fit); U.L(fb, $"{Mathf.RoundToInt(bp.fit)}%", "t-xs");
                        U.Ovr(row, bp.ovr, C.TeamRating(C.My));
                        U.Tap(row, () => { m.DoSub(mySide, slot, b); AddEvents(); if (view == "my") Render(); App.I.Toast($"{bp.name} выходит на поле"); TacticSheet(sheetHalf); });
                    }
                    if (m.bench[mySide].Count == 0) U.L(list, "На скамейке никого не осталось", "t-sm gap");
                }
                U.L(list, "Поменять местами с игроком на поле", "t-sm gold gap-s").style.marginTop = 10;
                for (int i = 0; i < m.x[mySide].Length; i++)
                {
                    if (i == slot || m.x[mySide][i] < 0) continue;
                    int other = i; var op = C.P(m.x[mySide][i]);
                    var row = U.E(list, "card row"); row.style.paddingTop = row.style.paddingBottom = 14; row.style.marginBottom = 12;
                    U.PosBadge(row, m.s[mySide][i].role);
                    var info = U.E(row, "grow"); info.style.marginLeft = 20; U.LB(info, op.name, "ell"); U.L(info, $"сейчас {Ref.PosRu(m.s[mySide][i].role)}, станет {Ref.PosRu(role)}", "t-xs");
                    U.Tap(row, () =>
                    {
                        var x = m.x[mySide]; int tmp = x[slot]; x[slot] = x[other]; x[other] = tmp;
                        App.I.Toast($"{op.name} и {outP.name} поменялись местами"); TacticSheet(sheetHalf);
                    });
                }
                U.Btn(s, "Назад", () => TacticSheet(sheetHalf), "btn-ghost").style.marginTop = 14;
            });
        }

        void End()
        {
            finished = true; App.I.Sfx.FinalWhistle(); App.I.Sfx.Ambience(false);
            foreach (var (f, mm) in all) if (mm != m) { mm.SimToEnd(true); UpdateRow(mm); }
            int w = m.Winner;
            if (w == C.S.my) App.I.Later(() => App.I.Sfx.Win(), 1200);
            else if (w < 0) App.I.Later(() => App.I.Sfx.Draw(), 1200);
            else App.I.Later(() => App.I.Sfx.Lose(), 1200);
            bigLabel.text = "Итоги матча"; Step();
        }

        void SkipToEnd()
        {
            if (finished) return;
            App.I.CloseModal(); started = true;
            m.SimToEnd(true);
            foreach (var (f, mm) in all) if (mm != m) mm.SimToEnd(true);
            while (shown < m.ev.Count) { var e = m.ev[shown++]; if (Important(e)) AddFeed(e, false); }
            foreach (var (f, mm) in all) UpdateRow(mm);
            End();
        }

        void Finish()
        {
            var res = C.FinishDay(m); App.I.Save();
            App.I.Show(new ResultScreen(res));
        }

        public override bool Back()
        {
            if (finished) { Finish(); return true; }
            if (!started) { C.Pre.Clear(); HubScreen.Tab = "overview"; App.I.Show(new HubScreen()); return true; }
            bool was = paused; paused = true;
            App.I.Modal(s =>
            {
                U.L(s, "Покинуть матч?", "h2 gap-s"); U.L(s, "Матч и весь тур будут доиграны автоматически.", "t-sm gap");
                U.Btn(s, "Доиграть автоматически", () => { App.I.CloseModal(); SkipToEnd(); }, "btn-gold");
                U.Btn(s, "Остаться", () => { App.I.CloseModal(); paused = was; });
            });
            return true;
        }
    }

    public class ResultScreen : Page
    {
        readonly RoundResult R; Career C => App.I.C;
        public ResultScreen(RoundResult r) { R = r; }

        public override void Build(VisualElement r)
        {
            var f = R.myFx; int my = C.S.my; bool home = f.h == my; int gf = home ? f.hg : f.ag, ga = home ? f.ag : f.hg;
            if (R.cup && f.ps != "") { if (f.w == my) gf++; else ga++; }   // для окраски итога
            string verdict = R.cup ? (f.w == my ? (R.trophy ? "Трофей!" : "Проходим дальше!") : "Вылет из кубка") : gf > ga ? "Победа!" : gf == ga ? "Ничья" : "Поражение";
            var sc = U.Scroll(r); var c = U.E(sc.contentContainer, "pad"); U.Space(c, 40);
            var hero = U.E(c, "card card-hero"); hero.style.backgroundImage = new StyleBackground(Gfx.Panel(gf > ga ? "#2E7D46" : gf == ga ? "#5A616C" : "#A3403A", .28f));
            var v = U.L(hero, verdict, "h1 mid"); v.style.color = Gfx.Hex(gf > ga ? "#5CB85C" : gf == ga ? "#FFFFFF" : "#E5534B");
            U.L(hero, R.comp ?? "", "t-sm mid gap wrap");
            if (R.trophy) { var cupI = U.E(hero, "trophy-ico"); cupI.style.width = 220; cupI.style.height = 256; cupI.style.backgroundImage = new StyleBackground(Gfx.Trophy()); U.FadeIn(cupI, 300); App.I.Later(() => App.I.Sfx.Trophy(), 300); }
            var sb = U.E(hero, "row");
            var a = U.E(sb, "sb-team"); U.Crest(a, C.T(f.h), 130); U.LB(a, C.T(f.h).name, "sb-name");
            U.L(sb, $"{f.hg}:{f.ag}", "sb-score");
            if (f.ps != "") U.L(hero, $"Серия пенальти {f.ps}", "t-big gold mid");
            var b = U.E(sb, "sb-team"); U.Crest(b, C.T(f.a), 130); U.LB(b, C.T(f.a).name, "sb-name");
            var m = R.myMatch;
            if (m != null)
            {
                var goals = m.ev.Where(e => e.type == Ev.Goal).ToList();
                if (goals.Count > 0)
                {
                    var gl = U.E(hero); gl.style.marginTop = 20;
                    foreach (var g in goals) { var row = U.E(gl, "row"); row.style.justifyContent = g.side == 0 ? Justify.FlexStart : Justify.FlexEnd; U.L(row, $"{g.min}'  {C.P(g.pid).name}", "t-sm"); }
                }
                var st = U.E(hero); st.style.marginTop = 26;
                Stat(st, m.Poss + "%", "Владение", (100 - m.Poss) + "%");
                Stat(st, m.shots[0].ToString(), "Удары", m.shots[1].ToString());
                Stat(st, m.sot[0].ToString(), "В створ", m.sot[1].ToString());
            }
            foreach (var n in R.notes) { var nc = U.E(c, "card"); nc.style.borderTopColor = nc.style.borderBottomColor = nc.style.borderLeftColor = nc.style.borderRightColor = Gfx.Hex("#F2C230"); U.LB(nc, n, "wrap gold"); }
            if (C.S.offers.Count > 0) U.L(c, $"Пришло предложение о покупке игрока — смотрите «Трансферы».", "t-sm gold wrap gap mid");
            if (R.income > 0) U.L(c, $"Доход за матч: {Career.Money(R.income)} · бюджет {Career.Money(C.S.budget)}", "t-sm green gap mid");

            // оценки игроков
            var mine = R.ratings.Where(kv => C.P(kv.Key).team == my).OrderByDescending(kv => kv.Value).ToList();
            if (mine.Count > 0)
            {
                var card = U.E(c, "card card-tight"); var h = U.E(card, "card-head"); U.L(h, "Оценки игроков", "h3");
                for (int i = 0; i < mine.Count; i++)
                {
                    var p = C.P(mine[i].Key); var row = U.E(card, "li" + (i == mine.Count - 1 ? " li-last" : "")); row.style.minHeight = 96; row.style.paddingTop = row.style.paddingBottom = 12;
                    U.PosBadge(row, p.pos); var nm = U.LB(row, p.name, "grow ell"); nm.style.marginLeft = 22;
                    if (i == 0) U.L(row, "лучший", "t-xs gold").style.marginRight = 18;
                    var rv = U.LC(row, mine[i].Value.ToString("0.0"), "h3"); rv.style.color = Gfx.Hex(mine[i].Value >= 7.5f ? "#3CC173" : mine[i].Value >= 6.5f ? "#FFFFFF" : "#EB5A50");
                }
            }
            // другие матчи тура
            var oc = U.E(c, "card card-tight"); var oh = U.E(oc, "card-head"); U.L(oh, R.cup ? "Другие матчи раунда" : "Другие матчи тура", "h3");
            foreach (var o in R.others)
            {
                var row = U.E(oc, "li"); row.style.minHeight = 90;
                U.L(row, C.T(o.h).name, "grow ell right").style.fontSize = 30;
                var s = U.LC(row, $"{o.hg}:{o.ag}", "h3 mid"); s.style.width = 170;
                if (o.ps != "") { s.text = $"{o.hg}:{o.ag}\nпен. {o.ps}"; s.style.fontSize = 30; }
                U.L(row, C.T(o.a).name, "grow ell").style.fontSize = 30;
            }
            U.Space(c, 30);
            var bottom = U.E(r, "bottom");
            U.Btn(bottom, C.S.seasonDone ? "Итоги сезона" : "Дальше", Next, "btn-gold").style.marginBottom = 0;
        }

        public override void OnShow() { App.I.GrantTrophyCoins(); }

        static void Stat(VisualElement p, string a, string n, string b)
        {
            var row = U.E(p, "stat-row"); U.LB(row, a, "stat-v"); U.L(row, n, "stat-n"); var r = U.LB(row, b, "stat-v right");
        }

        void Next() { if (C.S.seasonDone) App.I.Show(new SeasonScreen()); else { HubScreen.Tab = "overview"; App.I.Show(new HubScreen()); } }
        public override bool Back() { Next(); return true; }
    }

    public class SeasonScreen : Page
    {
        Career C => App.I.C;
        Career.SeasonSummary sum;

        public override void Build(VisualElement r)
        {
            // сначала показываем итоговую таблицу, а новый сезон начинаем по кнопке
            var st = C.Standings(); int pos = C.MyPos; var champ = C.T(st[0].id); bool won = champ.id == C.S.my;
            var sc = U.Scroll(r); var c = U.E(sc.contentContainer, "pad"); U.Space(c, 40);
            var hero = U.E(c, "card card-hero center"); hero.style.backgroundImage = new StyleBackground(Gfx.Panel(won ? "#D9A441" : "#3F7FEA", .18f));
            U.L(hero, $"Сезон {C.SeasonLabel()} завершён", "t-sm gold gap-s");
            if (won)
            {
                var cup = U.E(hero, "trophy-ico"); cup.style.backgroundImage = new StyleBackground(Gfx.Trophy());
                cup.AddToClassList("fade"); cup.schedule.Execute(() => cup.AddToClassList("in")).StartingIn(300);
                U.L(hero, "Чемпионы!", "h1 mid gold");
                App.I.Later(() => App.I.Sfx.Trophy(), 400);
            }
            else { U.Crest(hero, champ, 150); U.L(hero, $"Чемпион — {champ.name}", "h2 mid wrap"); }
            U.L(hero, $"Ваш клуб: {pos}-е место из {st.Count}", "t-big mid").style.marginTop = 16;
            var me = st.First(x => x.id == C.S.my);
            U.L(hero, $"{me.pts} очков · {me.w} побед · мячи {me.gf}:{me.ga}", "t-sm mid");

            var card = U.E(c, "card card-tight"); var h = U.E(card, "card-head"); U.L(h, "Итоговая таблица", "h3");
            for (int i = 0; i < st.Count; i++)
            {
                var rr = st[i]; var t = C.T(rr.id); var row = U.E(card, "li" + (rr.id == C.S.my ? " mine" : "")); row.style.minHeight = 90; row.style.paddingTop = row.style.paddingBottom = 10;
                var p = U.LB(row, (i + 1).ToString(), ""); p.style.width = 60; if (i == 0) p.style.color = Gfx.Hex("#F2C230");
                U.Crest(row, t, 48).style.marginRight = 16; U.L(row, t.name, "grow ell"); U.LB(row, rr.pts.ToString(), "num");
            }
            U.Space(c, 30);
            var bottom = U.E(r, "bottom");
            U.Btn(bottom, "Начать новый сезон", NewSeason, "btn-gold").style.marginBottom = 0;
        }

        void NewSeason()
        {
            if (sum != null) { App.I.Show(new AwardsScreen(sum)); return; }
            sum = C.EndSeason(); App.I.Save();
            App.I.Show(new AwardsScreen(sum));
        }

        public override bool Back() { return true; }
    }

    public class AwardsScreen : Page
    {
        readonly Career.SeasonSummary sum; Career C => App.I.C;
        public AwardsScreen(Career.SeasonSummary s) { sum = s; }

        public override void Build(VisualElement r)
        {
            var sc = U.Scroll(r); var c = U.E(sc.contentContainer, "pad"); U.Space(c, 40);
            U.L(c, "Награды сезона", "h1 gap-s");
            U.L(c, $"Призовые за {sum.myPos}-е место: {Career.Money(sum.prize)} · бюджет {Career.Money(C.S.budget)} · доверие {C.S.trust}%", "t-sm wrap gap");
            if (!string.IsNullOrEmpty(sum.moved)) { var mv = U.E(c, "card"); mv.style.borderTopColor = mv.style.borderBottomColor = mv.style.borderLeftColor = mv.style.borderRightColor = Gfx.Hex("#F2C230"); U.LB(mv, sum.moved, "gold wrap t-big"); }

            // Золотой мяч
            if (C.S.ballon.Count > 0)
            {
                var b0 = C.S.ballon[0];
                var hero = U.E(c, "card card-hero center"); hero.style.backgroundImage = new StyleBackground(Gfx.Panel("#D9A441", .16f));
                var ball = U.E(hero, "center"); ball.style.width = 170; ball.style.height = 170; ball.style.borderTopLeftRadius = ball.style.borderTopRightRadius = ball.style.borderBottomLeftRadius = ball.style.borderBottomRightRadius = 85;
                ball.style.backgroundImage = new StyleBackground(Gfx.Gradient("#FFE48A", "#9C6E08")); ball.AddToClassList("pop"); ball.schedule.Execute(() => ball.AddToClassList("in")).StartingIn(200);
                U.L(hero, "Золотой мяч", "t-sm gold").style.marginTop = 20;
                U.L(hero, b0.name, "h1 mid wrap"); U.L(hero, $"{b0.team} · {b0.goals} голов · оценка {b0.rating:0.00}", "t-sm mid");
                var card = U.E(c, "card card-tight"); var h = U.E(card, "card-head"); U.L(h, "Голосование: топ-10", "h3");
                for (int i = 0; i < C.S.ballon.Count; i++)
                {
                    var x = C.S.ballon[i]; bool mine = C.HasP(x.pid) && C.P(x.pid).team == C.S.my;
                    var row = U.E(card, "li" + (mine ? " mine" : "") + (i == C.S.ballon.Count - 1 ? " li-last" : "")); row.style.minHeight = 90;
                    var n = U.LB(row, (i + 1).ToString(), ""); n.style.width = 56; if (i == 0) n.style.color = Gfx.Hex("#F2C230");
                    var info = U.E(row, "grow"); U.LB(info, x.name, "ell"); U.L(info, x.team, "t-xs ell");
                    U.L(row, $"{x.goals} г. · {x.rating:0.00}", "t-sm");
                }
                App.I.Later(() => App.I.Sfx.Win(), 300);
            }
            // награды лиги
            if (C.S.awards.Count > 0)
            {
                var card = U.E(c, "card card-tight"); var h = U.E(card, "card-head"); U.L(h, "Награды лиги", "h3");
                for (int i = 0; i < C.S.awards.Count; i++)
                {
                    var a = C.S.awards[i]; bool mine = a.team == C.T(C.S.my).name;
                    var row = U.E(card, "li" + (mine ? " mine" : "") + (i == C.S.awards.Count - 1 ? " li-last" : ""));
                    var info = U.E(row, "grow"); U.L(info, a.title, "t-xs gold"); U.LB(info, a.name, "ell"); U.L(info, $"{a.team} · {a.detail}", "t-xs ell");
                }
            }
            if (sum.retired.Count > 0) U.L(c, "Завершили карьеру: " + string.Join(", ", sum.retired) + ". На их место пришли молодые игроки.", "t-sm wrap gap");
            U.L(c, "Все игроки стали на год старше: молодые прибавили, ветераны сдали.", "t-sm wrap gap");
            U.Space(c, 30);
            var bottom = U.E(r, "bottom");
            U.Btn(bottom, $"Начать сезон {C.SeasonLabel()}", () => { HubScreen.Tab = "overview"; App.I.Show(new HubScreen()); }, "btn-gold").style.marginBottom = 0;
        }

        public override void OnShow() { App.I.GrantTrophyCoins(); }
        public override bool Back() { HubScreen.Tab = "overview"; App.I.Show(new HubScreen()); return true; }
    }
}
