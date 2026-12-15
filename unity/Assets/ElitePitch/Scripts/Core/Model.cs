// Elite Pitch — данные игры (без зависимостей от Unity, чтобы ядро можно было тестировать отдельно)
using System;
using System.Collections.Generic;

namespace ElitePitch.Core
{
    // ---------- исходный мир из world.json ----------
    [Serializable] public class WPlayer { public string n; public string p; public int o; public int a; public int pt; public string np; }
    [Serializable] public class WTeam { public string n; public string c; public float b; public string lg; public string f; public int[] sq; public string conf; public string cn; }
    [Serializable] public class WQ { public string lg; public int[] pos; }
    [Serializable] public class WCont { public string id; public string n; public string sh; public string c1; public string c2; public WQ[] q; public float[] pr; }
    [Serializable] public class WLegend { public string n; public string p; public int o; public string np; public int sp; }
    [Serializable] public class WLeague { public string id; public string n; public string cn; public string code; public string grp; public int tier; public string c1; public string c2; public int cyc; public int down; public string sub; public int[] t; }
    [Serializable] public class WCup { public string id; public string n; public string sh; public string[] lg; public float f0; public float f1; public string c1; public string c2; public float pz; }
    [Serializable] public class WorldData { public WLeague[] leagues; public WTeam[] teams; public WPlayer[] players; public WCup[] cups; public WCont[] conts; public WLegend[] legends; }

    // ---------- состояние карьеры (сохраняется целиком) ----------
    [Serializable]
    public class Player
    {
        public int id; public string name; public string pos; public int ovr; public int age; public int pot; public string np;
        public int team = -1; public float fit = 100; public int inj; public int num; public int mor = 75;
        public int goals, assists, apps, yc, saves; public float rs; public int rn;      // текущий сезон
        public int cGoals, cApps;                                                      // карьера
        public bool legend, special;                                                   // легенда из пака, синяя карта
        public float Rating => rn > 0 ? rs / rn : 0f;
    }

    [Serializable]
    public class Team
    {
        public int id; public string name; public string color; public float budget; public string league;
        public string form = "4-3-3"; public string tactic = "Сбалансированная";
        public List<int> squad = new List<int>();
        public List<int> xi = new List<int>();
        public string conf = ""; public string country = "";   // для гостей Клубного ЧМ
        public bool Guest => league == "guest";
    }

    [Serializable]
    public class League
    {
        public string id; public string name; public string country; public string code; public string grp; public int tier;
        public string c1; public string c2; public int cyc = 2; public int down; public string sub = "";
        public List<int> teams = new List<int>();
    }

    [Serializable]
    public class CupDef { public string id; public string name; public string shortName; public List<string> lg = new List<string>(); public float f0, f1; public string c1, c2; public float pz; }

    [Serializable]
    public class Fixture
    {
        public int h, a; public bool played; public int hg, ag;
        public string scorers = "";   // только для матчей игрока: «12'|0|Имя;…»
        public int w = -1;            // победитель (для кубков)
        public string ps = "";        // счёт серии пенальти
    }

    [Serializable]
    public class LeagueState { public string id; public List<Round> sched = new List<Round>(); public int round; public List<Row> table = new List<Row>(); }

    [Serializable]
    public class CupRound { public string name; public List<Fixture> fx = new List<Fixture>(); public List<int> byes = new List<int>(); public bool done; }

    [Serializable]
    public class CupState
    {
        public string id; public string name; public string shortName; public string c1, c2; public float pz;
        public List<int> alive = new List<int>(); public List<CupRound> rounds = new List<CupRound>();
        public int total; public int winner = -1;
        public CupRound Cur => rounds.Count > 0 && !rounds[rounds.Count - 1].done ? rounds[rounds.Count - 1] : null;
    }

    [Serializable] public class ContDef { public string id, name, shortName, c1, c2; public List<WQ> q = new List<WQ>(); public float[] pr; }

    [Serializable] public class Group { public string name; public List<int> teams = new List<int>(); public List<Row> table = new List<Row>(); }

    [Serializable]
    public class ContState
    {
        public string id, name, shortName, c1, c2; public float[] pr; public string mode = "lp";   // lp — общий этап, grp — группы
        public int md; public List<int> teams = new List<int>(); public List<Row> table = new List<Row>(); public List<Group> groups = new List<Group>();
        public List<CupRound> lp = new List<CupRound>(); public List<CupRound> ko = new List<CupRound>(); public int winner = -1; public int year;
        public CupRound KoCur => ko.Count > 0 && !ko[ko.Count - 1].done ? ko[ko.Count - 1] : null;
        public bool Has(int t) => teams.Contains(t);
    }

