// Elite Pitch — карьера: все лиги мира, кубки страны, трансферы, конец сезона
using System;
using System.Collections.Generic;
using System.Linq;

namespace ElitePitch.Core
{
    public class RoundResult
    {
        public Fixture myFx; public Match myMatch; public string comp; public string compShort; public bool cup;
        public List<Fixture> others = new List<Fixture>();
        public Dictionary<int, float> ratings = new Dictionary<int, float>();
        public float income;
        public List<string> notes = new List<string>();     // трофей, вылет из кубка и т. п.
        public bool trophy;
    }

    public class NextMatch { public Fixture f; public string comp; public string compShort; public bool cup; public string c1; public DateTime date; }

    public partial class Career
    {
        public GameState S;
        Dictionary<int, Player> pIndex;

        public Career(GameState s) { S = s; Reindex(); }

        /// Матчи текущего дня, сыгранные «вживую» (весь тур на экране); используются вместо новой симуляции
        public Dictionary<Fixture, Match> Pre = new Dictionary<Fixture, Match>();
        Match Get(Fixture f, bool my, Match mine) => my && mine != null ? mine : Pre.TryGetValue(f, out var pm) ? pm : new Match(this, f.h, f.a);

        /// Все матчи текущего дня (тур лиги, раунд кубка или еврокубка)
        public List<Fixture> DayFixtures()
        {
            var d = CurDay; if (d == null) return new List<Fixture>();
            if (d.t == "L") return MyLS.sched[d.i].fx;
            if (d.t == "C") { var cr = Cup(d.cup)?.Cur; return cr != null ? cr.fx : new List<Fixture>(); }
            var cs = Cont(d.t == "W" ? "cwc" : d.cup); if (cs == null) return new List<Fixture>();
            if (d.i < cs.md) return d.i < cs.lp.Count ? cs.lp[d.i].fx : new List<Fixture>();
            return cs.KoCur?.fx ?? new List<Fixture>();
        }
        public bool DayIsKo() { var d = CurDay; if (d == null) return false; if (d.t == "C") return true; if (d.t == "L") return false; var cs = Cont(d.t == "W" ? "cwc" : d.cup); return cs != null && d.i >= cs.md; }
        public void Reindex() { pIndex = new Dictionary<int, Player>(); foreach (var p in S.players) pIndex[p.id] = p; }

        public Player P(int id) => pIndex[id];
        public bool HasP(int id) => pIndex.ContainsKey(id);
        public Team T(int id) => S.teams[id];
        public Team My => S.teams[S.my];
        public League L(string id) => S.leagues.First(l => l.id == id);
        public League MyL => L(S.lg);
        public LeagueState LS(string id) => S.ls.First(l => l.id == id);
        public LeagueState MyLS => LS(S.lg);

        // ---------- мир ----------
        public static GameState FromWorld(WorldData w)
        {
            var s = new GameState();
            for (int i = 0; i < w.players.Length; i++)
            {
                var wp = w.players[i];
                s.players.Add(new Player { id = i, name = wp.n, pos = wp.p, ovr = wp.o, age = wp.a, pot = Math.Max(wp.o, wp.pt), np = wp.np });
            }
            s.nextId = w.players.Length;
            for (int i = 0; i < w.teams.Length; i++)
            {
                var wt = w.teams[i];
                var t = new Team { id = i, name = wt.n, color = wt.c, budget = wt.b, league = wt.lg, form = string.IsNullOrEmpty(wt.f) ? "4-3-3" : wt.f, squad = wt.sq.ToList(), conf = wt.conf ?? "", country = wt.cn ?? "" };
                foreach (var pid in t.squad) s.players[pid].team = i;
                s.teams.Add(t);
            }
            foreach (var wl in w.leagues)
                s.leagues.Add(new League { id = wl.id, name = wl.n, country = wl.cn, code = wl.code, grp = wl.grp, tier = wl.tier, c1 = wl.c1, c2 = wl.c2, cyc = wl.cyc > 0 ? wl.cyc : 2, down = wl.down, sub = wl.sub ?? "", teams = wl.t.ToList() });
            if (w.cups != null)
                foreach (var c in w.cups)
                    s.cupDefs.Add(new CupDef { id = c.id, name = c.n, shortName = c.sh, lg = c.lg.ToList(), f0 = c.f0, f1 = c.f1, c1 = c.c1, c2 = c.c2, pz = c.pz });
            if (w.conts != null)
                foreach (var c in w.conts)
                    s.contDefs.Add(new ContDef { id = c.id, name = c.n, shortName = c.sh, c1 = c.c1, c2 = c.c2, q = c.q.ToList(), pr = c.pr });
            return s;
        }

