// Elite Pitch — еврокубки (ЛЧ, ЛЕ), Азиатская лига чемпионов, Клубный чемпионат мира, награды и Золотой мяч
using System;
using System.Collections.Generic;
using System.Linq;

namespace ElitePitch.Core
{
    public partial class Career
    {
        static readonly HashSet<string> AfcLeagues = new HashSet<string> { "jl", "kl", "csl", "uzb", "kg", "tjk" };
        static readonly HashSet<string> NoUefa = new HashSet<string> { "rpl", "fnl" };
        static readonly string[] KoNames = { "стыковые матчи", "1/8 финала", "1/4 финала", "1/2 финала", "финал" };
        static readonly string[] CwcKo = { "1/8 финала", "1/4 финала", "1/2 финала", "финал" };
        public static readonly float[] CwcPr = { 15, 1.8f, .9f, 0, 6.5f, 11.5f, 18, 26, 35 };

        public string Conf(Team t) => t.Guest ? t.conf : AfcLeagues.Contains(t.league) ? "afc" : NoUefa.Contains(t.league) ? "none" : "uefa";
        public ContState Cont(string id) => S.conts.FirstOrDefault(c => c.id == id);

        // ---------- порядок команд прошлого сезона (для отбора) ----------
        List<int> LastOrder(string lid)
        {
            var o = S.lastOrder.FirstOrDefault(x => x.lid == lid);
            var teams = L(lid).teams;
            if (o != null) return o.order.Where(teams.Contains).Concat(teams.Where(t => !o.order.Contains(t)).OrderByDescending(t => TeamRating(T(t)))).ToList();
            return teams.OrderByDescending(t => TeamRating(T(t)) + Rng.Range(-1.5f, 1.5f)).ToList();
        }

        void SaveOrders()
        {
            S.lastOrder = S.leagues.Select(l => new LgOrder { lid = l.id, order = Standings(l.id).Select(r => r.id).ToList() }).ToList();
        }

        // ---------- создание турниров на сезон ----------
        void InitConts(List<(int pos, Day d)> cupAt, int R)
        {
            S.conts = new List<ContState>();
            var used = new HashSet<int>(); var orders = new Dictionary<string, List<int>>();
            foreach (var def in S.contDefs)
            {
                var cs = new ContState { id = def.id, name = def.name, shortName = def.shortName, c1 = def.c1, c2 = def.c2, pr = def.pr, mode = "lp", md = def.id == "ucl" ? 8 : 6 };
                foreach (var q in def.q)
                {
                    if (!S.leagues.Any(l => l.id == q.lg)) continue;
                    if (!orders.TryGetValue(q.lg, out var ord)) { ord = LastOrder(q.lg); orders[q.lg] = ord; }
                    foreach (var p in q.pos) if (p - 1 < ord.Count && !used.Contains(ord[p - 1])) { cs.teams.Add(ord[p - 1]); used.Add(ord[p - 1]); }
                }
                if (cs.teams.Count % 2 == 1) cs.teams.RemoveAt(cs.teams.Count - 1);
                if (cs.teams.Count < 8) continue;
                cs.table = cs.teams.Select(t => new Row { id = t }).ToList();
                cs.lp = SwissRounds(cs.teams, cs.md);
                S.conts.Add(cs);
                if (cs.Has(S.my))
                {
                    S.budget = (float)Math.Round(S.budget + cs.pr[0], 2);
                    News($"«{My.name}» сыграет в турнире «{cs.name}». Бонус за участие {Money(cs.pr[0])}");
                }
                float[] fr = new float[cs.md + 5];
                for (int k = 0; k < cs.md; k++) fr[k] = .08f + (.52f - .08f) * k / Math.Max(1, cs.md - 1);
                fr[cs.md] = .58f; fr[cs.md + 1] = .665f; fr[cs.md + 2] = .765f; fr[cs.md + 3] = .855f; fr[cs.md + 4] = .95f;
                for (int k = 0; k < fr.Length; k++)
                {
                    int pos = Math.Max(1, Math.Min(R - 1, (int)Math.Round(fr[k] * R)));
                    cupAt.Add((pos, new Day { t = "E", i = k, cup = cs.id }));
                }
            }
        }