    [Serializable] public class ContWin { public int season; public string id; public int team; }
    [Serializable] public class LgOrder { public string lid; public List<int> order = new List<int>(); }
    [Serializable] public class BallonRow { public string name; public string team; public int goals; public float rating; public float score; public int pid; }
    [Serializable] public class Award { public string title; public string name; public string team; public string detail; public int pid = -1; }

    [Serializable] public class Day { public string t = "L"; public int i; public string cup = ""; }   // L — тур лиги, C — раунд кубка

    [Serializable] public class Offer { public int pid; public int team; public float price; }

    [Serializable] public class Round { public List<Fixture> fx = new List<Fixture>(); }

    [Serializable]
    public class Row
    {
        public int id, p, w, d, l, gf, ga, pts; public string form = "";
        public int Gd => gf - ga;
    }

    [Serializable]
    public class SeasonRecord { public string season; public int pos; public int pts; public string champion; public string scorer; }

    [Serializable]
    public class GameState
    {
        public int version = 2;
        public int season = 1;          // 1 = 2026/27
        public int my;                  // id команды игрока
        public string lg;               // id лиги игрока
        public float budget;
        public int trust = 80;
        public List<Player> players = new List<Player>();
        public List<Team> teams = new List<Team>();
        public List<League> leagues = new List<League>();
        public List<string> news = new List<string>();
        public List<string> trophies = new List<string>();
        public List<SeasonRecord> history = new List<SeasonRecord>();
        public List<LeagueState> ls = new List<LeagueState>();
        public List<CupDef> cupDefs = new List<CupDef>();
        public List<CupState> cups = new List<CupState>();
        public List<Day> days = new List<Day>();
        public int day;
        public List<Offer> offers = new List<Offer>();
        public int bought, sold;
        public List<ContDef> contDefs = new List<ContDef>();
        public List<ContState> conts = new List<ContState>();
        public List<ContWin> contWins = new List<ContWin>();
        public List<LgOrder> lastOrder = new List<LgOrder>();
        public List<BallonRow> ballon = new List<BallonRow>();
        public List<string> ballonWinners = new List<string>();
        public List<Award> awards = new List<Award>();
        public List<string> trophyKeys = new List<string>();   // «ключ|название» — новые трофеи для наград в монетах
        public bool seasonDone;
        public int nextId;
        public float ovr0;
        public long savedAt;
    }

    // ---------- справочники ----------
    public struct Slot { public string role; public float x, y; public Slot(string r, float x, float y) { role = r; this.x = x; this.y = y; } }

    public static class Ref
    {
        public static readonly string[] FormNames = { "4-4-2", "4-3-3", "4-2-3-1", "3-5-2", "5-3-2", "4-1-4-1", "3-4-3", "4-5-1" };
        static readonly Dictionary<string, Slot[]> forms = new Dictionary<string, Slot[]>
        {
            {"4-4-2", S("GK",50,90,"DEF",14,71,"DEF",37,75,"DEF",63,75,"DEF",86,71,"MID",14,46,"MID",37,51,"MID",63,51,"MID",86,46,"FWD",37,20,"FWD",63,20)},
            {"4-3-3", S("GK",50,90,"DEF",14,71,"DEF",37,75,"DEF",63,75,"DEF",86,71,"MID",27,51,"MID",50,56,"MID",73,51,"FWD",17,24,"FWD",50,17,"FWD",83,24)},
            {"4-2-3-1", S("GK",50,90,"DEF",14,71,"DEF",37,75,"DEF",63,75,"DEF",86,71,"MID",37,59,"MID",63,59,"MID",16,37,"MID",50,39,"MID",84,37,"FWD",50,16)},
            {"3-5-2", S("GK",50,90,"DEF",27,74,"DEF",50,76,"DEF",73,74,"MID",10,47,"MID",31,53,"MID",50,57,"MID",69,53,"MID",90,47,"FWD",37,20,"FWD",63,20)},
            {"5-3-2", S("GK",50,90,"DEF",9,63,"DEF",29,74,"DEF",50,76,"DEF",71,74,"DEF",91,63,"MID",27,49,"MID",50,53,"MID",73,49,"FWD",37,20,"FWD",63,20)},
            {"4-1-4-1", S("GK",50,90,"DEF",14,71,"DEF",37,75,"DEF",63,75,"DEF",86,71,"MID",50,59,"MID",14,40,"MID",37,44,"MID",63,44,"MID",86,40,"FWD",50,16)},
            {"3-4-3", S("GK",50,90,"DEF",27,74,"DEF",50,76,"DEF",73,74,"MID",11,47,"MID",37,52,"MID",63,52,"MID",89,47,"FWD",17,23,"FWD",50,17,"FWD",83,23)},
            {"4-5-1", S("GK",50,90,"DEF",14,71,"DEF",37,75,"DEF",63,75,"DEF",86,71,"MID",11,43,"MID",31,49,"MID",50,54,"MID",69,49,"MID",89,43,"FWD",50,16)},
        };
        static Slot[] S(params object[] a) { var r = new Slot[a.Length / 3]; for (int i = 0; i < r.Length; i++) r[i] = new Slot((string)a[i * 3], Convert.ToSingle(a[i * 3 + 1]), Convert.ToSingle(a[i * 3 + 2])); return r; }
        public static Slot[] Form(string f) => forms.TryGetValue(f ?? "", out var s) ? s : forms["4-3-3"];

