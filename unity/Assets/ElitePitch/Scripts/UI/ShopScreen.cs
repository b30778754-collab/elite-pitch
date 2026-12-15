// Elite Pitch — магазин, инвентарь, промокоды и режим разработчика
using System;
using System.Collections.Generic;
using System.Linq;
using ElitePitch.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElitePitch.UI
{
    public class ShopScreen : Page
    {
        readonly Func<Page> back; string tab;
        VisualElement body, coinsHost;
        Account A => App.I.Acc;
        WLegend[] Legs => App.I.World.legends ?? new WLegend[0];

        public ShopScreen(Func<Page> back, string tab = "shop") { this.back = back; this.tab = tab; }

        public override void Build(VisualElement r)
        {
            var top = U.E(r, "top");
            var bk = U.E(top, "icon-btn"); U.L(bk, "‹", "btn-label"); U.Tap(bk, () => Back());
            var tt = U.E(top, "grow"); tt.style.marginLeft = 24; U.L(tt, "Elite Pitch", "top-sub"); U.L(tt, "Магазин", "top-name");
            coinsHost = U.E(top);
            var chips = U.E(r, "chips pad"); chips.style.paddingTop = 24;
            var tabs = new List<(string, string)> { ("shop", "Товары"), ("inv", "Инвентарь"), ("promo", "Промокод") };
            if (A.dev) tabs.Add(("dev", "Разработчик"));
            foreach (var (id, name) in tabs) { var i = id; U.Chip(chips, name, tab == id, () => { tab = i; App.I.Show(new ShopScreen(back, i)); }); }
            var sc = U.Scroll(r); body = U.E(sc.contentContainer, "pad"); U.Space(body, 10);
            Refresh();
            switch (tab) { case "inv": Inventory(); break; case "promo": Promo(); break; case "dev": Dev(); break; default: Items(); break; }
            U.Space(body, 60);
        }

        void Refresh() { coinsHost.Clear(); App.CoinPill(coinsHost, A.coins, null); }

        // ---------- товары ----------
        void Items()
        {
            Item("Пак звёзд", Shop.PackPrice, "Одна случайная легенда 2000–2014 годов: от Аршавина до Роналдо и Зидана. С шансом 3% — особая синяя карта Месси, Роналду или Неймара.", "#F2C230", OpenPack);
            Item("Бокс", Shop.BoxPrice, "Открывает случайную закрытую команду с рейтингом 80 и выше. Может выпасть даже Реал или Бавария.", "#58A0E8", OpenBox);
            Item("Энергетический батончик", Shop.BarPrice, "Восстанавливает всю энергию состава до 100%. Травмы не лечит.", "#3CC173", () => { if (Pay(Shop.BarPrice)) { A.bar++; App.I.SaveAcc(); App.I.Toast("Батончик в инвентаре"); Rebuild(); } });
            Item("Доверие руководства", Shop.TrustPrice, "+25% доверия в текущей карьере. Спасёт после неудачной серии.", "#EB5A50", () => { if (Pay(Shop.TrustPrice)) { A.trust++; App.I.SaveAcc(); App.I.Toast("Доверие в инвентаре"); Rebuild(); } });
            U.L(body, "Монеты даются за первые победы в турнирах, а также по промокодам.", "t-sm wrap mid").style.marginTop = 10;
        }

        void Item(string name, int price, string desc, string color, Action buy)
        {
            var card = U.E(body, "card");
            var row = U.E(card, "row");
            var ico = U.E(row, "center"); ico.style.width = 120; ico.style.height = 120; ico.style.borderTopLeftRadius = ico.style.borderTopRightRadius = ico.style.borderBottomLeftRadius = ico.style.borderBottomRightRadius = 28;
            ico.style.backgroundColor = Gfx.Hex(color, .18f); var ic = U.E(ico); ic.style.width = 64; ic.style.height = 64; ic.style.borderTopLeftRadius = ic.style.borderTopRightRadius = ic.style.borderBottomLeftRadius = ic.style.borderBottomRightRadius = 16; ic.style.backgroundColor = Gfx.Hex(color); ic.style.rotate = new Rotate(45);
            var info = U.E(row, "grow"); info.style.marginLeft = 28; U.L(info, name, "h3"); U.L(info, desc, "t-sm wrap");
            var br = U.E(card, "row"); br.style.marginTop = 22;
            var b = U.E(br, "btn btn-gold btn-sm grow"); App.Coin(b, 44).style.marginRight = 14; U.L(b, $"Купить за {price}", "btn-label"); U.Tap(b, buy);
            b.SetEnabled(true); if (A.coins < price) b.style.opacity = .55f;
        }

        bool Pay(int price)
        {
            if (A.coins < price) { App.I.Toast($"Не хватает монет: нужно {price}, у вас {A.coins}"); return false; }
            A.coins -= price; App.I.SaveAcc(); return true;
        }

        void Rebuild() => App.I.Show(new ShopScreen(back, tab));

        void OpenPack()
        {
            if (Legs.Length == 0 || !Pay(Shop.PackPrice)) return;
            int i = Shop.RollLegend(Legs, new System.Random()); A.legInv.Add(i); App.I.SaveAcc();
            ShowCard(i, "Новая легенда!", "Карта в инвентаре — добавьте её в команду, когда будете в карьере.");
        }

        public static void ShowCard(int i, string title, string hint)
        {
            var L = App.I.World.legends[i];
            App.I.Modal(s =>
            {
                U.L(s, title, "h2 mid gap");
                var card = U.E(s, "lcard" + (L.sp == 1 ? " blue" : ""));
                card.style.backgroundImage = new StyleBackground(L.sp == 1 ? Gfx.Gradient("#5BA8FF", "#0B2A6B") : Gfx.Gradient("#FFE48A", "#9C6E08"));
                U.LC(card, L.o.ToString(), "lc-ovr"); U.LB(card, Ref.PosRu(L.p), "lc-pos");
                var av = U.E(card, "lc-ava"); U.LC(av, Ini(L.n), "lc-ini");
                U.LC(card, L.n, "lc-name"); U.L(card, L.sp == 1 ? "Особая синяя карта" : "Легенда 2000–2014", "lc-sub");
                card.schedule.Execute(() => card.AddToClassList("in")).StartingIn(60);
                U.L(s, hint, "t-sm wrap mid gap");
                U.Btn(s, "Отлично!", () => App.I.CloseModal(), "btn-gold");
                if (L.sp == 1) App.I.Sfx.Trophy(); else App.I.Sfx.Win();
            });
        }

        static string Ini(string n) { var p = n.Split(' '); return p.Length >= 2 ? $"{p[0][0]}{p[p.Length - 1][0]}" : n.Substring(0, Math.Min(2, n.Length)); }

        void OpenBox()
        {
            var w = App.I.World;
            var pool = Shop.BoxPool.Where(n => !A.open.Contains(n) && w.teams.Any(t => t.n == n)).ToList();
            if (pool.Count == 0) { App.I.Toast("Все команды из бокса уже открыты!"); return; }
            if (!Pay(Shop.BoxPrice)) return;
            var name = pool[new System.Random().Next(pool.Count)]; A.open.Add(name); App.I.SaveAcc();
            var t = w.teams.First(x => x.n == name);
            App.I.Modal(s =>
            {
                U.L(s, "Из бокса выпала команда", "t-sm gold mid");
                var c = U.E(s, "center gap"); var cr = U.Crest(c, new Team { name = t.n, color = t.c }, 200); cr.AddToClassList("pop"); cr.schedule.Execute(() => cr.AddToClassList("in")).StartingIn(60);
                U.L(s, t.n, "h1 mid wrap");
                U.L(s, "Теперь её можно выбрать в новой карьере.", "t-sm mid gap");
                U.Btn(s, "Отлично!", () => { App.I.CloseModal(); Rebuild(); }, "btn-gold");
                App.I.Sfx.Trophy();
            });
        }

        // ---------- инвентарь ----------
        void Inventory()
        {
            var C = App.I.C; bool inCareer = C != null;
            if (!inCareer) U.L(body, "Использовать предметы можно во время карьеры: продолжите или начните её.", "t-sm wrap gap");
            if (A.bar > 0) InvRow($"Энергетический батончик ×{A.bar}", "Вся энергия состава — 100%", "Использовать", inCareer, () => { A.bar--; C.UseBar(); App.I.SaveAcc(); App.I.Save(); App.I.Toast("Состав полон сил!"); Rebuild(); });
            if (A.trust > 0) InvRow($"Доверие руководства ×{A.trust}", "+25% доверия", "Использовать", inCareer, () => { A.trust--; C.UseTrust(); App.I.SaveAcc(); App.I.Save(); App.I.Toast($"Доверие: {C.S.trust}%"); Rebuild(); });
            var legs = A.legInv.ToList();
            if (legs.Count > 0) U.L(body, $"Легенды ({legs.Count})", "h3 gap-s").style.marginTop = 10;
            foreach (var g in legs.GroupBy(x => x))
            {
                var L = Legs[g.Key]; int idx = g.Key;
                var card = U.E(body, "card row"); card.style.paddingTop = card.style.paddingBottom = 22;
                var o = U.E(card, "ovr hi"); if (L.sp == 1) o.style.backgroundColor = Gfx.Hex("#5BA8FF"); U.L(o, L.o.ToString(), "ovr-l");
                var info = U.E(card, "grow"); info.style.marginLeft = 24; U.LB(info, L.n + (g.Count() > 1 ? $" ×{g.Count()}" : ""), "ell"); U.L(info, Ref.PosRu(L.p) + (L.sp == 1 ? " · синяя карта" : " · легенда"), "t-xs");
                var b = U.Btn(card, "В команду", () =>
                {
                    if (!inCareer) { App.I.Toast("Сначала начните или продолжите карьеру"); return; }
                    var err = C.AddLegend(L); if (err != null) { App.I.Toast(err); return; }
                    A.legInv.Remove(idx); App.I.SaveAcc(); App.I.Save(); App.I.Toast($"{L.n} в команде — он на скамейке, поставьте его в состав"); Rebuild();
                }, "btn-sm"); b.style.marginBottom = 0;
                U.Tap(info, () => ShowCard(idx, L.n, "Легенда из пака"));
            }
            if (A.bar == 0 && A.trust == 0 && legs.Count == 0) { var e = U.E(body, "card"); U.L(e, "Инвентарь пуст. Загляните в «Товары».", "t-sm wrap"); }
        }

        void InvRow(string name, string desc, string act, bool can, Action use)
        {
            var card = U.E(body, "card row");
            var info = U.E(card, "grow"); U.LB(info, name, "wrap"); U.L(info, desc, "t-xs");
            var b = U.Btn(card, act, () => { if (!can) { App.I.Toast("Сначала начните или продолжите карьеру"); return; } use(); }, "btn-sm"); b.style.marginBottom = 0;
        }

        // ---------- промокод ----------
        void Promo()
        {
            var card = U.E(body, "card");
            U.L(card, "Введите промокод", "h3 gap-s");
            U.L(card, "Каждый промокод можно ввести один раз. Новые коды публикуются в канале игры.", "t-sm wrap gap");
            var tf = Input(card, "Например, SFM2026");
            var msg = U.L(card, "", "t-sm wrap"); msg.style.marginTop = 12;
            U.Btn(card, "Применить", () =>
            {
                var names = App.I.World.teams.Select(t => t.n);
                var r = Shop.Apply(A, tf.value, names, DateTime.UtcNow);
                if (r.ok && r.packs > 0) for (int k = 0; k < r.packs; k++) A.legInv.Add(Shop.RollLegend(Legs, new System.Random()));
                App.I.SaveAcc();
                msg.text = r.msg ?? ""; msg.style.color = Gfx.Hex(r.ok ? "#3CC173" : "#EB5A50");
                if (r.ok) { App.I.Sfx.Cheer(); Refresh(); tf.value = ""; if (A.dev && tab != "dev") App.I.Later(Rebuild, 900); }
            }, "btn-gold").style.marginTop = 18;
        }

        public static TextField Input(VisualElement parent, string placeholder)
        {
            var tf = new TextField(); tf.AddToClassList("inp"); parent.Add(tf);
            var ph = U.L(tf, placeholder, "inp-ph"); ph.pickingMode = PickingMode.Ignore;
            tf.RegisterValueChangedCallback(e => ph.style.display = string.IsNullOrEmpty(e.newValue) ? DisplayStyle.Flex : DisplayStyle.None);
            U.SetFont(tf, U.Bold);
            return tf;
        }

        // ---------- режим разработчика ----------
        char devType = 'C'; int devDays = -1;
        void Dev()
        {
            var card = U.E(body, "card");
            U.L(card, "Создать промокод", "h3 gap-s");
            U.L(card, "Код подписан секретом игры: он сработает у любого игрока с этой версией, один раз на игрока.", "t-sm wrap gap");
            var word = Input(card, "Слово, например NEWYEAR");
            U.L(card, "Что даёт", "t-sm").style.marginTop = 18;
            var tc = U.E(card, "chips"); var chips = new List<VisualElement>();
            var val = Input(card, "Сколько (число)"); val.value = "250";
            var team = Input(card, "Точное название команды"); team.style.display = DisplayStyle.None;
            foreach (var (t, n) in new[] { ('C', "Монеты"), ('T', "Команда"), ('P', "Пак звёзд"), ('E', "Батончик"), ('D', "Доверие") })
            {
                var tt = t; VisualElement ch = null;
                ch = U.Chip(tc, n, devType == t, () =>
                {
                    devType = tt; foreach (var x in chips) x.RemoveFromClassList("on"); ch.AddToClassList("on");
                    team.style.display = tt == 'T' ? DisplayStyle.Flex : DisplayStyle.None; val.style.display = tt == 'T' ? DisplayStyle.None : DisplayStyle.Flex;
                    if (tt != 'C' && tt != 'T') val.value = "1";
                });
                chips.Add(ch);
            }
            U.L(card, "Действует", "t-sm").style.marginTop = 18;
            var ec = U.E(card, "chips"); var echips = new List<VisualElement>();
            foreach (var (d, n) in new[] { (-1, "бессрочно"), (7, "неделя"), (30, "месяц"), (365, "год") })
            {
                var dd = d; VisualElement ch = null;
                ch = U.Chip(ec, n, devDays == d, () => { devDays = dd; foreach (var x in echips) x.RemoveFromClassList("on"); ch.AddToClassList("on"); });
                echips.Add(ch);
            }
            var outL = U.LC(card, "", "h2 gold mid"); var msg = U.L(card, "", "t-sm red wrap mid");
            U.Btn(card, "Создать", () =>
            {
                var names = App.I.World.teams.Select(t => t.n).ToList();
                int until = devDays < 0 ? -1 : Shop.ExpDays(DateTime.UtcNow.AddDays(devDays));
                string v = devType == 'T' ? team.value.Trim() : val.value.Trim();
                var code = Shop.Make(word.value, devType, v, until, names);
                if (code == null) { msg.text = devType == 'T' ? "Команда не найдена — впишите название точно" : "Слово: от 2 латинских букв или цифр"; outL.text = ""; return; }
                msg.text = "";
                string desc = devType == 'C' ? $"+{v} монет" : devType == 'T' ? $"команда «{v}»" : devType == 'P' ? $"паки звёзд ×{v}" : devType == 'E' ? $"батончики ×{v}" : $"доверие ×{v}";
                A.made.Insert(0, new MadeCode { code = code, desc = desc, until = until < 0 ? "" : Shop.FmtExp(until) }); if (A.made.Count > 30) A.made.RemoveAt(30); App.I.SaveAcc();
                outL.text = code; GUIUtility.systemCopyBuffer = code; App.I.Toast("Код создан и скопирован");
            }, "btn-gold").style.marginTop = 20;

            if (A.made.Count > 0)
            {
                var lc = U.E(body, "card card-tight"); var h = U.E(lc, "card-head"); U.L(h, "Созданные коды", "h3");
                foreach (var m in A.made.Take(15))
                {
                    var row = U.E(lc, "li");
                    var i = U.E(row, "grow"); U.LB(i, m.code, "ell"); U.L(i, m.desc + (m.until != "" ? $" · до {m.until}" : " · бессрочно"), "t-xs");
                    var code = m.code; var b = U.Btn(row, "Копировать", () => { GUIUtility.systemCopyBuffer = code; App.I.Toast("Скопировано: " + code); }, "btn-sm"); b.style.marginBottom = 0;
                }
            }
            U.Btn(body, "Выключить режим разработчика", () => { A.dev = false; App.I.SaveAcc(); App.I.Show(new ShopScreen(back, "shop")); }, "btn-ghost").style.marginTop = 20;
        }

        public override bool Back() { App.I.Show(back()); return true; }
    }
}
