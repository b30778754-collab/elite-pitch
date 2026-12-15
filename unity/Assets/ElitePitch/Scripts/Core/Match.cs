// Elite Pitch — матчевый движок (поминутная симуляция, перенос из браузерной версии)
using System;
using System.Collections.Generic;
using System.Linq;

namespace ElitePitch.Core
{
    public enum Ev { Goal, Save, Miss, Yellow, Red, Sub, Injury, Penalty, PenMiss, Half, Full, Kickoff, Shootout }

    public class MatchEvent
    {
        public int min; public Ev type; public int side; public int pid = -1; public int aid = -1; public string text; public bool big;
    }

    public class Match
    {
        public Career C;
        public int hId, aId, min, hg, ag;
        public int[][] x = new int[2][];           // составы на поле (id или -1)
        public Slot[][] s = new Slot[2][];
        public string[] tac = new string[2];
        public List<int>[] bench = { new List<int>(), new List<int>() };
        public int[] subs = new int[2], shots = new int[2], sot = new int[2];
        public float possH; public int possN;
        public List<MatchEvent> ev = new List<MatchEvent>();
        public Dictionary<int, int> yc = new Dictionary<int, int>(), on = new Dictionary<int, int>(), off = new Dictionary<int, int>(), sv = new Dictionary<int, int>();
        public HashSet<int> red = new HashSet<int>(), played = new HashSet<int>();
        public Dictionary<int, int> sideOf = new Dictionary<int, int>();
        public bool done; public int pendPen = -1;
        public bool ko; public int psH = -1, psA = -1;   // кубковый матч и серия пенальти
        public int Winner => hg > ag ? hId : ag > hg ? aId : psH > psA ? hId : psA > psH ? aId : -1;
        public string PsText => psH >= 0 ? $"{psH}:{psA}" : "";
        public int Goals(int side) => side == 0 ? hg : ag;
        public int Team(int side) => side == 0 ? hId : aId;
        public int Poss => possN > 0 ? (int)Math.Round(possH / possN * 100) : 50;

        public Match(Career c, int h, int a)
        {
            C = c; hId = h; aId = a;
            var ts = new[] { c.T(h), c.T(a) };
            for (int i = 0; i < 2; i++)
            {
                var t = ts[i];
                if (t.id == c.S.my) c.EnsureXI(t); else t.xi = c.AutoXI(t);
                x[i] = t.xi.ToArray(); s[i] = Ref.Form(t.form); tac[i] = t.tactic;
                bench[i] = c.BenchOf(t, t.xi);
                foreach (var id in t.squad) sideOf[id] = i;
                foreach (var id in x[i]) if (id >= 0) played.Add(id);
                c.EnsureNumbers(t);
            }
            ev.Add(new MatchEvent { min = 0, type = Ev.Kickoff, side = -1, text = "Стартовый свисток!" });
        }

        Player P(int id) => C.P(id);

        public float Eff(Player p, string role) => C.Eff(p, role);

        (float a, float d, float m) Str(int side)
        {
            var ids = x[side]; var sl = s[side]; var t = Ref.Tactic(tac[side]);
            float A = 0, Aw = 0, D = 0, Dw = 0, M = 0, Mw = 0;
            for (int i = 0; i < sl.Length; i++)
            {
                Ref.RoleW(sl[i].role, out var wa, out var wd, out var wm); Aw += wa; Dw += wd; Mw += wm;
                int id = ids[i]; if (id < 0) continue; float e = Eff(P(id), sl[i].role);
                A += e * wa; D += e * wd; M += e * wm;
            }
            return (A / Aw * t.a, D / Dw * t.d, M / Mw);
        }

        static float RComp(float v)
        {
            const float k = .28f, c = 1.12f;
            Func<float, float> f = y => y > c ? Math.Min(1.42f, c + (y - c) * k) : y;
            return v >= 1 ? f(v) : 1 / f(1 / v);
        }

        public void SimMinute(bool autoMine)
        {
            if (done) return;
            min++;
            if (pendPen >= 0) TakePen();
            var H = Str(0); var A = Str(1);
            if (tac[0] == "Контратака" && A.m > H.m) H.a *= 1.05f;
            if (tac[1] == "Контратака" && H.m > A.m) A.a *= 1.05f;
            H.a *= 1.035f;   // фактор своего поля
            possH += H.m / (H.m + A.m); possN++;
            for (int sd = 0; sd < 2; sd++)
            {
                var me = sd == 0 ? H : A; var op = sd == 0 ? A : H; float r = RComp(me.a / op.d);
                if (Rng.Chance(0.125 * Math.Pow(r, 2.4) * (min > 80 ? 1.12 : 1))) Shot(sd, r);
                if (Rng.Chance(.017)) Card(sd);
                if (pendPen < 0 && min <= 89 && Rng.Chance(.0019 * Math.Min(1.8, Math.Pow(r, 1.2)))) AwardPen(sd);
            }
            Fatigue(); Injuries();
            for (int sd = 0; sd < 2; sd++) if (Team(sd) != C.S.my || autoMine) AiSubs(sd);
            if (min == 45) ev.Add(new MatchEvent { min = 45, type = Ev.Half, side = -1, text = "Перерыв" });
            if (min >= 90 && pendPen < 0)
            {
                done = true;
                if (ko && hg == ag) Shootout();
                ev.Add(new MatchEvent { min = 90, type = Ev.Full, side = -1, text = "Финальный свисток" });
            }
        }