        public void Start(int teamId)
        {
            S.my = teamId; S.lg = T(teamId).league; S.season = 1; S.budget = T(teamId).budget; S.trust = 80;
            NewSeason();
            News($"Вы — новый главный тренер клуба «{My.name}». Удачи!");
        }

        public int TeamRating(Team t)
        {
            var a = t.squad.Select(id => P(id).ovr).OrderByDescending(v => v).Take(11).ToList();
            return a.Count == 0 ? 0 : (int)Math.Round(a.Average());
        }
        public float Eff(Player p, string role) => p.ovr * Ref.PosFactor(p.pos, role) * (0.62f + 0.38f * p.fit / 100f) * (0.96f + 0.08f * p.mor / 100f);
        public List<Player> SortedSquad(Team t) => t.squad.Select(P).OrderBy(p => Ref.PosOrder(p.pos)).ThenByDescending(p => p.ovr).ToList();

        // ---------- состав ----------
        public List<int> AutoXI(Team t)
        {
            var slots = Ref.Form(t.form); var used = new HashSet<int>(); var res = Enumerable.Repeat(-1, slots.Length).ToList();
            void Pass(bool exact, bool allowInj)
            {
                for (int i = 0; i < slots.Length; i++)
                {
                    if (res[i] >= 0) continue; string role = slots[i].role; int best = -1; float bv = -1;
                    foreach (var id in t.squad)
                    {
                        if (used.Contains(id)) continue; var p = P(id);
                        if (!allowInj && p.inj > 0) continue; if (exact && p.pos != role) continue;
                        float v = Eff(p, role); if (v > bv) { bv = v; best = id; }
                    }
                    if (best >= 0) { res[i] = best; used.Add(best); }
                }
            }
            Pass(true, false); Pass(false, false); Pass(false, true);
            return res;
        }

        public void EnsureXI(Team t)
        {
            var slots = Ref.Form(t.form); var sq = new HashSet<int>(t.squad); var used = new HashSet<int>();
            var xi = (t.xi ?? new List<int>()).Take(slots.Length).ToList(); while (xi.Count < slots.Length) xi.Add(-1);
            for (int i = 0; i < xi.Count; i++) { int id = xi[i]; if (id >= 0 && sq.Contains(id) && !used.Contains(id) && P(id).inj <= 0) used.Add(id); else xi[i] = -1; }
            for (int i = 0; i < xi.Count; i++)
            {
                if (xi[i] >= 0) continue; string role = slots[i].role; int best = -1; float bv = -1;
                foreach (var id in t.squad) { if (used.Contains(id) || P(id).inj > 0) continue; float v = Eff(P(id), role); if (v > bv) { bv = v; best = id; } }
                xi[i] = best; if (best >= 0) used.Add(best);
            }
            t.xi = xi;
        }

        public List<int> BenchOf(Team t, List<int> xi)
        {
            var set = new HashSet<int>(xi);
            var rest = t.squad.Where(id => !set.Contains(id) && P(id).inj <= 0).Select(P).OrderByDescending(p => p.ovr * (.6f + .4f * p.fit / 100f)).ToList();
            var outL = new List<int>(); var gk = rest.FirstOrDefault(p => p.pos == "GK"); if (gk != null) outL.Add(gk.id);
            foreach (var p in rest) { if (outL.Count >= 9) break; if (!outL.Contains(p.id)) outL.Add(p.id); }
            return outL;
        }

        static readonly Dictionary<string, int[]> NumPool = new Dictionary<string, int[]>
        {
            {"GK", new[]{1,13,12,31,40,25}}, {"DEF", new[]{2,4,5,3,6,15,22,23,24,26,28,32,33,34}},
            {"MID", new[]{8,10,6,7,16,17,18,20,21,14,19,25,27,35}}, {"FWD", new[]{9,11,7,19,29,30,20,27,17,33,77,99}}
        };
        public void EnsureNumbers(Team t)
        {
            var used = new HashSet<int>(); var sq = t.squad.Select(P).OrderByDescending(p => p.ovr).ToList();
            foreach (var p in sq) { if (p.num > 0 && !used.Contains(p.num)) used.Add(p.num); else p.num = 0; }
            foreach (var p in sq)
            {
                if (p.num > 0) continue; int n = NumPool[p.pos].FirstOrDefault(k => !used.Contains(k));
                if (n == 0) { n = 36; while (used.Contains(n)) n++; }
                p.num = n; used.Add(n);
            }
        }

        public void SwapInXI(int slot, int playerId)
        {
            var t = My; EnsureXI(t);
            int cur = t.xi.IndexOf(playerId);
            if (cur >= 0) { int tmp = t.xi[slot]; t.xi[slot] = playerId; t.xi[cur] = tmp; }
            else t.xi[slot] = playerId;
        }

