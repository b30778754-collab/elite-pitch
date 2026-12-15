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
        Label score, minute, possL, shotsL, sotL; VisualElement prog, feed, ctrl, goalOv; ScrollView feedScroll;
        int shown; float acc; bool paused, holding, finished; int speed = 1; int mySide;
        IVisualElementScheduledItem timer;
        readonly List<VisualElement> speedChips = new List<VisualElement>();
        Label pauseLabel;

        readonly NextMatch nm;
        public LiveScreen(Match match) { m = match; nm = App.I.C.MyNext; }

        public override void Build(VisualElement r)
        {
            mySide = m.hId == C.S.my ? 0 : 1;
            var top = U.E(r, "score-board"); top.style.backgroundColor = Gfx.Header(C.My.color);
            top.style.borderBottomWidth = 1; top.style.borderBottomColor = Gfx.Hex("#000000", .4f);
            var lr = U.E(top, "row"); lr.style.justifyContent = Justify.Center; lr.style.marginBottom = 10;
            U.E(lr, "live-dot"); minute = U.LB(lr, "0'", "sb-min");
            U.L(lr, $"   {nm?.comp}", "t-sm ell");
            var row = U.E(top, "row");
            var h = U.E(row, "sb-team"); U.Crest(h, C.T(m.hId), 140); U.LB(h, C.T(m.hId).name, "sb-name");
            score = U.L(row, "0:0", "sb-score");
            var a = U.E(row, "sb-team"); U.Crest(a, C.T(m.aId), 140); U.LB(a, C.T(m.aId).name, "sb-name");
            var pg = U.E(top, "prog"); prog = U.E(pg, "prog-fill"); prog.style.width = Length.Percent(0);
            var st = U.E(top, "row"); st.style.marginTop = 18; st.style.justifyContent = Justify.SpaceAround;
            possL = U.L(st, "Владение 50% — 50%", "t-sm"); shotsL = U.L(st, "Удары 0 — 0", "t-sm"); sotL = U.L(st, "В створ 0 — 0", "t-sm");

            feedScroll = U.Scroll(r); feed = U.E(feedScroll.contentContainer, "pad"); feed.style.paddingTop = 26; feed.style.paddingBottom = 30;

            var bottom = U.E(r, "bottom"); ctrl = U.E(bottom, "row");
            BuildControls();

            goalOv = U.E(r, "goal-ov"); goalOv.pickingMode = PickingMode.Ignore;
        }

        void BuildControls()
        {
            ctrl.Clear(); speedChips.Clear();
            if (finished)
            {
                var b = U.Btn(ctrl, "Итоги матча", Finish, "btn-gold grow"); b.style.marginBottom = 0; return;
            }
            var chips = U.E(ctrl, "row");
            foreach (var sp in new[] { 1, 2, 4 })
            {
                int v = sp; var ch = U.Chip(chips, "x" + sp, sp == speed, () => SetSpeed(v)); ch.style.marginBottom = 0; ch.style.height = 100; speedChips.Add(ch);
            }
            var tac = U.Btn(ctrl, "Состав", () => TacticSheet(false), "btn-sm grow"); tac.style.marginRight = 14; tac.style.height = 100;
            var pb = U.Btn(ctrl, "Пауза", TogglePause, "btn-sm"); pb.style.height = 100; pauseLabel = pb.Q<Label>();
            var end = U.Btn(ctrl, "»", SkipToEnd, "btn-sm"); end.style.height = 100; end.style.marginLeft = 14;
        }

        void SetSpeed(int v)
        {
            speed = v; int i = 0;
            foreach (var sp in new[] { 1, 2, 4 }) speedChips[i++].EnableInClassList("on", sp == v);
        }

        void TogglePause() { paused = !paused; if (pauseLabel != null) pauseLabel.text = paused ? "Играть" : "Пауза"; }

        public override void OnShow()
        {
            App.I.Sfx.Whistle(); App.I.Sfx.Ambience(true);
            timer = Root.schedule.Execute(Tick).Every(40);
            AddEvents();
        }

        public override void OnHide() { timer?.Pause(); App.I.Sfx.Ambience(false); }

        void Tick()
        {
            if (paused || holding || finished) return;
            acc += 40; float per = 330f / speed;
            if (acc < per) return; acc = 0;
            m.SimMinute(false);
            Refresh();
            AddEvents();
        }

        void Refresh()
        {
            score.text = m.psH >= 0 ? $"{m.hg}:{m.ag}" : $"{m.hg}:{m.ag}";
            if (m.psH >= 0) minute.text = $"Пенальти {m.psH}:{m.psA}";
            if (m.psH < 0) minute.text = m.done ? "Матч окончен" : $"{m.min}'";
            prog.style.width = Length.Percent(Mathf.Min(100, m.min / 90f * 100));
            int ph = m.Poss; possL.text = $"Владение {ph}% — {100 - ph}%";
            shotsL.text = $"Удары {m.shots[0]} — {m.shots[1]}"; sotL.text = $"В створ {m.sot[0]} — {m.sot[1]}";
        }

        void AddEvents()
        {
            while (shown < m.ev.Count)
            {
                var e = m.ev[shown++];
                if (e.type == Ev.Miss && speed >= 4) continue;
                AddFeed(e);
                if (e.type == Ev.Goal) { Goal(e); }
                else if (e.type == Ev.Half) { App.I.Sfx.Whistle(); holding = true; App.I.Later(() => TacticSheet(true), 500); }
                else if (e.type == Ev.Full) { End(); }
                else if (e.type == Ev.Red || e.type == Ev.Penalty) { App.I.Sfx.Whistle(); Sfx.Vibrate(); }
                else if (e.type == Ev.Save && e.side == mySide) { App.I.Sfx.Crowd(); }
            }
        }

        void AddFeed(MatchEvent e)
        {
            var it = new VisualElement(); it.AddToClassList("ev"); if (e.big) it.AddToClassList("big");
            feed.Insert(0, it);
            var mn = U.L(it, e.min > 0 ? e.min + "'" : "", "ev-min");
            string tag = null, col = null;
            switch (e.type)
            {
                case Ev.Goal: tag = "ГОЛ"; col = "#2FA864"; break;
                case Ev.Yellow: tag = "ЖК"; col = "#E5AC2E"; break;
                case Ev.Red: tag = "КК"; col = "#D8473E"; break;
                case Ev.Sub: tag = "ЗАМ"; col = "#3C7DD8"; break;
                case Ev.Injury: tag = "ТРВ"; col = "#D8473E"; break;
                case Ev.Penalty: tag = "ПЕН"; col = "#E5AC2E"; break;
                case Ev.PenMiss: tag = "МИМО"; col = "#4A5C52"; break;
                case Ev.Save: tag = "СЕЙВ"; col = "#4A5C52"; break;
                case Ev.Shootout: tag = "ПЕН"; col = "#F2C230"; break;
                case Ev.Kickoff: tag = "СТАРТ"; col = "#1E6A42"; break;
                case Ev.Half: tag = "ТАЙМ"; col = "#1E6A42"; break;
                case Ev.Full: tag = "ФИНАЛ"; col = "#1E6A42"; break;
            }
            if (tag != null) { var tg = U.E(it, "ev-tag"); tg.style.backgroundColor = Gfx.Hex(col); U.L(tg, tag, "ev-tag-l"); }
            string team = e.side >= 0 ? C.T(m.Team(e.side)).name + ": " : "";
            var tx = U.L(it, (e.type == Ev.Goal ? "ГОЛ! " : "") + (e.type == Ev.Goal || e.type == Ev.Sub ? team : "") + e.text, "ev-txt");
            if (e.big) U.SetFont(tx, U.Bold);
            if (e.type == Ev.Goal && e.side == mySide) it.style.borderLeftColor = it.style.borderRightColor = it.style.borderTopColor = it.style.borderBottomColor = Gfx.Hex("#F2C230");
            it.schedule.Execute(() => it.AddToClassList("in")).StartingIn(20);
            while (feed.childCount > 60) feed.RemoveAt(feed.childCount - 1);
            feedScroll.scrollOffset = Vector2.zero;
        }

        void Goal(MatchEvent e)
        {
            holding = true; if (e.side == mySide) App.I.Sfx.GoalFor(); else App.I.Sfx.GoalAgainst();
            goalOv.Clear();
            var box = U.E(goalOv, "goal-box");
            var t = C.T(m.Team(e.side));
            box.style.borderBottomColor = Gfx.Hex(e.side == mySide ? "#5CB85C" : "#E5534B");
            U.Crest(box, t, 84);
            U.LB(box, "ГОЛ", "goal-word");
            var info = U.E(box, "grow"); U.LB(info, $"{C.P(e.pid).name}, {e.min}'", "goal-who"); U.L(info, $"{t.name} · {m.hg}:{m.ag}" + (e.aid >= 0 ? $" · передача {C.P(e.aid).name}" : ""), "t-sm wrap");
            goalOv.schedule.Execute(() => goalOv.AddToClassList("show")).StartingIn(20);
            int hold = speed >= 4 ? 900 : 1700;
            App.I.Later(() => { goalOv.RemoveFromClassList("show"); }, hold);
            App.I.Later(() => { holding = false; }, hold + 150);
        }

        bool sheetHalf, resumePaused;

        void TacticSheet(bool half)
        {
            if (!App.I.CloseModal()) { resumePaused = paused; sheetHalf = half; }
            paused = true; if (pauseLabel != null) pauseLabel.text = "Играть";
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
                    if (pauseLabel != null) pauseLabel.text = paused ? "Играть" : "Пауза";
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
                        U.Tap(row, () => { m.DoSub(mySide, slot, b); AddEvents(); App.I.Toast($"{bp.name} выходит на поле"); TacticSheet(sheetHalf); });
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
            int w = m.Winner;
            if (w == C.S.my) App.I.Later(() => App.I.Sfx.Win(), 1200);
            else if (w < 0) App.I.Later(() => App.I.Sfx.Draw(), 1200);
            else App.I.Later(() => App.I.Sfx.Lose(), 1200);
            Refresh(); BuildControls();
        }

        void SkipToEnd()
        {
            App.I.CloseModal();
            m.SimToEnd(true); Refresh();
            // в ленте оставляем только важное
            while (shown < m.ev.Count) { var e = m.ev[shown++]; if (e.type == Ev.Goal || e.type == Ev.Red || e.type == Ev.Full || e.type == Ev.Penalty || e.type == Ev.Injury) AddFeed(e); }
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
            bool was = paused; paused = true;
            App.I.Modal(s =>
            {
                U.L(s, "Покинуть матч?", "h2 gap-s"); U.L(s, "Матч будет доигран автоматически.", "t-sm gap");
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