        public void SimToEnd(bool autoMine) { int guard = 0; while (!done && guard++ < 200) SimMinute(autoMine); }

        static readonly string[] GoalT = { "{0} отправляет мяч в сетку", "{0} бьёт в дальний угол — без шансов", "{0} хладнокровно реализует выход один на один", "Мощный удар — забивает {0}", "{0} замыкает навес головой", "{0} добивает мяч после отскока" };
        static readonly string[] SaveT = { "Удар {0} — {1} спасает", "{0} пробивает в створ, {1} на месте", "{1} в прыжке тащит удар {0}" };
        static readonly string[] MissT = { "{0} бьёт мимо ворот", "{0} пробивает выше перекладины", "Опасный момент: {0} не попадает в створ" };

        void Shot(int sd, float r)
        {
            var ids = x[sd]; var sl = s[sd]; var cand = new List<(int, float)>();
            for (int i = 0; i < ids.Length; i++)
            {
                int id = ids[i]; if (id < 0) continue;
                float w8 = sl[i].role == "GK" ? 0 : sl[i].role == "DEF" ? .5f : sl[i].role == "MID" ? 2 : 5;
                float w = w8 * Eff(P(id), sl[i].role) / 70f; if (w > 0) cand.Add((id, w));
            }
            if (cand.Count == 0) return;
            int sid = Rng.WPick(cand); var p = P(sid); shots[sd]++;
            int op = 1 - sd; int gkId = x[op][0]; var gk = gkId >= 0 ? P(gkId) : null;
            float gkF = gk != null ? Clamp(1.25f - (Eff(gk, "GK") - 60) / 80f, .7f, 1.3f) : 1.6f;
            if (Rng.Chance(0.112 * Math.Pow(r, 1.4) * (0.85 + 0.3 * (p.ovr - 60) / 35.0) * gkF))
            {
                sot[sd]++; if (sd == 0) hg++; else ag++; p.goals++; p.cGoals++;
                int asId = -1;
                if (Rng.Chance(.72))
                {
                    var ac = new List<(int, float)>();
                    for (int i = 0; i < ids.Length; i++) { int id = ids[i]; if (id < 0 || id == sid) continue; ac.Add((id, sl[i].role == "GK" ? .05f : sl[i].role == "DEF" ? 1 : sl[i].role == "MID" ? 3 : 2)); }
                    if (ac.Count > 0) { asId = Rng.WPick(ac); P(asId).assists++; }
                }
                ev.Add(new MatchEvent { min = min, type = Ev.Goal, side = sd, pid = sid, aid = asId, big = true, text = string.Format(Rng.Pick(GoalT), p.name) + (asId >= 0 ? $", передача {P(asId).name}" : "") });
            }
            else if (Rng.Chance(.4))
            {
                sot[sd]++; if (gk != null) { gk.saves++; sv[gkId] = (sv.TryGetValue(gkId, out var v) ? v : 0) + 1; }
                ev.Add(new MatchEvent { min = min, type = Ev.Save, side = sd, pid = sid, text = string.Format(Rng.Pick(SaveT), p.name, gk != null ? gk.name : "вратарь") });
            }
            else if (Rng.Chance(.35))
                ev.Add(new MatchEvent { min = min, type = Ev.Miss, side = sd, pid = sid, text = string.Format(Rng.Pick(MissT), p.name) });
        }

        void SendOff(int sd, int i, int id, string text)
        {
            x[sd][i] = -1; red.Add(id); off[id] = min;
            ev.Add(new MatchEvent { min = min, type = Ev.Red, side = sd, pid = id, big = true, text = text });
        }