        // ---------- сезон: расписание всех лиг, кубки, календарь ----------
        List<Round> MakeSchedule(List<int> teams, int cyc)
        {
            var ids = teams.ToList(); Rng.Shuffle(ids);
            int n = ids.Count; if (n % 2 == 1) { ids.Add(-1); n++; }
            var first = new List<Round>(); var t = ids.ToList();
            for (int r = 0; r < n - 1; r++)
            {
                var rd = new Round();
                for (int i = 0; i < n / 2; i++)
                {
                    int a = t[i], b = t[n - 1 - i]; if (a < 0 || b < 0) continue;
                    bool flip = i == 0 ? r % 2 == 1 : i % 2 == 0;
                    rd.fx.Add(flip ? new Fixture { h = b, a = a } : new Fixture { h = a, a = b });
                }
                first.Add(rd);
                int last = t[n - 1]; t.RemoveAt(n - 1); t.Insert(1, last);
            }
            var all = new List<Round>();
            for (int c = 0; c < cyc; c++)
                foreach (var rd in first)
                {
                    var nr = new Round();
                    foreach (var f in rd.fx) nr.fx.Add(c % 2 == 1 ? new Fixture { h = f.a, a = f.h } : new Fixture { h = f.h, a = f.a });
                    all.Add(nr);
                }
            return all;
        }

        public void NewSeason()
        {
            S.ls = new List<LeagueState>();
            foreach (var l in S.leagues)
                S.ls.Add(new LeagueState { id = l.id, sched = MakeSchedule(l.teams, l.cyc), table = l.teams.Select(id => new Row { id = id }).ToList() });
            // кубки страны, в которой играет клуб
            S.cups = new List<CupState>();
            foreach (var d in S.cupDefs.Where(c => c.lg.Contains(S.lg)))
            {
                var cs = new CupState { id = d.id, name = d.name, shortName = d.shortName, c1 = d.c1, c2 = d.c2, pz = d.pz };
                foreach (var lid in d.lg) if (S.leagues.Any(l => l.id == lid)) cs.alive.AddRange(L(lid).teams);
                cs.total = cs.alive.Count;
                S.cups.Add(cs);
            }
            // календарь: туры моей лиги + раунды кубков между ними
            int R = MyLS.sched.Count; var cupAt = new List<(int pos, Day d)>();
            foreach (var cs in S.cups)
            {
                var d = S.cupDefs.First(x => x.id == cs.id);
                int nR = (int)Math.Ceiling(Math.Log(Math.Max(2, cs.total), 2));
                for (int k = 0; k < nR; k++)
                {
                    float fr = d.f0 + (d.f1 - d.f0) * k / Math.Max(1, nR - 1);
                    int pos = Math.Max(1, Math.Min(R - 1, (int)Math.Round(fr * R)));
                    cupAt.Add((pos, new Day { t = "C", i = k, cup = cs.id }));
                }
            }
            InitConts(cupAt, R);
            cupAt = cupAt.OrderBy(x => x.pos).ToList();
            S.days = new List<Day>();
            for (int r = 0; r < R; r++)
            {
                foreach (var c in cupAt.Where(x => x.pos == r)) S.days.Add(c.d);
                S.days.Add(new Day { t = "L", i = r });
            }
            InitCwcDays();
            S.day = 0; S.seasonDone = false;
            foreach (var cs in S.cups) DrawCupRound(cs);
            AutoAdvance();
        }

        // ---------- даты и текущий день ----------
        public Day CurDay => S.day < S.days.Count ? S.days[S.day] : null;
        public int Rounds => MyLS.sched.Count;
        public int LeagueRound => MyLS.round;
        public string SeasonLabel(int s = 0) { int y = 2025 + (s == 0 ? S.season : s); return $"{y}/{(y + 1) % 100:00}"; }
        public static string FmtDate(DateTime d) => $"{d.Day} {Ref.Months[d.Month - 1]}";
        public DateTime RoundDate(int r)
        {
            int R = Math.Max(1, Rounds - 1);
            return new DateTime(2025 + S.season, 8, 15).AddDays(Math.Round(Math.Min(r, Rounds - 1) * 280.0 / R));
        }
        public DateTime DayDate(int di)
        {
            if (di >= S.days.Count) return RoundDate(Rounds - 1);
            var d = S.days[di]; if (d.t == "L") return RoundDate(d.i);
            if (d.t == "W") return RoundDate(Rounds - 1).AddDays(25 + d.i * 4);
            int next = di; while (next < S.days.Count && S.days[next].t != "L") next++;
            int r = next < S.days.Count ? S.days[next].i : Rounds - 1;
            return RoundDate(r).AddDays(-3 - (next - di - 1) * 2);
        }

        public CupState Cup(string id) => S.cups.FirstOrDefault(c => c.id == id);