        /// Пары для общего этапа: каждый тур все играют, соперники не повторяются, по возможности из разных лиг
        List<CupRound> SwissRounds(List<int> teams, int md)
        {
            var met = new HashSet<long>(); var rounds = new List<CupRound>(); var homeCnt = teams.ToDictionary(t => t, t => 0);
            for (int r = 0; r < md; r++)
            {
                CupRound best = null;
                for (int attempt = 0; attempt < 40 && best == null; attempt++)
                {
                    var pool = teams.ToList(); Rng.Shuffle(pool); var rd = new CupRound { name = $"{r + 1}-й тур" }; bool ok = true;
                    while (pool.Count > 1)
                    {
                        int a = pool[0]; pool.RemoveAt(0);
                        int idx = pool.FindIndex(b => !met.Contains(Key(a, b)) && (attempt > 25 || T(b).league != T(a).league));
                        if (idx < 0) idx = pool.FindIndex(b => !met.Contains(Key(a, b)));
                        if (idx < 0) { if (attempt < 39) { ok = false; break; } idx = 0; }
                        int bb = pool[idx]; pool.RemoveAt(idx);
                        bool aHome = homeCnt[a] <= homeCnt[bb];
                        rd.fx.Add(aHome ? new Fixture { h = a, a = bb } : new Fixture { h = bb, a = a });
                    }
                    if (ok) best = rd;
                }
                foreach (var f in best.fx) { met.Add(Key(f.h, f.a)); homeCnt[f.h]++; }
                rounds.Add(best);
            }
            return rounds;
        }
        static long Key(int a, int b) => a < b ? ((long)a << 20) | (uint)b : ((long)b << 20) | (uint)a;

        // ---------- Клубный чемпионат мира (лето 2029, 2033, …) ----------
        public int SummerYear => 2025 + S.season + 1;
        public bool CwcYear => SummerYear >= 2029 && (SummerYear - 2029) % 4 == 0;

        void InitCwcDays()
        {
            if (!CwcYear) return;
            for (int k = 0; k < 3 + CwcKo.Length; k++) S.days.Add(new Day { t = "W", i = k, cup = "cwc" });
        }

