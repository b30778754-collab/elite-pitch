// Elite Pitch — аккаунт игрока: монеты, открытые команды, инвентарь, промокоды (общие для всех карьер)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ElitePitch.Core
{
    [Serializable] public class MadeCode { public string code; public string desc; public string until = ""; }

    [Serializable]
    public class Account
    {
        public int coins = 300;
        public List<string> open = new List<string>();      // открытые команды
        public List<string> won = new List<string>();       // ключи трофеев, за которые уже получены монеты
        public List<string> used = new List<string>();      // применённые промокоды
        public bool dev;
        public List<int> legInv = new List<int>();          // легенды в инвентаре (индексы)
        public int bar, trust;
        public List<MadeCode> made = new List<MadeCode>();
    }

    public class PromoResult
    {
        public bool ok; public string msg;
        public int coins; public string team; public bool nt; public int packs, bars, trusts; public bool random;
    }

    public static class Shop
    {
        public const int PackPrice = 200, TrustPrice = 90, BarPrice = 60, BoxPrice = 300;
        public const string DevCode = "RAMZAN";

        public static int TeamPrice(int rating) => rating <= 72 ? 0 : rating <= 75 ? 40 : rating <= 78 ? 90 : rating <= 80 ? 150 : rating <= 82 ? 250 : rating <= 84 ? 400 : rating <= 85 ? 550 : 700;

        public static readonly string[] BoxPool = { "Реал Мадрид", "Арсенал", "Манчестер Сити", "Ливерпуль", "Бавария", "ПСЖ", "Барселона", "Интер", "Атлетико Мадрид", "Наполи",
            "Челси", "Манчестер Юнайтед", "Тоттенхэм", "Ньюкасл", "Астон Вилла", "Милан", "Ювентус", "Аталанта", "Рома", "Боруссия Дортмунд", "Байер Леверкузен",
            "Айнтрахт Франкфурт", "Марсель", "Атлетик Бильбао", "Вильярреал" };

        static readonly string[] Lucky = { "Реал Мадрид", "Барселона", "Бавария", "Ливерпуль", "Арсенал", "ПСЖ", "Интер", "Наполи", "Атлетико Мадрид" };

        public static int TrophyReward(string key, GameState s)
        {
            var parts = key.Split(':'); string k = parts[0], id = parts.Length > 1 ? parts[1] : "";
            if (k == "lg") { var l = s.leagues.FirstOrDefault(x => x.id == id); if (l == null) return 50; return l.tier == 2 ? 40 : l.grp == "eu" ? 150 : l.id == "rpl" ? 100 : 60; }
            if (k == "dc") { var d = s.cupDefs.FirstOrDefault(x => x.id == id); return d != null && d.lg.Any(x => new[] { "epl", "laliga", "seriea", "bundes", "ligue1" }.Contains(x)) ? 70 : 50; }
            if (k == "cup") return id == "ucl" ? 300 : id == "uel" || id == "acl" ? 150 : 100;
            if (k == "cwc") return 400;
            return 50;
        }

        public static int RollLegend(WLegend[] legs, Random r)
        {
            var special = Enumerable.Range(0, legs.Length).Where(i => legs[i].sp == 1).ToList();
            if (special.Count > 0 && r.NextDouble() < .03) return special[r.Next(special.Count)];
            double sum = 0; var w = new double[legs.Length];
            for (int i = 0; i < legs.Length; i++) { w[i] = legs[i].sp == 1 ? 0 : Math.Pow(97 - legs[i].o, 2.2); sum += w[i]; }
            double x = r.NextDouble() * sum;
            for (int i = 0; i < legs.Length; i++) { x -= w[i]; if (x <= 0) return i; }
            return 0;
        }

        // ---------- подпись промокодов (совместимо с браузерной версией) ----------
        const string PSEC = "sfm-ramzan-2026";
        static readonly DateTime Exp0 = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        static string B36(ulong v)
        {
            const string d = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ"; if (v == 0) return "0";
            var sb = new StringBuilder(); while (v > 0) { sb.Insert(0, d[(int)(v % 36)]); v /= 36; } return sb.ToString();
        }
        public static string Sig(string s)
        {
            uint h = 2166136261;
            foreach (char c in PSEC + "|" + s) { h ^= c; unchecked { h *= 16777619; } }
            var r = B36(h).PadLeft(5, '0'); return r.Substring(r.Length - 5);
        }
        public static string THash(string k)
        {
            int h = 7; unchecked { foreach (char c in k) h = h * 31 + c; }
            long a = Math.Abs((long)h); return B36((ulong)a).Substring(0, Math.Min(6, B36((ulong)a).Length));
        }
        public static int ExpDays(DateTime d) => (int)Math.Round((new DateTime(d.Year, d.Month, d.Day, 0, 0, 0, DateTimeKind.Utc) - Exp0).TotalDays);
        public static string FmtExp(int n) { var d = Exp0.AddDays(n); return $"{d.Day:00}.{d.Month:00}.{d.Year}"; }

        public static string Make(string word, char type, string val, int untilDays, IEnumerable<string> teamNames)
        {
            word = new string((word ?? "").ToUpperInvariant().Where(ch => (ch >= 'A' && ch <= 'Z') || (ch >= '0' && ch <= '9')).ToArray());
            if (word.Length > 12) word = word.Substring(0, 12); if (word.Length < 2) return null;
            string pl;
            if (type == 'C') { if (!int.TryParse(val, out var c)) return null; pl = "C" + Math.Max(1, Math.Min(99999, c)); }
            else if (type == 'T') { if (!teamNames.Contains(val)) return null; pl = "T" + THash(val); }
            else { if (!int.TryParse(val, out var n)) n = 1; pl = type.ToString() + Math.Max(1, Math.Min(9, n)); }
            string ex = untilDays >= 0 ? "-X" + B36((ulong)untilDays) : "";
            return $"{word}-{pl}{ex}-{Sig(word + "-" + pl + ex)}";
        }

        public static PromoResult Apply(Account a, string raw, IEnumerable<string> teamNames, DateTime nowUtc)
        {
            var up = (raw ?? "").Trim().ToUpperInvariant();
            if (up.Length == 0) return new PromoResult { msg = "Введите промокод" };
            if (up == DevCode) { a.dev = true; return new PromoResult { ok = true, msg = "Режим разработчика включён: все команды открыты, можно создавать промокоды" }; }
            if (a.used.Contains(up)) return new PromoResult { msg = "Этот промокод уже использован" };
            PromoResult r = null;
            switch (up)
            {
                case "SFM2026": r = new PromoResult { coins = 150, msg = "Подарок к запуску: +150 монет" }; break;
                case "BISHKEK": r = new PromoResult { coins = 100, msg = "Привет из Бишкека: +100 монет" }; break;
                case "GOLDENBALL": r = new PromoResult { coins = 250, msg = "Золотой мяч: +250 монет" }; break;
                case "KYRGYZSTAN": r = new PromoResult { coins = 120, msg = "Вперёд, Кыргызстан! +120 монет" }; break;
                case "REALMADRID": r = new PromoResult { team = "Реал Мадрид" }; break;
                case "BARCA": r = new PromoResult { team = "Барселона" }; break;
                case "CITIZENS": r = new PromoResult { team = "Манчестер Сити" }; break;
                case "SELECAO": r = new PromoResult { team = "Бразилия", nt = true }; break;
                case "LUCKY": case "PENALTY": r = new PromoResult { team = Lucky[new Random().Next(Lucky.Length)], random = true }; break;
            }
            if (r == null)
            {
                var parts = up.Split('-');
                if (parts.Length < 3 || parts.Length > 4) return new PromoResult { msg = "Такого промокода нет" };
                string word = parts[0], pl = parts[1], ex = parts.Length == 4 ? "-" + parts[2] : "", sig = parts[parts.Length - 1];
                if (Sig(word + "-" + pl + ex) != sig) return new PromoResult { msg = "Такого промокода нет" };
                if (ex != "")
                {
                    int n = (int)Convert.ToInt64(FromB36(ex.Substring(2)));
                    if (ExpDays(nowUtc) > n) return new PromoResult { msg = $"Срок действия промокода истёк {FmtExp(n)}" };
                }
                string v = pl.Substring(1);
                switch (pl[0])
                {
                    case 'C': r = new PromoResult { coins = int.Parse(v), msg = $"+{v} монет" }; break;
                    case 'T': var name = teamNames.FirstOrDefault(t => THash(t) == v); if (name == null) return new PromoResult { msg = "Эта команда пока недоступна в этой версии" }; r = new PromoResult { team = name }; break;
                    case 'P': r = new PromoResult { packs = int.Parse(v), msg = $"Паки звёзд ×{v}" }; break;
                    case 'E': r = new PromoResult { bars = int.Parse(v), msg = $"Энергетические батончики ×{v}" }; break;
                    case 'D': r = new PromoResult { trusts = int.Parse(v), msg = $"Доверие руководства ×{v}" }; break;
                    default: return new PromoResult { msg = "Такого промокода нет" };
                }
            }
            r.ok = true; a.used.Add(up);
            a.coins += r.coins; a.bar += r.bars; a.trust += r.trusts;
            if (r.team != null)
            {
                string key = r.nt ? "nt:" + r.team : r.team;
                if (!a.open.Contains(key)) a.open.Add(key);
                r.msg = r.nt ? $"Открыта сборная «{r.team}» (карьера сборных появится в следующей версии)" : $"Открыта команда «{r.team}»" + (r.random ? " — повезло!" : "");
            }
            return r;
        }

        static long FromB36(string s) { long v = 0; foreach (var ch in s) { int d = char.IsDigit(ch) ? ch - '0' : ch - 'A' + 10; v = v * 36 + d; } return v; }
    }
}