        public NextMatch NextFor(int di)
        {
            if (di >= S.days.Count) return null; var d = S.days[di];
            if (d.t == "E" || d.t == "W") return NextCont(di, d);
            if (d.t == "L")
            {
                var f = MyLS.sched[d.i].fx.FirstOrDefault(x => x.h == S.my || x.a == S.my); if (f == null) return null;
                return new NextMatch { f = f, comp = $"{MyL.name}, тур {d.i + 1}", compShort = $"Тур {d.i + 1}", c1 = MyL.c1, date = DayDate(di) };
            }
            var cs = Cup(d.cup); var cr = cs?.Cur; if (cr == null) return null;
            var cf = cr.fx.FirstOrDefault(x => x.h == S.my || x.a == S.my); if (cf == null) return null;
            return new NextMatch { f = cf, comp = $"{cs.name}, {cr.name}", compShort = $"{cs.shortName}, {cr.name}", cup = true, c1 = cs.c1, date = DayDate(di) };
        }
        public NextMatch MyNext => NextFor(S.day);

        public Match StartMyMatch()
        {
            var nm = MyNext; if (nm == null) return null;
            return new Match(this, nm.f.h, nm.f.a) { ko = nm.cup };
        }

        // ---------- таблицы ----------
        public List<Row> Standings(string lid = null)
        {
            var st = LS(lid ?? S.lg);
            return st.table.OrderByDescending(r => r.pts).ThenByDescending(r => r.Gd).ThenByDescending(r => r.gf).ThenBy(r => T(r.id).name).ToList();
        }
        public int MyPos => Standings().FindIndex(r => r.id == S.my) + 1;

        static void Apply(LeagueState ls, Fixture f)
        {
            var H = ls.table.First(r => r.id == f.h); var A = ls.table.First(r => r.id == f.a);
            H.p++; A.p++; H.gf += f.hg; H.ga += f.ag; A.gf += f.ag; A.ga += f.hg;
            if (f.hg > f.ag) { H.w++; H.pts += 3; A.l++; H.form += "W"; A.form += "L"; }
            else if (f.hg < f.ag) { A.w++; A.pts += 3; H.l++; H.form += "L"; A.form += "W"; }
            else { H.d++; A.d++; H.pts++; A.pts++; H.form += "D"; A.form += "D"; }
            if (H.form.Length > 5) H.form = H.form.Substring(H.form.Length - 5);
            if (A.form.Length > 5) A.form = A.form.Substring(A.form.Length - 5);
        }

        Dictionary<int, float> Record(Match m, Fixture f)
        {
            if (!m.done) m.SimToEnd(true);
            f.played = true; f.hg = m.hg; f.ag = m.ag; f.w = m.Winner; f.ps = m.PsText;
            var R = m.Ratings();
            foreach (var kv in R) { var p = P(kv.Key); p.rs += kv.Value; p.rn++; p.apps++; p.cApps++; }
            return R;
        }

        void Recover(IEnumerable<int> teams)
        {
            foreach (var tid in teams)
                foreach (var pid in T(tid).squad)
                {
                    var p = P(pid);
                    p.fit = Math.Min(100, p.fit + .4f * (100 - p.fit) + Rng.Range(4, 8) + (p.age <= 23 ? 2 : p.age >= 31 ? -2 : 0));
                    if (p.inj > 0) p.inj--;
                }
        }

        void SimLeagueRound(LeagueState ls)
        {
            if (ls.round >= ls.sched.Count) return;
            foreach (var f in ls.sched[ls.round].fx) { if (f.played) continue; var m = new Match(this, f.h, f.a); Record(m, f); Apply(ls, f); }
            Recover(L(ls.id).teams); ls.round++;
        }

        void AdvanceOthers(bool final)
        {
            var me = MyLS; int R = me.sched.Count;
            foreach (var ls in S.ls)
            {
                if (ls.id == S.lg) continue;
                int target = final ? ls.sched.Count : (int)Math.Floor(me.round * (double)ls.sched.Count / R);
                while (ls.round < target) SimLeagueRound(ls);
            }
        }

        // ---------- кубки ----------
        static string CupRoundName(int teams, bool byes)
        {
            if (byes) return "1-й раунд";
            switch (teams) { case 2: return "финал"; case 4: return "1/2 финала"; case 8: return "1/4 финала"; case 16: return "1/8 финала"; case 32: return "1/16 финала"; default: return $"1/{teams / 2} финала"; }
        }