        void Card(int sd)
        {
            var ids = x[sd]; var sl = s[sd]; var c = new List<(int, float)>();
            for (int i = 0; i < ids.Length; i++) { if (ids[i] < 0 || sl[i].role == "GK") continue; c.Add((i, sl[i].role == "DEF" ? 3 : sl[i].role == "MID" ? 2 : 1)); }
            if (c.Count == 0) return;
            int idx = Rng.WPick(c), id = ids[idx]; var p = P(id);
            if (Rng.Chance(.04)) { SendOff(sd, idx, id, $"Прямая красная карточка: {p.name}"); return; }
            yc[id] = (yc.TryGetValue(id, out var n) ? n : 0) + 1; p.yc++;
            if (yc[id] >= 2) SendOff(sd, idx, id, $"Вторая жёлтая — {p.name} удалён");
            else ev.Add(new MatchEvent { min = min, type = Ev.Yellow, side = sd, pid = id, text = $"Жёлтая карточка: {p.name}" });
        }

        void AwardPen(int sd)
        {
            ev.Add(new MatchEvent { min = min, type = Ev.Penalty, side = sd, big = true, text = $"ПЕНАЛЬТИ в ворота {C.T(Team(1 - sd)).name}!" });
            pendPen = sd;
        }

        void TakePen()
        {
            int sd = pendPen; pendPen = -1; var ids = x[sd]; var sl = s[sd]; int tk = -1; float tv = -1;
            for (int i = 0; i < ids.Length; i++)
            {
                int id = ids[i]; if (id < 0 || sl[i].role == "GK") continue;
                float v = P(id).ovr + (sl[i].role == "FWD" ? 3 : sl[i].role == "MID" ? 1 : -4); if (v > tv) { tv = v; tk = id; }
            }
            if (tk < 0) return;
            var p = P(tk); int gkId = x[1 - sd][0]; var gk = gkId >= 0 ? P(gkId) : null; shots[sd]++;
            float pr = Clamp(.76f + (p.ovr - 75) * .006f - (gk != null ? (gk.ovr - 75) * .005f : -.2f), .55f, .93f);
            if (Rng.F() < pr)
            {
                sot[sd]++; if (sd == 0) hg++; else ag++; p.goals++; p.cGoals++;
                ev.Add(new MatchEvent { min = min, type = Ev.Goal, side = sd, pid = tk, big = true, text = $"{p.name} реализует пенальти" });
            }
            else
            {
                if (gk != null) { gk.saves++; sv[gkId] = (sv.TryGetValue(gkId, out var v) ? v : 0) + 1; }
                ev.Add(new MatchEvent { min = min, type = Ev.PenMiss, side = sd, pid = tk, big = true, text = gk != null ? $"{gk.name} отбивает пенальти! Не забил {p.name}" : $"{p.name} не забивает пенальти" });
            }
        }

        void Shootout()
        {
            var tk = new List<Player>[2]; var gk = new Player[2];
            for (int sd = 0; sd < 2; sd++)
            {
                tk[sd] = x[sd].Where(id => id >= 0).Select(P).OrderByDescending(p => p.ovr + (p.pos == "FWD" ? 4 : p.pos == "MID" ? 2 : p.pos == "GK" ? -30 : 0)).ToList();
                gk[sd] = x[sd][0] >= 0 ? P(x[sd][0]) : null;
                if (tk[sd].Count == 0) tk[sd].Add(P(C.T(Team(sd)).squad[0]));
            }
            int[] sc = new int[2]; int kick = 0;
            Func<int, bool> shoot = sd =>
            {
                var p = tk[sd][kick % tk[sd].Count]; var g = gk[1 - sd];
                float pr = Clamp(.76f + (p.ovr - 75) * .006f - (g != null ? (g.ovr - 75) * .005f : -.2f), .55f, .92f);
                return Rng.F() < pr;
            };
            for (kick = 0; kick < 5; kick++)
            {
                for (int sd = 0; sd < 2; sd++) { if (shoot(sd)) sc[sd]++; }
                int left = 4 - kick; if (Math.Abs(sc[0] - sc[1]) > left) { kick++; break; }
            }
            int guard = 0;
            while (sc[0] == sc[1] && guard++ < 30) { bool a = shoot(0), b = shoot(1); if (a) sc[0]++; if (b) sc[1]++; kick++; }
            if (sc[0] == sc[1]) sc[Rng.I(0, 1)]++;
            psH = sc[0]; psA = sc[1];
            int win = psH > psA ? 0 : 1;
            ev.Add(new MatchEvent { min = 90, type = Ev.Shootout, side = win, big = true, text = $"Серия пенальти {psH}:{psA} — дальше проходит {C.T(Team(win)).name}" });
        }

        void Fatigue()
        {
            for (int sd = 0; sd < 2; sd++)
            {
                float mult = Ref.Tactic(tac[sd]).f;
                for (int i = 0; i < x[sd].Length; i++)
                {
                    int id = x[sd][i]; if (id < 0) continue; var p = P(id);
                    float d = .27f * mult * (p.age >= 31 ? 1.15f : p.age <= 22 ? .92f : 1f) * Rng.Range(.85f, 1.15f);
                    if (s[sd][i].role == "GK") d *= .35f;
                    p.fit = Math.Max(15, p.fit - d);
                }
            }
        }