        void StartCwc()
        {
            if (Cont("cwc") != null) return;
            var picked = new List<int>();
            void Take(IEnumerable<int> ids, int n) { foreach (var id in ids) { if (n <= 0) break; if (!picked.Contains(id)) { picked.Add(id); n--; } } }
            int season0 = S.season - 3;
            var wins = S.contWins.Where(w => w.season >= season0).OrderByDescending(w => w.id == "ucl").ThenByDescending(w => w.season).ToList();
            var uefaPool = S.teams.Where(t => Conf(t) == "uefa" && S.leagues.Any(l => l.id == t.league && l.tier == 1)).OrderByDescending(t => TeamRating(t)).Select(t => t.id);
            Take(wins.Where(w => w.id != "acl" && Conf(T(w.team)) == "uefa").Select(w => w.team), 6);
            Take(uefaPool, 13 - picked.Count(p => Conf(T(p)) == "uefa"));
            var afcPool = S.teams.Where(t => Conf(t) == "afc").OrderByDescending(t => TeamRating(t)).Select(t => t.id);
            Take(wins.Where(w => w.id == "acl").Select(w => w.team), 2);
            Take(afcPool, 4 - picked.Count(p => Conf(T(p)) == "afc"));
            foreach (var (conf, n) in new[] { ("sa", 6), ("af", 4), ("nc", 4), ("oc", 1) })
                Take(S.teams.Where(t => t.Guest && t.conf == conf).OrderByDescending(t => TeamRating(t)).Select(t => t.id), n);
            Take(S.teams.Where(t => !t.Guest).OrderByDescending(t => TeamRating(t)).Select(t => t.id), 32 - picked.Count);
            var cs = new ContState { id = "cwc", name = "Клубный чемпионат мира", shortName = "КЧМ", c1 = "#B8860B", c2 = "#0B1D14", pr = CwcPr, mode = "grp", md = 3, year = SummerYear, teams = picked.Take(32).ToList() };
            // жеребьёвка групп: 4 корзины по рейтингу, в группе — разные конфедерации по возможности
            var pots = cs.teams.OrderByDescending(t => TeamRating(T(t))).ToList();
            for (int g = 0; g < 8; g++) cs.groups.Add(new Group { name = "Группа " + (char)('A' + g) });
            for (int pot = 0; pot < 4; pot++)
            {
                var potTeams = pots.Skip(pot * 8).Take(8).ToList(); Rng.Shuffle(potTeams);
                foreach (var t in potTeams)
                {
                    var g = cs.groups.Where(x => x.teams.Count == pot).OrderBy(x => x.teams.Count(y => Conf(T(y)) == Conf(T(t)))).ThenBy(x => Rng.F()).First();
                    g.teams.Add(t);
                }
            }
            foreach (var g in cs.groups) g.table = g.teams.Select(t => new Row { id = t }).ToList();
            int[][] plan = { new[] { 0, 1, 2, 3 }, new[] { 0, 2, 1, 3 }, new[] { 3, 0, 1, 2 } };
            for (int r = 0; r < 3; r++)
            {
                var rd = new CupRound { name = $"{r + 1}-й тур" };
                foreach (var g in cs.groups) { var p = plan[r]; rd.fx.Add(new Fixture { h = g.teams[p[0]], a = g.teams[p[1]] }); rd.fx.Add(new Fixture { h = g.teams[p[2]], a = g.teams[p[3]] }); }
                cs.lp.Add(rd);
            }
            S.conts.Add(cs);
            News($"Стартует {cs.name} {cs.year}: 32 клуба со всех континентов");
            if (cs.Has(S.my)) { S.budget = (float)Math.Round(S.budget + (Conf(My) == "afc" ? 9 : cs.pr[0]), 2); News($"«{My.name}» участвует в Клубном чемпионате мира!"); }
        }

        // ---------- ближайший матч в турнире ----------
        NextMatch NextCont(int di, Day d)
        {
            if (d.t == "W" && Cont("cwc") == null) StartCwc();
            var cs = Cont(d.t == "W" ? "cwc" : d.cup); if (cs == null || !cs.Has(S.my)) return null;
            Fixture f = null; string stage;
            if (d.i < cs.md) { if (d.i >= cs.lp.Count) return null; f = cs.lp[d.i].fx.FirstOrDefault(x => x.h == S.my || x.a == S.my); stage = cs.mode == "grp" ? $"группа, {d.i + 1}-й тур" : $"общий этап, {d.i + 1}-й тур"; }
            else { var kr = cs.KoCur; if (kr == null || cs.ko.Count - 1 != d.i - cs.md) return null; f = kr.fx.FirstOrDefault(x => x.h == S.my || x.a == S.my); stage = kr.name; }
            if (f == null) return null;
            return new NextMatch { f = f, comp = $"{cs.name}, {stage}", compShort = $"{cs.shortName}, {stage}", cup = d.i >= cs.md, c1 = cs.c1, date = DayDate(di) };
        }