        void DrawCupRound(CupState cs)
        {
            if (cs.winner >= 0 || cs.alive.Count < 2 || cs.Cur != null) return;
            int n = cs.alive.Count; int pow = 1; while (pow * 2 <= n) pow *= 2;
            var rd = new CupRound();
            var order = cs.alive.OrderByDescending(id => TeamRating(T(id)) + Rng.Range(-3, 3)).ToList();
            List<int> playing;
            if (pow == n) playing = order.ToList();
            else { int games = n - pow; rd.byes = order.Take(n - games * 2).ToList(); playing = order.Skip(n - games * 2).ToList(); }
            Rng.Shuffle(playing);
            for (int i = 0; i + 1 < playing.Count; i += 2) rd.fx.Add(new Fixture { h = playing[i], a = playing[i + 1] });
            rd.name = CupRoundName(n, rd.byes.Count > 0);
            cs.rounds.Add(rd);
        }

        // ---------- главный шаг: сыграть текущий день ----------
        public RoundResult FinishDay(Match mine)
        {
            var d = CurDay; if (d == null) return null;
            var res = ProcessDay(d, mine);
            Pre.Clear();
            S.day++;
            res.notes.AddRange(AutoAdvance());
            if (S.day >= S.days.Count) { AdvanceOthers(true); S.seasonDone = true; }
            return res;
        }

        RoundResult ProcessDay(Day d, Match mine)
        {
            var res = new RoundResult();
            if (d.t == "L")
            {
                var ls = MyLS; var rd = ls.sched[ls.round]; res.comp = $"{MyL.name}, тур {ls.round + 1}"; res.compShort = $"Тур {ls.round + 1}";
                foreach (var f in rd.fx)
                {
                    bool my = f.h == S.my || f.a == S.my;
                    var m = Get(f, my, mine);
                    var R = Record(m, f); Apply(ls, f);
                    if (my) { res.myFx = f; res.myMatch = m; res.ratings = R; f.scorers = Scorers(m); }
                    else res.others.Add(f);
                }
                Recover(MyL.teams); ls.round++;
                AdvanceOthers(false);
                if (res.myFx != null) AfterMyMatch(res, false);
                MaybeOffer();
            }
            else if (d.t == "E" || d.t == "W") ProcessCont(d, mine, res);
            else
            {
                var cs = Cup(d.cup); var cr = cs?.Cur;
                if (cr == null) return res;
                res.cup = true; res.comp = $"{cs.name}, {cr.name}"; res.compShort = $"{cs.shortName}, {cr.name}";
                var winners = new List<int>(cr.byes);
                foreach (var f in cr.fx)
                {
                    bool my = f.h == S.my || f.a == S.my;
                    var m = Get(f, my, mine);
                    m.ko = true;
                    var R = Record(m, f); winners.Add(f.w);
                    if (my) { res.myFx = f; res.myMatch = m; res.ratings = R; f.scorers = Scorers(m); }
                    else res.others.Add(f);
                }
                cr.done = true;
                cs.alive = winners;
                if (res.myFx != null)
                {
                    AfterMyMatch(res, true);
                    if (res.myFx.w != S.my) { res.notes.Add($"Вылет из турнира «{cs.name}»"); News($"«{My.name}» выбывает из турнира «{cs.name}»"); }
                }
                if (cs.alive.Count == 1)
                {
                    cs.winner = cs.alive[0];
                    News($"«{T(cs.winner).name}» выигрывает {cs.name}");
                    if (cs.winner == S.my)
                    {
                        float prize = (float)Math.Round(cs.pz * 3 + .2f, 2); S.budget += prize; S.trust = Math.Min(100, S.trust + 15);
                        S.trophies.Add($"{cs.name} {SeasonLabel()}"); S.trophyKeys.Add($"dc:{cs.id}|{cs.name}");
                        res.trophy = true; res.notes.Add($"Вы выиграли {cs.name}! Призовые {Money(prize)}");
                    }
                }
                else DrawCupRound(cs);
            }
            return res;
        }

        string Scorers(Match m) => string.Join(";", m.ev.Where(e => e.type == Ev.Goal).Select(e => $"{e.min}|{e.side}|{P(e.pid).name}"));

        void AfterMyMatch(RoundResult res, bool cup)
        {
            bool home = res.myFx.h == S.my; int gf = home ? res.myFx.hg : res.myFx.ag, ga = home ? res.myFx.ag : res.myFx.hg;
            float scale = Math.Max(.15f, My.budget / 60f);
            res.income = (float)Math.Round((home ? .9f : .25f) * scale * (cup ? 1.3f : 1f) + (gf > ga ? .35f * scale : 0), 2);
            S.budget = (float)Math.Round(S.budget + res.income, 2);
            S.trust = Math.Max(0, Math.Min(100, S.trust + (gf > ga ? 3 : gf == ga ? 0 : -3)));
            var opp = T(home ? res.myFx.a : res.myFx.h).name;
            string ps = res.myFx.ps != "" ? $" (пен. {res.myFx.ps})" : "";
            News(gf > ga ? $"Победа над «{opp}» {gf}:{ga}{ps}" : gf == ga ? $"Ничья с «{opp}» {gf}:{ga}{ps}" : $"Поражение от «{opp}» {gf}:{ga}{ps}");
            foreach (var pid in My.squad) { var p = P(pid); p.mor = Math.Max(30, Math.Min(100, p.mor + (gf > ga ? 3 : gf < ga ? -3 : 0) + (res.ratings.ContainsKey(pid) ? 0 : -1))); }
            if (cup) Recover(new[] { res.myFx.h, res.myFx.a });
        }