        void Injuries()
        {
            for (int sd = 0; sd < 2; sd++)
            {
                float mult = Ref.Tactic(tac[sd]).f;
                for (int i = 0; i < x[sd].Length; i++)
                {
                    int id = x[sd][i]; if (id < 0) continue; var p = P(id);
                    double pm = .00022 * (1 + Math.Max(0, 75 - p.fit) / 18.0) * (p.age >= 32 ? 1.3 : 1);
                    if (Rng.Chance(pm * mult))
                    {
                        int dur = Rng.Chance(.12) ? Rng.I(6, 14) : Rng.I(1, 4); p.inj = dur + 1;
                        ev.Add(new MatchEvent { min = min, type = Ev.Injury, side = sd, pid = id, text = $"Травма: {p.name} пропустит {dur} {Career.Plural(dur, "тур", "тура", "туров")}" });
                        int best = BestBench(sd, s[sd][i].role);
                        if (best >= 0 && subs[sd] < 5) DoSub(sd, i, best, true); else { off[id] = min; x[sd][i] = -1; }
                    }
                }
            }
        }

        int BestBench(int sd, string role)
        {
            int best = -1; float bv = -1;
            foreach (var id in bench[sd]) { float v = Eff(P(id), role); if (v > bv) { bv = v; best = id; } }
            return best;
        }

        public bool DoSub(int sd, int slot, int inId, bool forced = false)
        {
            int outId = x[sd][slot]; if (outId < 0 || subs[sd] >= 5) return false;
            x[sd][slot] = inId; bench[sd].Remove(inId); subs[sd]++; played.Add(inId); off[outId] = min; on[inId] = min;
            ev.Add(new MatchEvent { min = min, type = Ev.Sub, side = sd, pid = inId, text = $"{(forced ? "Вынужденная замена" : "Замена")}: {P(inId).name} вместо {P(outId).name}" });
            return true;
        }

        void AiSubs(int sd)
        {
            if (min < 55 || subs[sd] >= 5) return;
            if (Rng.F() > (min > 75 ? .25f : .12f)) return;
            int worst = -1; float wf = 999;
            for (int i = 0; i < x[sd].Length; i++) { int id = x[sd][i]; if (id < 0 || s[sd][i].role == "GK") continue; float f = P(id).fit; if (f < wf) { wf = f; worst = i; } }
            if (worst < 0 || wf > (min > 75 ? 74 : 64)) return;
            string role = s[sd][worst].role; int best = BestBench(sd, role);
            if (best >= 0 && Eff(P(best), role) > Eff(P(x[sd][worst]), role) * .95f) DoSub(sd, worst, best);
        }

        public Dictionary<int, float> Ratings()
        {
            var R = new Dictionary<int, float>(); var gB = new Dictionary<int, int>(); var aB = new Dictionary<int, int>();
            foreach (var e in ev) if (e.type == Ev.Goal) { gB[e.pid] = (gB.TryGetValue(e.pid, out var g) ? g : 0) + 1; if (e.aid >= 0) aB[e.aid] = (aB.TryGetValue(e.aid, out var a) ? a : 0) + 1; }
            foreach (var id in played)
            {
                var p = P(id); int sd = sideOf.TryGetValue(id, out var ss) ? ss : 0;
                int gf = sd == 0 ? hg : ag, ga = sd == 0 ? ag : hg; float res = gf > ga ? .35f : gf < ga ? -.35f : 0;
                int o = on.TryGetValue(id, out var oo) ? oo : 0, f = off.TryGetValue(id, out var ff) ? ff : 90; int mins = Math.Max(1, f - o);
                gB.TryGetValue(id, out var gs); aB.TryGetValue(id, out var asn);
                float r = 7f + res + Rng.Range(-.45f, .45f) + (p.ovr - 74) * .02f + gs * (p.pos == "DEF" ? 1.2f : 1f) + asn * .6f;
                if (p.pos == "GK") r += (sv.TryGetValue(id, out var svn) ? svn : 0) * .18f + (ga == 0 ? .7f : -.3f * ga);
                else if (p.pos == "DEF") r += ga == 0 ? .45f : -.22f * ga;
                else if (p.pos == "MID") r += (ga == 0 ? .15f : -.08f * ga) + gf * .08f;
                else { r += gf * .1f; if (gs == 0) r -= .25f; }
                r -= (yc.TryGetValue(id, out var yy) ? yy : 0) * .25f; if (red.Contains(id)) r -= 1.3f;
                float w = Math.Min(1f, mins / 60f); r = 6.3f + (r - 6.3f) * w;
                R[id] = Clamp((float)Math.Round(r * 10) / 10f, 3, 10);
            }
            return R;
        }

        static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
    }
}