        // ---------- сыграть день турнира ----------
        void ProcessCont(Day d, Match mine, RoundResult res)
        {
            if (d.t == "W" && Cont("cwc") == null) StartCwc();
            var cs = Cont(d.t == "W" ? "cwc" : d.cup); if (cs == null || cs.winner >= 0) return;
            bool ko = d.i >= cs.md; CupRound rd;
            if (!ko) { if (d.i >= cs.lp.Count) return; rd = cs.lp[d.i]; }
            else { rd = cs.KoCur; if (rd == null || cs.ko.Count - 1 != d.i - cs.md) return; }
            res.cup = ko; res.comp = $"{cs.name}, {rd.name}"; res.compShort = $"{cs.shortName}, {rd.name}";
            foreach (var f in rd.fx)
            {
                bool my = f.h == S.my || f.a == S.my;
                var m = my && mine != null ? mine : new Match(this, f.h, f.a);
                m.ko = ko;
                var R = Record(m, f);
                if (!ko)
                {
                    var table = cs.mode == "grp" ? cs.groups.First(g => g.teams.Contains(f.h)).table : cs.table;
                    ApplyRows(table, f);
                }
                if (my)
                {
                    res.myFx = f; res.myMatch = m; res.ratings = R; f.scorers = Scorers(m);
                    int gf = f.h == S.my ? f.hg : f.ag, ga = f.h == S.my ? f.ag : f.hg;
                    if (!ko) { float pz = gf > ga ? cs.pr[1] : gf == ga ? cs.pr[2] : 0; S.budget = (float)Math.Round(S.budget + pz, 2); }
                    AfterMyMatch(res, true);
                    if (ko && f.w != S.my) { res.notes.Add($"Вылет из турнира «{cs.name}»"); News($"«{My.name}» выбывает из турнира «{cs.name}» ({rd.name})"); }
                }
                else res.others.Add(f);
            }
            rd.done = true;
            if (!ko && d.i == cs.md - 1) DrawContKo(cs, res);
            else if (ko)
            {
                var winners = rd.fx.Select(f => f.w).ToList();
                if (winners.Count == 1) FinishCont(cs, winners[0], res);
                else DrawNextKo(cs, winners, res);
            }
        }

        static void ApplyRows(List<Row> table, Fixture f)
        {
            var H = table.FirstOrDefault(r => r.id == f.h); var A = table.FirstOrDefault(r => r.id == f.a); if (H == null || A == null) return;
            H.p++; A.p++; H.gf += f.hg; H.ga += f.ag; A.gf += f.ag; A.ga += f.hg;
            if (f.hg > f.ag) { H.w++; H.pts += 3; A.l++; H.form += "W"; A.form += "L"; }
            else if (f.hg < f.ag) { A.w++; A.pts += 3; H.l++; H.form += "L"; A.form += "W"; }
            else { H.d++; A.d++; H.pts++; A.pts++; H.form += "D"; A.form += "D"; }
        }

        public List<Row> Sorted(List<Row> t) => t.OrderByDescending(r => r.pts).ThenByDescending(r => r.Gd).ThenByDescending(r => r.gf).ThenBy(r => T(r.id).name).ToList();

        void DrawContKo(ContState cs, RoundResult res)
        {
            if (cs.mode == "grp")
            {
                var w = cs.groups.Select(g => Sorted(g.table)).ToList();
                var rd = new CupRound { name = CwcKo[0] };
                for (int g = 0; g < 8; g += 2) { rd.fx.Add(new Fixture { h = w[g][0].id, a = w[g + 1][1].id }); rd.fx.Add(new Fixture { h = w[g + 1][0].id, a = w[g][1].id }); }
                cs.ko.Add(rd); KoNote(cs, rd, res, cs.groups.Any(g => Sorted(g.table).Take(2).Any(r => r.id == S.my)), cs.groups.Any(g => g.teams.Contains(S.my)));
                return;
            }
            var st = Sorted(cs.table);
            var po = new CupRound { name = KoNames[0] };
            var mid = st.Skip(8).Take(16).ToList();
            for (int i = 0; i < mid.Count / 2; i++) po.fx.Add(new Fixture { h = mid[i].id, a = mid[mid.Count - 1 - i].id });
            cs.ko.Add(po);
            int myPos = st.FindIndex(r => r.id == S.my);
            if (myPos >= 0)
            {
                if (myPos < 8) { res.notes.Add($"{cs.name}: {myPos + 1}-е место — сразу в 1/8 финала!"); S.budget += cs.pr[4]; }
                else if (myPos < 24) { res.notes.Add($"{cs.name}: {myPos + 1}-е место — играем стыковые матчи"); S.budget += cs.pr[3]; }
                else { res.notes.Add($"{cs.name}: {myPos + 1}-е место — турнир для нас окончен"); News($"«{My.name}» не прошёл общий этап турнира «{cs.name}»"); }
            }
        }