        /// Проматывает дни, в которых клуб не играет (вылетел из кубка, пропускает раунд)
        List<string> AutoAdvance()
        {
            var notes = new List<string>(); int guard = 0;
            while (S.day < S.days.Count && MyNext == null && guard++ < 200)
            {
                var r = ProcessDay(S.days[S.day], null); S.day++;
                notes.AddRange(r.notes);
            }
            return notes;
        }

        // ---------- трансферы ----------
        public static float Value(Player p)
        {
            double b = Math.Pow(Math.Max(0, p.ovr - 50), 3) * 0.0013; int a = p.age;
            double af = a <= 20 ? 1.6 : a <= 23 ? 1.4 : a <= 26 ? 1.15 : a <= 29 ? 1 : a <= 31 ? .7 : a <= 33 ? .45 : .25;
            double pf = 1 + Math.Max(0, p.pot - p.ovr) * 0.025;
            return (float)Math.Max(.05, Math.Round(b * af * pf, 2));
        }

        public bool IsKey(Player p) { var t = T(p.team); return t.squad.Select(P).OrderByDescending(x => x.ovr).Take(3).Any(x => x.id == p.id); }
        public float AskPrice(Player p) => (float)Math.Round(Value(p) * (IsKey(p) ? 1.6f : 1.25f), 2);
        public float SellPrice(Player p) => (float)Math.Round(Value(p) * .9f, 2);

        public string BuyBlock(Player p)
        {
            if (p.team == S.my) return "Это ваш игрок";
            if (My.squad.Count >= 30) return "В составе уже 30 игроков — сначала продайте кого-нибудь";
            if (T(p.team).squad.Count <= 16) return "У клуба слишком маленький состав, он не продаёт";
            float price = AskPrice(p); if (price > S.budget) return $"Не хватает денег: нужно {Money(price)}";
            int mine = TeamRating(My);
            if (p.ovr > mine + 9 && TeamRating(T(p.team)) > mine) return "Игрок не хочет переходить в клуб такого уровня";
            return null;
        }

        public void Buy(Player p)
        {
            float price = AskPrice(p); var from = T(p.team);
            S.budget = (float)Math.Round(S.budget - price, 2); from.budget += price;
            from.squad.Remove(p.id); from.xi?.Remove(p.id);
            p.team = S.my; p.num = 0; p.mor = 85; My.squad.Add(p.id);
            if (from.squad.Count < 20) AddYouth(from, p.pos, p.np);
            S.bought++;
            News($"Трансфер: {p.name} переходит в «{My.name}» из «{from.name}» за {Money(price)}");
        }

        public string SellBlock(Player p)
        {
            if (My.squad.Count <= 16) return "В составе минимум 16 игроков — продавать нельзя";
            if (p.pos == "GK" && My.squad.Count(id => P(id).pos == "GK") <= 2) return "Нужно минимум два вратаря";
            return null;
        }

        public Team FindBuyer(Player p, float price)
        {
            var c = S.teams.Where(t => t.id != S.my && !t.Guest && t.budget >= price && t.squad.Count < 28 && TeamRating(t) >= p.ovr - 8).ToList();
            if (c.Count == 0) c = S.teams.Where(t => t.id != S.my && !t.Guest && t.squad.Count < 28).OrderByDescending(t => t.budget).Take(10).ToList();
            return c.Count == 0 ? null : Rng.Pick(c);
        }

        public void Sell(Player p, Team to, float price)
        {
            S.budget = (float)Math.Round(S.budget + price, 2); to.budget = Math.Max(0, to.budget - price);
            My.squad.Remove(p.id); My.xi?.Remove(p.id);
            p.team = to.id; p.num = 0; to.squad.Add(p.id);
            S.sold++;
            News($"Трансфер: {p.name} продан в «{to.name}» за {Money(price)}");
        }

        void MaybeOffer()
        {
            if (S.offers.Count >= 2 || !Rng.Chance(.14)) return;
            var cand = My.squad.Select(P).Where(p => p.inj <= 0).OrderByDescending(p => p.ovr).Take(8).ToList(); if (cand.Count == 0) return;
            var p = Rng.Pick(cand); if (S.offers.Any(o => o.pid == p.id)) return;
            float price = (float)Math.Round(Value(p) * Rng.Range(1f, 1.45f), 2);
            var buyer = S.teams.Where(t => t.id != S.my && !t.Guest && t.budget >= price * .8f && TeamRating(t) >= TeamRating(My) - 3 && t.squad.Count < 28).ToList();
            if (buyer.Count == 0) return;
            S.offers.Add(new Offer { pid = p.id, team = Rng.Pick(buyer).id, price = price });
        }

