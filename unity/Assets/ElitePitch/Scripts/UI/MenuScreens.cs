using System;
// Elite Pitch — главное меню, выбор лиги и клуба
using System.Collections.Generic;
using System.Linq;
using ElitePitch.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElitePitch.UI
{
    public class MenuScreen : Page
    {
        static readonly (string title, string what)[] Daily = { ("+30 монет", "c30"), ("Батончик", "bar"), ("+50 монет", "c50"), ("Доверие", "trust") };

        public override void Build(VisualElement r)
        {
            var A = App.I.Acc;
            // шапка
            var head = U.E(r); head.style.backgroundColor = Gfx.Hex(Gfx.Teal); head.style.paddingLeft = head.style.paddingRight = 28; head.style.paddingTop = 26; head.style.paddingBottom = 30;
            var hr = U.E(head, "row");
            var title = U.LB(hr, "Elite Pitch", "grow"); title.style.fontSize = 42; title.style.color = Color.white;
            var set = U.E(hr, "icon-btn"); U.L(set, "···", "btn-label"); U.Tap(set, Settings);
            var cards = U.E(head, "row"); cards.style.marginTop = 26;
            var cc = U.E(cards, "card center grow"); cc.style.marginRight = 14; cc.style.marginBottom = 0; cc.style.paddingTop = cc.style.paddingBottom = 18;
            U.L(cc, "МОНЕТЫ ELITE", "t-xs").style.color = Gfx.Hex(Gfx.Teal);
            var cr = U.E(cc, "row"); cr.style.marginTop = 6; App.Coin(cr, 50).style.marginRight = 12; var cv = U.LB(cr, A.coins.ToString(), "h2"); cv.style.color = Gfx.Hex("#B7790A");
            var sc = U.E(cards, "card center grow"); sc.style.marginBottom = 0; sc.style.paddingTop = sc.style.paddingBottom = 18;
            U.L(sc, "МАГАЗИН", "t-xs").style.color = Gfx.Hex(Gfx.Teal); U.LB(sc, "Паки · Боксы", "t-big").style.marginTop = 6;
            U.Tap(cc, () => App.I.Show(new ShopScreen(() => new MenuScreen())));
            U.Tap(sc, () => App.I.Show(new ShopScreen(() => new MenuScreen())));

            var scroll = U.Scroll(r); var c = U.E(scroll.contentContainer, "pad"); c.style.paddingTop = 24;
            // ежедневная награда
            DailyRewards(c);
            // слот сохранения
            var slot = App.I.HasSave ? App.I.Slot : null;
            if (App.I.HasSave)
            {
                var card = U.E(c, "save-card"); card.style.marginTop = 26;
                var tag = U.E(card, "row"); tag.style.position = Position.Absolute; tag.style.left = 24; tag.style.top = 22; tag.style.backgroundColor = Gfx.Hex("#37474F"); tag.style.paddingLeft = tag.style.paddingRight = 12; tag.style.borderTopLeftRadius = tag.style.borderTopRightRadius = tag.style.borderBottomLeftRadius = tag.style.borderBottomRightRadius = 8;
                U.LB(tag, slot?.season ?? "карьера", "t-xs").style.color = Color.white;
                if (slot != null && slot.trophies > 0) { var tr = U.LB(card, $"Трофеев: {slot.trophies}", "t-xs"); tr.style.position = Position.Absolute; tr.style.right = 24; tr.style.top = 24; }
                U.Space(card, 40);
                U.Crest(card, new Team { name = slot?.team ?? "Клуб", color = slot?.color ?? Gfx.Teal }, 130);
                U.LB(card, slot?.team ?? "Моя карьера", "h2 mid").style.marginTop = 14;
                if (slot != null) { U.L(card, slot.league + " · " + slot.stage, "t-sm mid"); U.L(card, slot.date, "t-sm mid"); }
                var load = U.E(card, "save-btn"); var ll = U.LB(load, "Загрузить", "t-big"); ll.style.color = Color.white;
                U.Tap(load, () =>
                {
                    if (App.I.C != null || App.I.Load()) App.I.Show(new HubScreen());
                    else { App.I.Toast("Сохранение не удалось открыть. Начните новую карьеру."); App.I.Show(new MenuScreen()); }
                });
            }
            else
            {
                var e = U.E(c, "card center"); e.style.marginTop = 26; e.style.paddingTop = e.style.paddingBottom = 50;
                U.L(e, "Сохранённых карьер пока нет", "h3"); U.L(e, "Нажмите «Новая игра», выберите лигу и клуб.", "t-sm wrap mid").style.marginTop = 8;
            }
            var links = U.E(c, "row"); links.style.justifyContent = Justify.Center; links.style.marginTop = 30;
            var promo = U.Btn(links, "Промокод", () => App.I.Show(new ShopScreen(() => new MenuScreen(), "promo")), "btn-sm"); promo.style.marginRight = 14;
            U.Btn(links, "Инвентарь", () => App.I.Show(new ShopScreen(() => new MenuScreen(), "inv")), "btn-sm");
            U.L(c, "Версия 0.5", "t-xs mid").style.marginTop = 24;
            U.Space(c, 220);

            // «Новая игра» справа снизу
            var ng = U.E(r, "pill-btn"); ng.style.position = Position.Absolute; ng.style.right = 36; ng.style.bottom = 50;
            var nl = U.LB(ng, "Новая игра", "t-big"); nl.style.color = Color.white; nl.style.fontSize = 38;
            U.Tap(ng, () =>
            {
                if (App.I.HasSave) App.I.Modal(s =>
                {
                    U.L(s, "Начать заново?", "h2 gap-s");
                    U.L(s, "Текущая карьера будет удалена без возможности восстановления.", "t-sm wrap gap");
                    U.Btn(s, "Да, новая карьера", () => { App.I.CloseModal(); App.I.Show(new LeaguePick()); }, "btn-gold");
                    U.Btn(s, "Отмена", () => App.I.CloseModal());
                });
                else App.I.Show(new LeaguePick());
            });
        }

        static int Today => (int)(DateTime.UtcNow.AddHours(6) - new DateTime(2026, 1, 1)).TotalDays;

        void DailyRewards(VisualElement c)
        {
            int last = PlayerPrefs.GetInt("ep_daily_day", -10), streak = PlayerPrefs.GetInt("ep_daily_streak", 0);
            bool ready = Today > last; int next = Today == last + 1 || last < 0 ? streak % 4 : (Today > last + 1 ? 0 : streak % 4);
            if (!ready) next = (streak - 1 + 4) % 4;
            var h = U.E(c, "row"); U.LB(h, "Ежедневная награда", "h3 grow");
            if (!ready) { var left = DateTime.UtcNow.AddHours(6).Date.AddDays(1) - DateTime.UtcNow.AddHours(6); U.L(h, $"следующая через {left.Hours} ч {left.Minutes} мин", "t-sm"); }
            var row = U.E(c, "row"); row.style.marginTop = 10; row.style.marginLeft = -6; row.style.marginRight = -6;
            for (int i = 0; i < 4; i++)
            {
                bool isNext = ready && i == next; bool done = ready ? i < next : i <= next;
                var t = U.E(row, "reward" + (isNext ? " ready" : done ? " done" : ""));
                var n = U.L(t, (i + 1).ToString(), "t-xs"); n.style.position = Position.Absolute; n.style.right = 14; n.style.top = 10;
                var ico = U.E(t, "center"); ico.style.width = 70; ico.style.height = 70; ico.style.borderTopLeftRadius = ico.style.borderTopRightRadius = ico.style.borderBottomLeftRadius = ico.style.borderBottomRightRadius = 35;
                ico.style.backgroundColor = Gfx.Hex(Daily[i].what.StartsWith("c") ? "#F5C542" : Daily[i].what == "bar" ? "#5BC08A" : "#E57373");
                U.LB(t, Daily[i].title, "t-sm mid").style.marginTop = 12;
                if (isNext) { U.L(t, "Забрать", "t-xs").style.color = Gfx.Hex(Gfx.Teal); int idx = i; U.Tap(t, () => Claim(idx)); }
            }
        }

        void Claim(int i)
        {
            var A = App.I.Acc; var w = Daily[i].what;
            if (w == "c30") A.coins += 30; else if (w == "c50") A.coins += 50; else if (w == "bar") A.bar++; else A.trust++;
            int last = PlayerPrefs.GetInt("ep_daily_day", -10), streak = PlayerPrefs.GetInt("ep_daily_streak", 0);
            streak = Today == last + 1 ? streak + 1 : 1;
            PlayerPrefs.SetInt("ep_daily_day", Today); PlayerPrefs.SetInt("ep_daily_streak", streak);
            App.I.SaveAcc(); App.I.Sfx.Cheer(); App.I.Toast($"Награда получена: {Daily[i].title}" + (w == "bar" || w == "trust" ? " (в инвентаре)" : ""));
            App.I.Show(new MenuScreen());
        }

        public static void Settings()
        {
            App.I.Modal(s =>
            {
                U.L(s, "Настройки", "h2 gap");
                Toggle(s, "Звук", Sfx.SoundOn, v => Sfx.SoundOn = v);
                Toggle(s, "Вибрация", Sfx.VibroOn, v => Sfx.VibroOn = v);
                U.Space(s, 20);
                U.Btn(s, "Готово", () => App.I.CloseModal(), "btn-gold");
            });
        }

        static void Toggle(VisualElement parent, string name, bool on, System.Action<bool> set)
        {
            var row = U.E(parent, "row card"); row.style.paddingTop = 24; row.style.paddingBottom = 24;
            U.L(row, name, "t-big grow");
            var chips = U.E(row, "chips"); chips.style.marginBottom = -14;
            VisualElement a = null, b = null;
            a = U.Chip(chips, "Вкл", on, () => { set(true); a.AddToClassList("on"); b.RemoveFromClassList("on"); });
            b = U.Chip(chips, "Выкл", !on, () => { set(false); b.AddToClassList("on"); a.RemoveFromClassList("on"); });
        }

        public override bool Back() => false;
    }

    public class LeaguePick : Page
    {
        static readonly (string grp, string title)[] Groups = { ("eu", "Топ-5 лиг Европы"), ("cis", "Россия и СНГ"), ("as", "Азия"), ("eu2", "Вторые дивизионы Европы"), ("cis2", "Первая лига СНГ") };

        public override void Build(VisualElement r)
        {
            var top = U.E(r, "top");
            var back = U.E(top, "icon-btn"); U.L(back, "‹", "btn-label"); U.Tap(back, () => Back());
            var tt = U.E(top, "grow"); tt.style.marginLeft = 24; U.L(tt, "Шаг 1 из 2", "top-sub"); U.L(tt, "Выберите лигу", "top-name");
            var sc = U.Scroll(r); var c = U.E(sc.contentContainer, "pad"); U.Space(c, 30);
            var w = App.I.World; int i = 0;
            foreach (var g in Groups)
            {
                var lgs = w.leagues.Where(l => l.grp == g.grp).ToList(); if (lgs.Count == 0) continue;
                U.L(c, g.title, "h3 gap-s").style.marginTop = 14;
                foreach (var l in lgs)
                {
                    var card = U.E(c, "card row"); card.style.paddingTop = 26; card.style.paddingBottom = 26;
                    var badge = U.E(card, "center"); badge.style.width = 110; badge.style.height = 110; badge.style.borderTopLeftRadius = badge.style.borderTopRightRadius = badge.style.borderBottomLeftRadius = badge.style.borderBottomRightRadius = 55;
                    badge.style.backgroundColor = Gfx.Hex(l.c1); badge.style.borderLeftWidth = badge.style.borderRightWidth = badge.style.borderTopWidth = badge.style.borderBottomWidth = 5;
                    badge.style.borderLeftColor = badge.style.borderRightColor = badge.style.borderTopColor = badge.style.borderBottomColor = Gfx.Hex(l.c2);
                    U.LC(badge, l.code, "t-big");
                    var info = U.E(card, "grow"); info.style.marginLeft = 30;
                    U.LB(info, l.n, "t-big");
                    int avg = (int)System.Math.Round(l.t.Select(t => TeamAvg(w, t)).Average());
                    U.L(info, $"{l.cn}, {l.t.Length} клубов, рейтинг {avg}", "t-sm");
                    U.L(card, "›", "h2 muted");
                    var lid = l.id; U.Tap(card, () => App.I.Show(new TeamPick(lid)));
                    U.FadeIn(card, 20 + Mathf.Min(i++, 12) * 30);
                }
            }
            U.Space(c, 60);
        }

        public static int TeamAvg(WorldData w, int t) => (int)System.Math.Round(w.teams[t].sq.Select(p => w.players[p].o).OrderByDescending(x => x).Take(11).Average());
        public override bool Back() { App.I.Show(new MenuScreen()); return true; }
    }

    public class TeamPick : Page
    {
        readonly string lid; public TeamPick(string l) { lid = l; }

        public override void Build(VisualElement r)
        {
            var w = App.I.World; var L = w.leagues.First(l => l.id == lid);
            var top = U.E(r, "top");
            var back = U.E(top, "icon-btn"); U.L(back, "‹", "btn-label"); U.Tap(back, () => Back());
            var tt = U.E(top, "grow"); tt.style.marginLeft = 24; U.L(tt, $"Шаг 2 из 2 · {L.n}, {L.cn}", "top-sub"); U.L(tt, "Выберите клуб", "top-name");
            var sc = U.Scroll(r); var c = U.E(sc.contentContainer, "pad"); U.Space(c, 30);
            var teams = L.t.OrderByDescending(t => LeaguePick.TeamAvg(w, t)).ToList(); int i = 0;
            foreach (var tid in teams)
            {
                var t = w.teams[tid]; int avg = LeaguePick.TeamAvg(w, tid);
                var card = U.E(c, "card row"); card.style.paddingTop = 22; card.style.paddingBottom = 22;
                U.Crest(card, new Team { name = t.n, color = t.c }, 92);
                var info = U.E(card, "grow"); info.style.marginLeft = 28;
                U.LB(info, t.n, "t-big ell");
                U.L(info, $"Бюджет {Career.Money(t.b)} · {Stars(avg, w, L)}", "t-sm");
                U.Ovr(card, avg, 70);
                if (!App.I.TeamOpen(t.n, avg))
                {
                    card.AddToClassList("locked"); var lk = U.E(card, "lock"); App.Coin(lk, 40).style.marginRight = 8; U.LB(lk, Shop.TeamPrice(avg).ToString(), "gold").style.fontSize = 28;
                }
                U.Tap(card, () => Detail(tid));
                U.FadeIn(card, 20 + Mathf.Min(i++, 12) * 30);
            }
            U.Space(c, 60);
        }

        static string Stars(int avg, WorldData w, WLeague L)
        {
            var all = L.t.Select(t => LeaguePick.TeamAvg(w, t)).OrderByDescending(x => x).ToList(); int rank = all.IndexOf(avg);
            float q = rank / (float)all.Count;
            return q < .2f ? "фаворит" : q < .5f ? "борьба за еврокубки" : q < .8f ? "середняк" : "аутсайдер";
        }

        void Detail(int tid)
        {
            var w = App.I.World; var t = w.teams[tid];
            App.I.Modal(s =>
            {
                var head = U.E(s, "row gap");
                U.Crest(head, new Team { name = t.n, color = t.c }, 130);
                var hi = U.E(head, "grow"); hi.style.marginLeft = 30; U.L(hi, t.n, "h2 wrap"); U.L(hi, $"Бюджет {Career.Money(t.b)}, схема {t.f}", "t-sm");
                U.L(s, "Лучшие игроки", "t-sm gap-s");
                var card = U.E(s, "card card-tight");
                var best = t.sq.Select(p => (id: p, pl: w.players[p])).OrderByDescending(x => x.pl.o).Take(5).ToList();
                for (int i = 0; i < best.Count; i++)
                {
                    var p = best[i].pl; var row = U.E(card, "li" + (i == best.Count - 1 ? " li-last" : ""));
                    U.PosBadge(row, p.p); var nm = U.L(row, p.n, "grow ell"); nm.style.marginLeft = 24;
                    U.L(row, $"{p.a} лет", "t-sm").style.marginRight = 24; U.Ovr(row, p.o, 70);
                }
                U.Space(s, 10);
                int avg = LeaguePick.TeamAvg(w, tid); int price = Shop.TeamPrice(avg);
                if (App.I.TeamOpen(t.n, avg))
                    U.Btn(s, "Начать карьеру", () =>
                    {
                        App.I.CloseModal(); App.I.NewCareer(tid); App.I.Sfx.Whistle(); App.I.Show(new HubScreen());
                    }, "btn-gold");
                else
                {
                    U.L(s, $"Команда закрыта. Открыть за {price} монет (у вас {App.I.Acc.coins}). Монеты дают за трофеи и промокоды, а ещё команду может принести бокс в магазине.", "t-sm wrap gap");
                    var b = U.E(s, "btn btn-gold"); App.Coin(b, 50).style.marginRight = 16; U.L(b, $"Открыть за {price}", "btn-label");
                    U.Tap(b, () =>
                    {
                        var A = App.I.Acc; if (A.coins < price) { App.I.Toast($"Не хватает монет: нужно {price}"); return; }
                        A.coins -= price; A.open.Add(t.n); App.I.SaveAcc(); App.I.CloseModal(); App.I.Sfx.Cheer(); App.I.Toast($"Команда «{t.n}» открыта!");
                        App.I.Show(new TeamPick(lid));
                    });
                }
                U.Btn(s, "Выбрать другой клуб", () => App.I.CloseModal(), "btn-ghost");
            });
        }

        public override bool Back() { App.I.Show(new LeaguePick()); return true; }
    }
}
