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
        public override void Build(VisualElement r)
        {
            var bg = U.E(r, "ep-bg"); bg.style.backgroundImage = new StyleBackground(Gfx.Gradient("#1B1F27", "#111317")); bg.pickingMode = PickingMode.Ignore;
            var stripe = U.E(r); stripe.style.position = Position.Absolute; stripe.style.left = 0; stripe.style.top = 0; stripe.style.bottom = 0; stripe.style.width = 10; stripe.style.backgroundColor = Gfx.Hex("#3F7FEA"); stripe.pickingMode = PickingMode.Ignore;
            var tr = U.E(r, "row pad"); tr.style.justifyContent = Justify.FlexEnd; tr.style.paddingTop = 30;
            App.CoinPill(tr, App.I.Acc.coins, () => App.I.Show(new ShopScreen(() => new MenuScreen())));
            var col = U.E(r, "pad"); col.style.flexGrow = 1; col.style.justifyContent = Justify.Center;
            U.Space(col, 40);
            U.L(col, "Elite", "menu-title");
            U.L(col, "Pitch", "menu-title2");
            U.L(col, "Футбольный менеджер · 21 лига · 358 клубов", "menu-sub");
            U.Space(col, 120);

            bool has = App.I.HasSave;
            if (has)
            {
                U.Btn(col, "Продолжить карьеру", () =>
                {
                    if (App.I.C != null || App.I.Load()) App.I.Show(new HubScreen());
                    else { App.I.Toast("Сохранение не удалось открыть. Начните новую карьеру."); App.I.Show(new MenuScreen()); }
                }, "btn-gold");
            }
            U.Btn(col, "Новая карьера", () =>
            {
                if (has) App.I.Modal(s =>
                {
                    U.L(s, "Начать заново?", "h2 gap-s");
                    U.L(s, "Текущая карьера будет удалена без возможности восстановления.", "t-sm wrap gap");
                    U.Btn(s, "Да, новая карьера", () => { App.I.CloseModal(); App.I.Show(new LeaguePick()); }, "btn-gold");
                    U.Btn(s, "Отмена", () => App.I.CloseModal());
                });
                else App.I.Show(new LeaguePick());
            }, has ? "" : "btn-gold");
            var row2 = U.E(col, "row");
            var shop = U.Btn(row2, "Магазин", () => App.I.Show(new ShopScreen(() => new MenuScreen())), "grow"); shop.style.marginRight = 18;
            U.Btn(row2, "Промокод", () => App.I.Show(new ShopScreen(() => new MenuScreen(), "promo")), "grow");
            U.Btn(col, "Настройки", Settings, "btn-ghost");
            U.Space(col, 60);
            U.L(col, "Версия 0.4", "t-xs mid");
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
