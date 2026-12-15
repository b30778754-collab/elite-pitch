// Elite Pitch — карьера: создание, составы, туры, таблица, конец сезона
using System;
using System.Collections.Generic;
using System.Linq;

namespace ElitePitch.Core
{
    public class RoundResult
    {
        public Fixture myFx; public Match myMatch;
        public List<Fixture> others = new List<Fixture>();
        public Dictionary<int, float> ratings = new Dictionary<int, float>();
        public float income;
    }

    public class Career
    {
        public GameState S;
        Dictionary<int, Player> pIndex;

        public Career(GameState s) { S = s; Reindex(); }
        public void Reindex() { pIndex = new Dictionary<int, Player>(); foreach (var p in S.players) pIndex[p.id] = p; }

        public Player P(int id) => pIndex[id];
        public Team T(int id) => S.teams[id];
        public Team My => S.teams[S.my];
        public League L(string id) => S.leagues.First(l => l.id == id);
        public League MyL => L(S.lg);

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
                var t = new Team { id = i, name = wt.n, color = wt.c, budget = wt.b, league = wt.lg, form = string.IsNullOrEmpty(wt.f) ? "4-3-3" : wt.f, squad = wt.sq.ToList() };
                foreach (var pid in t.squad) s.players[pid].team = i;
                s.teams.Add(t);
            }
            foreach (var wl in w.leagues)
                s.leagues.Add(new League { id = wl.id, name = wl.n, country = wl.cn, code = wl.code, grp = wl.grp, tier = wl.tier, c1 = wl.c1, c2 = wl.c2, cyc = wl.cyc > 0 ? wl.cyc : 2, teams = wl.t.ToList() });
            return s;
        }

        public void Start(int teamId)
        {
            S.my = teamId; S.lg = T(teamId).league; S.season = 1; S.budget = T(teamId).budget; S.trust = 80;
            NewSeasonSchedule();
            News($"Вы — новый главный тренер клуба «{My.name}». Удачи!");
        }

        public int TeamRating(Team t)
        {
            var a = t.squad.Select(id => P(id).ovr).OrderByDescending(v => v).Take(11).ToList();
            return a.Count == 0 ? 0 : (int)Math.Round(a.Average());
        }
        int TeamRatingExcept(Team t, int skip)
        {
            var a = t.squad.Where(id => id != skip).Select(id => P(id).ovr).OrderByDescending(v => v).Take(11).ToList();
            return a.Count == 0 ? 60 : (int)Math.Round(a.Average());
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

        // ---------- расписание и таблица ----------
        public void NewSeasonSchedule()
        {
            var lg = MyL; var ids = lg.teams.ToList(); Rng.Shuffle(ids);
            int n = ids.Count; bool odd = n % 2 == 1; if (odd) { ids.Add(-1); n++; }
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
            S.sched = new List<Round>();
            for (int c = 0; c < lg.cyc; c++)
                foreach (var rd in first)
                {
                    var nr = new Round();
                    foreach (var f in rd.fx) nr.fx.Add(c % 2 == 1 ? new Fixture { h = f.a, a = f.h } : new Fixture { h = f.h, a = f.a });
                    S.sched.Add(nr);
                }
            S.round = 0; S.seasonDone = false;
            S.table = lg.teams.Select(id => new Row { id = id }).ToList();
        }

        public List<Row> Standings() => S.table.OrderByDescending(r => r.pts).ThenByDescending(r => r.Gd).ThenByDescending(r => r.gf).ThenBy(r => T(r.id).name).ToList();
        public int MyPos => Standings().FindIndex(r => r.id == S.my) + 1;
        public int Rounds => S.sched.Count;
        public Fixture MyNext => S.round < S.sched.Count ? S.sched[S.round].fx.FirstOrDefault(f => f.h == S.my || f.a == S.my) : null;

        public DateTime RoundDate(int r)
        {
            int R = Math.Max(1, S.sched.Count - 1);
            return new DateTime(2025 + S.season, 8, 15).AddDays(Math.Round(Math.Min(r, S.sched.Count - 1) * 280.0 / R));
        }
        public string SeasonLabel(int s = 0) { int y = 2025 + (s == 0 ? S.season : s); return $"{y}/{(y + 1) % 100:00}"; }
        public static string FmtDate(DateTime d) => $"{d.Day} {Ref.Months[d.Month - 1]}";

        void Apply(Fixture f)
        {
            var H = S.table.First(r => r.id == f.h); var A = S.table.First(r => r.id == f.a);
            H.p++; A.p++; H.gf += f.hg; H.ga += f.ag; A.gf += f.ag; A.ga += f.hg;
            if (f.hg > f.ag) { H.w++; H.pts += 3; A.l++; H.form += "W"; A.form += "L"; }
            else if (f.hg < f.ag) { A.w++; A.pts += 3; H.l++; H.form += "L"; A.form += "W"; }
            else { H.d++; A.d++; H.pts++; A.pts++; H.form += "D"; A.form += "D"; }
            if (H.form.Length > 5) H.form = H.form.Substring(H.form.Length - 5);
            if (A.form.Length > 5) A.form = A.form.Substring(A.form.Length - 5);
        }

        public Match StartMyMatch()
        {
            var f = MyNext; if (f == null) return null;
            return new Match(this, f.h, f.a);
        }

        /// Завершает тур: записывает матч игрока (если сыгран вживую) и симулирует остальные.
        public RoundResult FinishRound(Match mine)
        {
            var res = new RoundResult(); var rd = S.sched[S.round];
            foreach (var f in rd.fx)
            {
                Match m = (f.h == S.my || f.a == S.my) ? (mine ?? new Match(this, f.h, f.a)) : new Match(this, f.h, f.a);
                if (!m.done) m.SimToEnd(true);
                f.played = true; f.hg = m.hg; f.ag = m.ag;
                var R = m.Ratings();
                foreach (var kv in R) { var p = P(kv.Key); p.rs += kv.Value; p.rn++; p.apps++; p.cApps++; }
                Apply(f);
                if (f.h == S.my || f.a == S.my)
                {
                    res.myFx = f; res.myMatch = m; res.ratings = R;
                    f.scorers = string.Join(";", m.ev.Where(e => e.type == Ev.Goal).Select(e => $"{e.min}|{e.side}|{P(e.pid).name}"));
                }
                else res.others.Add(f);
            }
            // восстановление сил и травмы
            foreach (var tid in MyL.teams)
                foreach (var pid in T(tid).squad)
                {
                    var p = P(pid);
                    p.fit = Math.Min(100, p.fit + .4f * (100 - p.fit) + Rng.Range(4, 8) + (p.age <= 23 ? 2 : p.age >= 31 ? -2 : 0));
                    if (p.inj > 0) p.inj--;
                }
            // деньги и доверие
            if (res.myFx != null)
            {
                bool home = res.myFx.h == S.my; int gf = home ? res.myFx.hg : res.myFx.ag, ga = home ? res.myFx.ag : res.myFx.hg;
                float scale = Math.Max(.15f, My.budget / 60f);
                res.income = (float)Math.Round((home ? .9f : .25f) * scale + (gf > ga ? .35f * scale : 0), 2);
                S.budget = (float)Math.Round(S.budget + res.income, 2);
                S.trust = Math.Max(0, Math.Min(100, S.trust + (gf > ga ? 3 : gf == ga ? 0 : -3)));
                var opp = T(home ? res.myFx.a : res.myFx.h).name;
                News(gf > ga ? $"Победа над «{opp}» {gf}:{ga}" : gf == ga ? $"Ничья с «{opp}» {gf}:{ga}" : $"Поражение от «{opp}» {gf}:{ga}");
                // мораль
                foreach (var pid in My.squad) { var p = P(pid); p.mor = Math.Max(30, Math.Min(100, p.mor + (gf > ga ? 3 : gf < ga ? -3 : 0) + (res.ratings.ContainsKey(pid) ? 0 : -1))); }
            }
            S.round++;
            if (S.round >= S.sched.Count) S.seasonDone = true;
            return res;
        }

        // ---------- конец сезона ----------
        public class SeasonSummary { public int topGoals; public Team champion; public int myPos; public int myPts; public float prize; public Player topScorer; public Player bestPlayer; public bool won; public List<string> retired = new List<string>(); }

        public SeasonSummary EndSeason()
        {
            var st = Standings(); var sum = new SeasonSummary { champion = T(st[0].id), myPos = MyPos, myPts = st.First(r => r.id == S.my).pts };
            var lgPlayers = MyL.teams.SelectMany(t => T(t).squad).Select(P).ToList();
            sum.topScorer = lgPlayers.OrderByDescending(p => p.goals).ThenByDescending(p => p.Rating).FirstOrDefault();
            sum.topGoals = sum.topScorer != null ? sum.topScorer.goals : 0;
            sum.bestPlayer = lgPlayers.Where(p => p.rn >= Rounds / 3).OrderByDescending(p => p.Rating).FirstOrDefault();
            int n = st.Count; float top = Math.Max(1f, TeamBudgetScale());
            sum.prize = (float)Math.Round(top * (n - sum.myPos + 1) / n * 12f, 1);
            S.budget = (float)Math.Round(S.budget + sum.prize, 2);
            sum.won = sum.myPos == 1;
            if (sum.won) S.trophies.Add($"{MyL.name} {SeasonLabel()}");
            S.history.Add(new SeasonRecord { season = SeasonLabel(), pos = sum.myPos, pts = sum.myPts, champion = sum.champion.name, scorer = sum.topScorer != null ? $"{sum.topScorer.name} ({sum.topGoals})" : "" });
            int target = sum.myPos <= Math.Max(1, n / 4) ? 15 : sum.myPos <= n / 2 ? 5 : sum.myPos > n - 3 ? -15 : -5;
            S.trust = Math.Max(5, Math.Min(100, S.trust + target));
            Develop(sum);
            S.season++;
            NewSeasonSchedule();
            News($"Начинается сезон {SeasonLabel()}");
            return sum;
        }

        float TeamBudgetScale() => Math.Max(.5f, MyL.teams.Average(t => T(t).budget) / 10f);

        void Develop(SeasonSummary sum)
        {
            // все игроки мира стареют и развиваются; ушедшие на пенсию заменяются молодыми
            var namePool = new Dictionary<string, (List<string> f, List<string> l)>();
            foreach (var p in S.players)
            {
                var parts = p.name.Split(' '); if (parts.Length < 2) continue;
                if (!namePool.TryGetValue(p.np ?? "", out var np)) { np = (new List<string>(), new List<string>()); namePool[p.np ?? ""] = np; }
                if (np.f.Count < 400) np.f.Add(parts[0]); if (np.l.Count < 400) np.l.Add(parts[parts.Length - 1]);
            }
            if (S.ovr0 <= 0) S.ovr0 = (float)S.players.Average(q => q.ovr);
            float adj = S.ovr0 - (float)S.players.Average(q => q.ovr);   // удерживаем средний уровень мира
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
                // молодой игрок на ту же позицию
                int tr = TeamRatingExcept(t, p.id); int ovr = Math.Max(45, Math.Min(85, tr - Rng.I(6, 12)));
                namePool.TryGetValue(p.np ?? "", out var np);
                string nm = np.f != null && np.f.Count > 0 ? $"{Rng.Pick(np.f)} {Rng.Pick(np.l)}" : "Молодой игрок";
                var y = new Player { id = S.nextId++, name = nm, pos = p.pos, ovr = ovr, age = Rng.I(17, 19), np = p.np, team = t.id };
                y.pot = Math.Min(92, Math.Max(ovr + 3, tr + Rng.I(-6, 6)));
                S.players.Add(y); pIndex[y.id] = y; t.squad.Add(y.id);
            }
            S.players.RemoveAll(p => p.team < 0);
            Reindex();
            foreach (var t in S.teams) t.xi = new List<int>();
        }

        public void News(string s) { S.news.Insert(0, s); if (S.news.Count > 30) S.news.RemoveAt(S.news.Count - 1); }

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