        void KoNote(ContState cs, CupRound rd, RoundResult res, bool through, bool wasIn)
        {
            if (!wasIn) return;
            if (through) { res.notes.Add($"{cs.name}: выход в {rd.name}!"); S.budget += cs.pr[4]; }
            else { res.notes.Add($"{cs.name}: не вышли из группы"); News($"«{My.name}» не вышел из группы турнира «{cs.name}»"); }
        }

        void DrawNextKo(ContState cs, List<int> winners, RoundResult res)
        {
            int stage = cs.ko.Count;   // номер следующей стадии
            string name; List<int> teams;
            if (cs.mode == "lp" && stage == 1)
            {
                var top = Sorted(cs.table).Take(8).Select(r => r.id).ToList(); var pw = winners.ToList(); Rng.Shuffle(pw);
                var rd16 = new CupRound { name = KoNames[1] };
                for (int i = 0; i < Math.Min(top.Count, pw.Count); i++) rd16.fx.Add(new Fixture { h = top[i], a = pw[i] });
                cs.ko.Add(rd16); BonusIfIn(cs, rd16, cs.pr[4], res); return;
            }
            teams = winners;
            var names = cs.mode == "grp" ? CwcKo : KoNames; int idx = cs.mode == "grp" ? stage : stage;
            name = idx < names.Length ? names[idx] : "финал";
            var rd = new CupRound { name = name };
            for (int i = 0; i + 1 < teams.Count; i += 2) rd.fx.Add(new Fixture { h = teams[i], a = teams[i + 1] });
            cs.ko.Add(rd);
            float bonus = name == "1/4 финала" ? cs.pr[5] : name == "1/2 финала" ? cs.pr[6] : name == "финал" ? cs.pr[7] : 0;
            BonusIfIn(cs, rd, bonus, res);
        }

        void BonusIfIn(ContState cs, CupRound rd, float bonus, RoundResult res)
        {
            if (!rd.fx.Any(f => f.h == S.my || f.a == S.my)) return;
            S.budget = (float)Math.Round(S.budget + bonus, 2);
            res.notes.Add($"{cs.name}: выход в {rd.name}! Бонус {Money(bonus)}");
        }

        void FinishCont(ContState cs, int winner, RoundResult res)
        {
            cs.winner = winner;
            if (cs.id != "cwc") S.contWins.Add(new ContWin { season = S.season, id = cs.id, team = winner });
            News($"«{T(winner).name}» выигрывает турнир «{cs.name}»!");
            if (winner == S.my)
            {
                S.budget = (float)Math.Round(S.budget + cs.pr[8], 2); S.trust = Math.Min(100, S.trust + 25);
                string title = cs.id == "cwc" ? $"{cs.name} {cs.year}" : $"{cs.name} {SeasonLabel()}";
                S.trophies.Add(title); S.trophyKeys.Add((cs.id == "cwc" ? "cwc:1" : "cup:" + cs.id) + "|" + cs.name);
                res.trophy = true; res.notes.Add($"Вы выиграли {cs.name}! Призовые {Money(cs.pr[8])}");
            }
        }