        public void AcceptOffer(Offer o) { var p = P(o.pid); if (p.team == S.my) Sell(p, T(o.team), o.price); S.offers.Remove(o); }
        public void DeclineOffer(Offer o) { var p = P(o.pid); S.offers.Remove(o); if (p.team == S.my) p.mor = Math.Max(30, p.mor - 4); }

        public List<Player> Market(string pos, bool affordable, int limit = 60)
        {
            return S.players.Where(p => p.team >= 0 && p.team != S.my && !T(p.team).Guest && (pos == null || p.pos == pos) && (!affordable || AskPrice(p) <= S.budget))
                .OrderByDescending(p => p.ovr).ThenBy(p => p.age).Take(limit).ToList();
        }

        void AddYouth(Team t, string pos, string np)
        {
            int tr = t.squad.Count > 0 ? TeamRating(t) : 60; int ovr = Math.Max(45, Math.Min(85, tr - Rng.I(6, 12)));
            var y = new Player { id = S.nextId++, name = RandomName(np), pos = pos, ovr = ovr, age = Rng.I(17, 19), np = np, team = t.id };
            y.pot = Math.Min(92, Math.Max(ovr + 3, tr + Rng.I(-6, 6)));
            S.players.Add(y); pIndex[y.id] = y; t.squad.Add(y.id);
        }

        Dictionary<string, (List<string> f, List<string> l)> names;
        string RandomName(string np)
        {
            if (names == null)
            {
                names = new Dictionary<string, (List<string>, List<string>)>();
                foreach (var p in S.players)
                {
                    var parts = p.name.Split(' '); if (parts.Length < 2) continue;
                    if (!names.TryGetValue(p.np ?? "", out var e)) { e = (new List<string>(), new List<string>()); names[p.np ?? ""] = e; }
                    if (e.f.Count < 400) e.f.Add(parts[0]);
                    if (e.l.Count < 400) e.l.Add(parts[parts.Length - 1]);
                }
            }
            if (names.TryGetValue(np ?? "", out var n) && n.f.Count > 0) return $"{Rng.Pick(n.f)} {Rng.Pick(n.l)}";
            return "Молодой игрок";
        }

        // ---------- конец сезона ----------
        public class SeasonSummary { public int topGoals; public Team champion; public int myPos; public int myPts; public float prize; public Player topScorer; public Player bestPlayer; public bool won; public List<string> retired = new List<string>(); public string moved; }

        public SeasonSummary EndSeason()
        {
            var st = Standings(); var sum = new SeasonSummary { champion = T(st[0].id), myPos = MyPos, myPts = st.First(r => r.id == S.my).pts };
            var lgPlayers = MyL.teams.SelectMany(t => T(t).squad).Select(P).ToList();
            sum.topScorer = lgPlayers.OrderByDescending(p => p.goals).ThenByDescending(p => p.Rating).FirstOrDefault();
            sum.topGoals = sum.topScorer != null ? sum.topScorer.goals : 0;
            sum.bestPlayer = lgPlayers.Where(p => p.rn >= Rounds / 3).OrderByDescending(p => p.Rating).FirstOrDefault();
            int n = st.Count; float top = Math.Max(.5f, MyL.teams.Average(t => T(t).budget) / 10f);
            sum.prize = (float)Math.Round(top * (n - sum.myPos + 1) / n * 6f, 1);
            S.budget = (float)Math.Round(S.budget + sum.prize, 2);
            sum.won = sum.myPos == 1;
            if (sum.won) { S.trophies.Add($"{MyL.name} {SeasonLabel()}"); S.trophyKeys.Add($"lg:{S.lg}|{MyL.name}, {MyL.country}"); }
            SaveOrders();
            SeasonAwards();
            S.history.Add(new SeasonRecord { season = SeasonLabel(), pos = sum.myPos, pts = sum.myPts, champion = sum.champion.name, scorer = sum.topScorer != null ? $"{sum.topScorer.name} ({sum.topGoals})" : "" });
            int delta = sum.myPos <= Math.Max(1, n / 4) ? 15 : sum.myPos <= n / 2 ? 5 : sum.myPos > n - 3 ? -15 : -5;
            S.trust = Math.Max(5, Math.Min(100, S.trust + delta));
            sum.moved = PromoteRelegate();
            Develop(sum);
            S.season++; S.offers.Clear();
            NewSeason();
            News($"Начинается сезон {SeasonLabel()}");
            return sum;
        }

