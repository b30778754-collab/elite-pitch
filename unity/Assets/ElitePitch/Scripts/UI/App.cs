// Elite Pitch — точка входа. Сама создаёт интерфейс при запуске любой сцены: ничего настраивать в редакторе не нужно.
using System;
using System.IO;
using System.Linq;
using ElitePitch.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace ElitePitch.UI
{
    public abstract class Page
    {
        public VisualElement Root;
        public abstract void Build(VisualElement root);
        public virtual bool Back() => false;     // true — нажатие «Назад» обработано
        public virtual void OnShow() { }
        public virtual void OnHide() { }
    }

    [Serializable] public class SlotInfo { public string team, color, league, season, stage, date; public int trophies; }

    public class App : MonoBehaviour
    {
        public static App I;
        public Career C;
        public Sfx Sfx;
        UIDocument doc;
        VisualElement root, frame, layer, overlay;
        Page cur;
        WorldData world;
        bool oldInput = true;

        string SavePath => Path.Combine(Application.persistentDataPath, "elite_pitch_save.json");
        public bool HasSave => File.Exists(SavePath);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            var go = new GameObject("Elite Pitch");
            go.SetActive(false);
            DontDestroyOnLoad(go);
            var ps = ScriptableObject.CreateInstance<PanelSettings>();
            ps.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            ps.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            var theme = Resources.Load<ThemeStyleSheet>("ElitePitch/EliteTheme");
            if (theme != null) ps.themeStyleSheet = theme;
            var d = go.AddComponent<UIDocument>();
            d.panelSettings = ps;
            var app = go.AddComponent<App>();
            app.panel = ps; app.doc = d;
            go.SetActive(true);
        }

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            if (Application.isMobilePlatform) { UnityEngine.Screen.orientation = ScreenOrientation.Portrait; UnityEngine.Screen.sleepTimeout = SleepTimeout.NeverSleep; }
            if (Camera.main != null) { Camera.main.clearFlags = CameraClearFlags.SolidColor; Camera.main.backgroundColor = Gfx.Hex("#EDF0F2"); }
            Sfx = gameObject.AddComponent<Sfx>();
            U.Body = Resources.Load<Font>("ElitePitch/Fonts/GolosText-500");
            U.Bold = Resources.Load<Font>("ElitePitch/Fonts/GolosText-700");
            U.Cond = Resources.Load<Font>("ElitePitch/Fonts/FiraSansExtraCondensed-800");
            U.CondMid = Resources.Load<Font>("ElitePitch/Fonts/FiraSansExtraCondensed-600");
            if (panel != null) ApplyScale(panel);
        }

        PanelSettings panel; int lastW, lastH;

        void ApplyScale(PanelSettings ps)
        {
            bool portrait = UnityEngine.Screen.height >= UnityEngine.Screen.width;
            ps.referenceResolution = portrait ? new Vector2Int(1080, 1920) : new Vector2Int(1920, 1080);
            ps.match = portrait ? 0f : 1f;
            lastW = UnityEngine.Screen.width; lastH = UnityEngine.Screen.height;
        }

        void Start()
        {
            if (doc == null) doc = GetComponent<UIDocument>();
            root = doc.rootVisualElement;
            root.Clear();
            var uss = Resources.Load<StyleSheet>("ElitePitch/elite");
            if (uss != null) root.styleSheets.Add(uss);
            root.AddToClassList("ep-root");
            U.SetFont(root, U.Body);
            var bg = U.E(root, "ep-bg"); bg.pickingMode = PickingMode.Ignore;
            frame = U.E(root, "ep-frame");
            layer = U.E(frame); layer.style.flexGrow = 1;
            overlay = U.E(frame); overlay.style.position = Position.Absolute; overlay.style.left = 0; overlay.style.right = 0; overlay.style.top = 0; overlay.style.bottom = 0; overlay.pickingMode = PickingMode.Ignore;
            root.RegisterCallback<NavigationCancelEvent>(e => GoBack());
            root.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.Escape) GoBack(); });
            root.schedule.Execute(() =>
            {
                var vt = root.panel?.visualTree; if (vt == null) return;
                vt.RegisterCallback<NavigationCancelEvent>(e => GoBack());
                vt.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.Escape) GoBack(); });
            }).StartingIn(50);
            EnsureInput();
            ApplySafeArea();
            Show(new MenuScreen());
        }

        /// Если в проекте включена только новая система ввода (Input System), интерфейсу нужен EventSystem с её модулем.
        /// Создаём его через отражение, чтобы скрипты компилировались в любом проекте.
        void EnsureInput()
        {
            bool legacy = true;
            try { var _ = Input.mousePosition; } catch (InvalidOperationException) { legacy = false; }
            oldInput = legacy;
            if (legacy) return;
            var esType = Type.GetType("UnityEngine.EventSystems.EventSystem, UnityEngine.UI");
            var modType = Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            if (esType == null || modType == null) { Debug.LogWarning("Elite Pitch: не найден EventSystem или Input System — включите Active Input Handling = Both"); return; }
            if (FindAnyOf(esType)) return;
            var go = new GameObject("EventSystem"); DontDestroyOnLoad(go);
            go.AddComponent(esType); go.AddComponent(modType);
        }

        static bool FindAnyOf(Type t)
        {
            var arr = Resources.FindObjectsOfTypeAll(t);
            foreach (var o in arr) { var c = o as Component; if (c != null && c.gameObject.scene.IsValid()) return true; }
            return false;
        }

        void ApplySafeArea()
        {
            if (frame == null) return;
            var sa = UnityEngine.Screen.safeArea; float h = UnityEngine.Screen.height;
            if (h <= 0) return;
            float k = (panel.referenceResolution.y) / h;
            if (panel.match < .5f) k = panel.referenceResolution.x / (float)UnityEngine.Screen.width;
            frame.style.paddingTop = (h - sa.yMax) * k;
            frame.style.paddingBottom = sa.yMin * k;
        }

        void Update()
        {
            if (panel != null && (UnityEngine.Screen.width != lastW || UnityEngine.Screen.height != lastH)) { ApplyScale(panel); ApplySafeArea(); }
            if (oldInput)
            {
                try { if (Input.GetKeyDown(KeyCode.Escape)) GoBack(); }
                catch (InvalidOperationException) { oldInput = false; }   // в проекте включена только новая система ввода
            }
        }

        float lastBack;
        void GoBack()
        {
            if (Time.unscaledTime - lastBack < .25f) return; lastBack = Time.unscaledTime;
            if (CloseModal()) return;
            if (cur != null && cur.Back()) return;
            if (cur is MenuScreen) Application.Quit();
        }

        // ---------- экраны ----------
        public void Show(Page s)
        {
            var old = cur; cur = s;
            if (old != null)
            {
                old.OnHide(); var oldRoot = old.Root; oldRoot.pickingMode = PickingMode.Ignore;
                oldRoot.RemoveFromClassList("in"); oldRoot.AddToClassList("out");
                oldRoot.schedule.Execute(() => oldRoot.RemoveFromHierarchy()).StartingIn(200);
            }
            CloseModal();
            var r = U.E(layer, "screen"); s.Root = r;
            s.Build(r);
            r.schedule.Execute(() => r.AddToClassList("in")).StartingIn(old != null ? 90 : 30);
            s.OnShow();
        }

        // ---------- окна и подсказки ----------
        VisualElement modal;
        public VisualElement Modal(Action<VisualElement> build)
        {
            CloseModal();
            var back = U.E(overlay, "modal-back"); back.pickingMode = PickingMode.Position; overlay.pickingMode = PickingMode.Position;
            var sheet = U.E(back, "sheet");
            back.RegisterCallback<ClickEvent>(e => { if (e.target == back) CloseModal(); });
            build(sheet);
            modal = back;
            back.schedule.Execute(() => back.AddToClassList("in")).StartingIn(20);
            return sheet;
        }

        public bool CloseModal()
        {
            if (modal == null) return false;
            var m = modal; modal = null; m.RemoveFromClassList("in"); m.pickingMode = PickingMode.Ignore;
            m.schedule.Execute(() => { m.RemoveFromHierarchy(); if (modal == null) overlay.pickingMode = PickingMode.Ignore; }).StartingIn(260);
            return true;
        }

        public void Later(Action a, long ms) { root.schedule.Execute(a).StartingIn(ms); }

        public void Toast(string text)
        {
            var t = U.E(root, "toast"); t.pickingMode = PickingMode.Ignore; U.L(t, text, "wrap");
            t.schedule.Execute(() => t.AddToClassList("in")).StartingIn(20);
            t.schedule.Execute(() => t.RemoveFromClassList("in")).StartingIn(2300);
            t.schedule.Execute(() => t.RemoveFromHierarchy()).StartingIn(2700);
        }

        // ---------- мир и сохранения ----------
        public WorldData World
        {
            get
            {
                if (world == null)
                {
                    var ta = Resources.Load<TextAsset>("ElitePitch/world");
                    world = JsonUtility.FromJson<WorldData>(ta.text);
                }
                return world;
            }
        }

        public void NewCareer(int teamId)
        {
            var s = Career.FromWorld(World);
            C = new Career(s); C.Start(teamId); Save();
        }

        public void Save()
        {
            if (C == null) return;
            try
            {
                C.S.savedAt = DateTime.UtcNow.Ticks;
                var tmp = SavePath + ".tmp"; File.WriteAllText(tmp, JsonUtility.ToJson(C.S));
                if (File.Exists(SavePath)) File.Delete(SavePath);
                File.Move(tmp, SavePath);
                var nm = C.MyNext;
                PlayerPrefs.SetString("ep_slot", JsonUtility.ToJson(new SlotInfo { team = C.My.name, color = C.My.color, league = C.MyL.name, season = C.SeasonLabel(), stage = C.S.seasonDone || nm == null ? "сезон завершён" : nm.compShort, date = Career.FmtDate(C.DayDate(C.S.day)) + " " + C.DayDate(C.S.day).Year, trophies = C.S.trophies.Count }));
            }
            catch (Exception e) { Debug.LogException(e); Toast("Не удалось сохранить игру"); }
        }

        public bool Load()
        {
            try
            {
                if (!HasSave) return false;
                var s = JsonUtility.FromJson<GameState>(File.ReadAllText(SavePath));
                if (s == null || s.teams == null || s.teams.Count == 0) return false;
                if (s.version < 2 || s.ls == null || s.ls.Count == 0) { Toast("Сохранение от старой версии не подходит — начните новую карьеру"); DeleteSave(); return false; }
                C = new Career(s); return true;
            }
            catch (Exception e) { Debug.LogException(e); return false; }
        }

        // ---------- аккаунт: монеты, открытые команды, инвентарь ----------
        Account acc;
        public Account Acc
        {
            get
            {
                if (acc == null)
                {
                    try { var j = PlayerPrefs.GetString("ep_acc", ""); acc = string.IsNullOrEmpty(j) ? null : JsonUtility.FromJson<Account>(j); } catch { acc = null; }
                    if (acc == null) acc = new Account();
                }
                return acc;
            }
        }
        public void SaveAcc() { PlayerPrefs.SetString("ep_acc", JsonUtility.ToJson(Acc)); PlayerPrefs.Save(); }

        public bool TeamOpen(string name, int rating) => Acc.dev || Acc.open.Contains(name) || Shop.TeamPrice(rating) == 0;

        /// Начисляет монеты за впервые выигранные трофеи и показывает окно
        public void GrantTrophyCoins()
        {
            if (C == null || C.S.trophyKeys.Count == 0) return;
            var got = new System.Collections.Generic.List<(string name, int r)>();
            foreach (var k in C.S.trophyKeys)
            {
                var parts = k.Split('|'); string key = parts[0], name = parts.Length > 1 ? parts[1] : key;
                if (Acc.won.Contains(key)) continue;
                int r = Shop.TrophyReward(key, C.S); Acc.won.Add(key); Acc.coins += r; got.Add((name, r));
            }
            C.S.trophyKeys.Clear(); SaveAcc(); Save();
            if (got.Count == 0) return;
            Later(() => Modal(s =>
            {
                U.L(s, "Новый трофей в коллекции", "t-sm gold");
                U.L(s, "Награда в монетах", "h2 gap");
                var big = U.E(s, "row center gap"); var coin = Coin(big, 90); U.LC(big, "+" + got.Sum(x => x.r), "h1 gold").style.marginLeft = 24;
                foreach (var g in got) { var row = U.E(s, "row gap-s"); U.L(row, g.name, "grow wrap"); U.LB(row, "+" + g.r, "gold"); }
                U.L(s, $"Монеты даются один раз за каждый турнир, который вы впервые выиграли. Сейчас у вас {Acc.coins}.", "t-sm wrap gap");
                U.Btn(s, "Забрать", () => CloseModal(), "btn-gold");
                Sfx.Cheer();
            }), 600);
        }

        public static VisualElement Coin(VisualElement parent, float size)
        {
            var c = U.E(parent, "center"); c.style.width = size; c.style.height = size; c.style.flexShrink = 0;
            c.style.borderTopLeftRadius = c.style.borderTopRightRadius = c.style.borderBottomLeftRadius = c.style.borderBottomRightRadius = size / 2;
            c.style.backgroundColor = Gfx.Hex("#F2C230"); c.style.borderLeftWidth = c.style.borderRightWidth = c.style.borderTopWidth = c.style.borderBottomWidth = size * .08f;
            c.style.borderLeftColor = c.style.borderRightColor = c.style.borderTopColor = c.style.borderBottomColor = Gfx.Hex("#B8860B");
            var l = U.LC(c, "E", ""); l.style.fontSize = size * .55f; l.style.color = Gfx.Hex("#7A5A00"); l.pickingMode = PickingMode.Ignore;
            return c;
        }

        public static VisualElement CoinPill(VisualElement parent, int coins, System.Action onTap)
        {
            var p = U.E(parent, "row"); p.style.backgroundColor = Color.white; p.style.paddingLeft = 14; p.style.paddingRight = 24; p.style.height = 84;
            p.style.borderTopLeftRadius = p.style.borderTopRightRadius = p.style.borderBottomLeftRadius = p.style.borderBottomRightRadius = 42;
            p.style.borderLeftWidth = p.style.borderRightWidth = p.style.borderTopWidth = p.style.borderBottomWidth = 2;
            p.style.borderLeftColor = p.style.borderRightColor = p.style.borderTopColor = p.style.borderBottomColor = Gfx.Hex("#DDE3E6");
            Coin(p, 56).style.marginRight = 14; var cl = U.LB(p, coins.ToString(), "t-big"); cl.style.color = Gfx.Hex("#B7790A");
            if (onTap != null) U.Tap(p, onTap);
            return p;
        }

        public void DeleteSave() { try { if (HasSave) File.Delete(SavePath); } catch { } C = null; PlayerPrefs.DeleteKey("ep_slot"); }
        public SlotInfo Slot { get { try { var j = PlayerPrefs.GetString("ep_slot", ""); return string.IsNullOrEmpty(j) ? null : JsonUtility.FromJson<SlotInfo>(j); } catch { return null; } } }

        void OnApplicationPause(bool p) { if (p && !(cur is LiveScreen)) Save(); }
    }
}