        // ---------- награды сезона и Золотой мяч ----------
        void SeasonAwards()
        {
            S.awards = new List<Award>();
            var pl = MyL.teams.SelectMany(t => T(t).squad).Select(P).ToList();
            void Add(string title, Player p, string detail) { if (p != null) S.awards.Add(new Award { title = title, name = p.name, team = T(p.team).name, detail = detail, pid = p.id }); }
            int minApps = Math.Max(5, Rounds / 3);
            var best = pl.Where(p => p.rn >= minApps).OrderByDescending(p => p.Rating).FirstOrDefault(); Add("Лучший игрок сезона", best, best != null ? $"средняя оценка {best.Rating:0.00}" : "");
            var sc = pl.OrderByDescending(p => p.goals).ThenByDescending(p => p.Rating).FirstOrDefault(); Add("Золотая бутса", sc, sc != null ? $"{sc.goals} {Plural(sc.goals, "гол", "гола", "голов")}" : "");
            var asn = pl.OrderByDescending(p => p.assists).ThenByDescending(p => p.Rating).FirstOrDefault(); Add("Лучший ассистент", asn, asn != null ? $"{asn.assists} {Plural(asn.assists, "передача", "передачи", "передач")}" : "");
            var young = pl.Where(p => p.age <= 21 && p.rn >= minApps / 2).OrderByDescending(p => p.Rating).FirstOrDefault(); Add("Лучший молодой игрок", young, young != null ? $"{young.age} лет, оценка {young.Rating:0.00}" : "");
            var gk = pl.Where(p => p.pos == "GK" && p.rn >= minApps).OrderByDescending(p => p.Rating).FirstOrDefault(); Add("Лучший вратарь", gk, gk != null ? $"оценка {gk.Rating:0.00}, сейвов {gk.saves}" : "");

            // Золотой мяч: все высшие лиги и турниры
            var champs = new HashSet<int>(S.leagues.Where(l => l.tier == 1).Select(l => Standings(l.id)[0].id));
            var contW = new HashSet<int>(S.contWins.Where(w => w.season == S.season).Select(w => w.team));
            var cand = S.players.Where(p => p.team >= 0 && p.rn >= 12 && !T(p.team).Guest && S.leagues.Any(l => l.id == T(p.team).league && l.tier == 1)).ToList();
            float LgW(Player p) { var lg = L(T(p.team).league); return lg.grp == "eu" ? 1f : lg.id == "rpl" ? .8f : .65f; }
            S.ballon = cand.Select(p => new BallonRow
            {
                pid = p.id, name = p.name, team = T(p.team).name, goals = p.goals, rating = p.Rating,
                score = (p.Rating * 10 + p.goals * (p.pos == "FWD" ? .45f : .7f) + p.assists * .35f + p.ovr * .25f + (champs.Contains(p.team) ? 3 : 0) + (contW.Contains(p.team) ? 5 : 0)) * LgW(p)
            }).OrderByDescending(b => b.score).Take(10).ToList();
            if (S.ballon.Count > 0) { var w = S.ballon[0]; S.ballonWinners.Add($"{SeasonLabel()}: {w.name} ({w.team})"); News($"Золотой мяч {SeasonLabel()} получает {w.name}"); }
        }

        // ---------- предметы из магазина ----------
        public void UseBar() { foreach (var id in My.squad) P(id).fit = 100; News("Энергетический батончик: состав полностью восстановился"); }
        public void UseTrust() { S.trust = Math.Min(100, S.trust + 25); News("Руководство стало больше доверять тренеру (+25%)"); }
        public string AddLegend(WLegend L)
        {
            if (My.squad.Count >= 32) return "В заявке максимум 32 игрока";
            if (My.squad.Any(id => P(id).legend && P(id).name == L.n)) return "Эта легенда уже в вашей команде";
            var p = new Player { id = S.nextId++, name = L.n, pos = L.p, ovr = L.o, pot = L.o, age = 28, np = L.np, team = S.my, legend = true, special = L.sp == 1, mor = 95 };
            S.players.Add(p); pIndex[p.id] = p; My.squad.Add(p.id);
            News($"Легенда в команде: {p.name} ({Ref.PosRu(p.pos)}, {p.ovr})");
            return null;
        }
    }
}