        /// Вылет и повышение между высшими и вторыми лигами. Возвращает текст, если это касается клуба игрока.
        string PromoteRelegate()
        {
            string mine = null;
            foreach (var top in S.leagues.Where(l => l.tier == 1 && l.down > 0 && !string.IsNullOrEmpty(l.sub)).ToList())
            {
                var sub = S.leagues.FirstOrDefault(l => l.id == top.sub); if (sub == null) continue;
                var down = Standings(top.id).Skip(top.teams.Count - top.down).Select(r => r.id).ToList();
                var up = Standings(sub.id).Take(top.down).Select(r => r.id).ToList();
                foreach (var id in down) { top.teams.Remove(id); sub.teams.Add(id); T(id).league = sub.id; }
                foreach (var id in up) { sub.teams.Remove(id); top.teams.Add(id); T(id).league = top.id; }
                if (down.Contains(S.my)) { S.lg = sub.id; mine = $"Клуб вылетел в лигу «{sub.name}»"; }
                if (up.Contains(S.my)) { S.lg = top.id; mine = $"Клуб вышел в лигу «{top.name}»!"; S.trust = Math.Min(100, S.trust + 20); S.trophies.Add($"Выход в {top.name} {SeasonLabel()}"); }
                News($"{top.name}: вылетели {string.Join(", ", down.Select(i => T(i).name))}; поднялись {string.Join(", ", up.Select(i => T(i).name))}");
            }
            if (mine != null) News(mine);
            return mine;
        }

        void Develop(SeasonSummary sum)
        {
            if (S.ovr0 <= 0) S.ovr0 = (float)S.players.Average(q => q.ovr);
            float adj = S.ovr0 - (float)S.players.Average(q => q.ovr);
            var retiring = new List<Player>();
            foreach (var p in S.players)
            {
                if (p.team < 0) continue;
                p.age++;
                int d = p.age <= 20 ? Rng.I(2, 5) : p.age <= 23 ? Rng.I(1, 3) : p.age <= 27 ? Rng.I(-1, 1) : p.age <= 31 ? Rng.I(-1, 1) - (p.age >= 30 ? 1 : 0) : p.age <= 33 ? Rng.I(-3, -1) : Rng.I(-4, -2);
                if (p.age <= 25 && Rng.F() < Math.Abs(adj) * .45f) { d += Math.Sign(adj); if (adj > 0) p.pot++; }
                if (d > 0) d = Math.Min(d, Math.Max(0, p.pot - p.ovr));
                if (p.rn > 8 && p.Rating >= 7.3f && p.age <= 29) d += 1;
                p.ovr = Math.Max(40, Math.Min(94, p.ovr + d)); p.pot = Math.Max(p.pot, p.ovr);
                p.goals = p.assists = p.apps = p.yc = p.saves = 0; p.rs = 0; p.rn = 0; p.fit = 100; p.inj = 0; p.mor = 75;
                if (p.age >= 36 || (p.age >= 33 && Rng.Chance(.18 + (p.age - 33) * .15)) || (p.age >= 31 && p.ovr < 55 && Rng.Chance(.3))) retiring.Add(p);
            }
            foreach (var p in retiring)
            {
                var t = T(p.team);
                if (p.team == S.my) sum.retired.Add($"{p.name}, {p.age} лет");
                t.squad.Remove(p.id); t.xi?.Remove(p.id); p.team = -1;
                AddYouth(t, p.pos, p.np);
            }
            // клубы с маленьким составом добирают молодёжь
            string[] fill = { "DEF", "MID", "FWD", "MID" };
            foreach (var t in S.teams) { int g = 0; while (t.squad.Count < 18 && g++ < 10) AddYouth(t, Rng.Pick(fill), t.squad.Count > 0 ? P(t.squad[0]).np : "eng"); }
            S.players.RemoveAll(p => p.team < 0);
            Reindex();
            foreach (var t in S.teams) t.xi = new List<int>();
        }

        public void News(string s) { S.news.Insert(0, s); if (S.news.Count > 40) S.news.RemoveAt(S.news.Count - 1); }

        public static string Plural(int n, string a, string b, string c)
        {
            int m10 = n % 10, m100 = n % 100;
            if (m10 == 1 && m100 != 11) return a; if (m10 >= 2 && m10 <= 4 && (m100 < 10 || m100 >= 20)) return b; return c;
        }
        public static string Money(float m) => m >= 1 ? $"€{m:0.#}M" : $"€{Math.Round(m * 1000)}K";
        public static string Short(string name)
        {
            var w = name.Replace("-", " ").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (w.Length >= 2 && !char.IsDigit(w[0][0])) return (w[0].Substring(0, 1) + w[1].Substring(0, 1)).ToUpper();
            var s = w[w.Length - 1]; return s.Substring(0, Math.Min(3, s.Length)).ToUpper();
        }
    }
}