        public struct Tact { public float a, d, f; public string desc; public Tact(float a, float d, float f, string desc) { this.a = a; this.d = d; this.f = f; this.desc = desc; } }
        public static readonly string[] TacticNames = { "Сбалансированная", "Атакующая", "Оборонительная", "Контратака", "Высокий прессинг" };
        public static Tact Tactic(string t)
        {
            switch (t)
            {
                case "Атакующая": return new Tact(1.07f, .95f, 1.12f, "Больше людей в атаке. Чаще забиваете, но открываетесь сзади.");
                case "Оборонительная": return new Tact(.93f, 1.07f, .9f, "Низкий блок. Мало пропускаете, игроки меньше устают.");
                case "Контратака": return new Tact(1f, 1.03f, 1.04f, "Отдаёте мяч и бьёте на скорости.");
                case "Высокий прессинг": return new Tact(1.05f, 1.02f, 1.3f, "Отбор у чужих ворот, но игроки быстро выдыхаются.");
                default: return new Tact(1f, 1f, 1f, "Баланс атаки и обороны. Подходит на любой матч.");
            }
        }

        // веса ролей: атака, оборона, середина
        public static void RoleW(string r, out float a, out float d, out float m)
        {
            switch (r) { case "GK": a = 0; d = 1.3f; m = 0; break; case "DEF": a = .12f; d = 1; m = .2f; break; case "MID": a = .55f; d = .35f; m = 1; break; default: a = 1; d = .05f; m = .25f; break; }
        }
        public static float PosFactor(string pp, string role)
        {
            if (pp == role) return 1; if (pp == "GK" || role == "GK") return .4f;
            string k = pp + role; if (k == "MIDFWD" || k == "FWDMID") return .92f; if (k == "DEFMID" || k == "MIDDEF") return .88f; return .74f;
        }
        public static int PosOrder(string p) => p == "GK" ? 0 : p == "DEF" ? 1 : p == "MID" ? 2 : 3;
        public static string PosRu(string p) => p == "GK" ? "ВР" : p == "DEF" ? "ЗЩ" : p == "MID" ? "ПЗ" : "НП";
        public static readonly string[] Months = { "янв", "фев", "мар", "апр", "мая", "июн", "июл", "авг", "сен", "окт", "ноя", "дек" };
    }

    public static class Rng
    {
        public static Random R = new Random();
        public static float F() => (float)R.NextDouble();
        public static int I(int a, int b) => R.Next(a, b + 1);          // включительно
        public static float Range(float a, float b) => a + (b - a) * F();
        public static bool Chance(double p) => R.NextDouble() < p;
        public static T Pick<T>(IList<T> l) => l[R.Next(l.Count)];
        public static int WPick(List<(int id, float w)> c)
        {
            float s = 0; foreach (var x in c) s += x.w; float r = F() * s;
            foreach (var x in c) { r -= x.w; if (r <= 0) return x.id; }
            return c[c.Count - 1].id;
        }
        public static void Shuffle<T>(IList<T> l) { for (int i = l.Count - 1; i > 0; i--) { int j = R.Next(i + 1); var t = l[i]; l[i] = l[j]; l[j] = t; } }
    }
}
