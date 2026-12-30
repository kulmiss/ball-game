using System;
using System.Collections.Generic;
using BallGame.Core;
using UnityEngine;
using UnityEngine.UIElements;
using static BallGame.UiKit;

namespace BallGame
{
    /// <summary>All menus and the display during play.</summary>
    public sealed class Screens : MonoBehaviour
    {
        const float NA = float.NaN;
        Game _g; UIDocument _doc; PanelSettings _panel; VisualElement _root, _toastBox; Action _back; Vector2Int _size; Rect _safe; Action _again;
        Label _coins, _time, _hudCoins; VisualElement _bar, _hint, _powers, _drag; int _finger = -1; Vector2 _last; float _barW; int _shopTab, _shopBall = -1, _page, _shownCoins = -1, _shownTime = -1, _shownPower = -1;
        SaveData D => _g.Data;

        public void Setup(Game g)
        {
            _g = g; _panel = Instantiate(Resources.Load<PanelSettings>("Ui/Panel")); _doc = gameObject.AddComponent<UIDocument>(); _doc.panelSettings = _panel; Fit(); _root = _doc.rootVisualElement; _root.Fill();
        }
        /// <summary>Screens are drawn for a width of 390. Wide tablets get a smaller scale so that everything fits in height.</summary>
        void Fit()
        {
            _size = new Vector2Int(Screen.width, Screen.height); _safe = Screen.safeArea; _panel.scaleMode = PanelScaleMode.ConstantPixelSize; _panel.scale = Mathf.Max(0.5f, Mathf.Min(_safe.width / 390f, _safe.height / 700f));
        }
        void Update() { if (_size.x == Screen.width && _size.y == Screen.height && _safe == Screen.safeArea) return; Fit(); _g.ScreenChanged(); _again?.Invoke(); }
        public void Back() => _back?.Invoke();
        /// <summary>Draws the open screen again with what is true now.</summary>
        public void Again() => _again?.Invoke();
        VisualElement _block;
        /// <summary>Lies over everything and swallows taps while an ad opens.</summary>
        public void Block(bool on) { _block?.RemoveFromHierarchy(); _block = null; if (on) (_root.parent ?? _root).Add(_block = new VisualElement().Fill()); }

        /// <summary>Clears the screen and returns the area inside the safe edges, at most 430 wide.</summary>
        VisualElement Page(Action again, Action back, Color bg, bool dim = false)
        {
            _page++; _still = 0; _again = again; _back = back; _g.LookAtShop(false); _root.Clear(); _finger = -1; _hint = _powers = null; var full = new VisualElement().Fill().Bg(dim ? new Color(.16f, .05f, .08f, .55f) : bg); if (bg.a == 0 && !dim) full.pickingMode = PickingMode.Ignore; _root.Add(full);
            float s = _panel.scale; var area = new VisualElement { pickingMode = PickingMode.Ignore }.At(_safe.x / s, (Screen.height - _safe.yMax) / s, (Screen.width - _safe.xMax) / s, _safe.y / s); area.style.alignItems = Align.Center; _root.Add(area);
            var page = new VisualElement { pickingMode = PickingMode.Ignore }.Size(Mathf.Min(430, _safe.width / s), -1); page.style.flexGrow = 1; area.Add(page);
            _toastBox = new VisualElement { pickingMode = PickingMode.Ignore }.At(0, _safe.height / s * .24f, 0, NA); page.Add(_toastBox); return page;
        }
        VisualElement Column(VisualElement p, bool middle = true) { var c = new VisualElement { pickingMode = PickingMode.Ignore }.Fill().Pad(20, 24); if (middle) c.style.justifyContent = Justify.Center; p.Add(c); return c; }
        VisualElement Head(VisualElement p, string title, Action back, bool coins = false)
        {
            var h = Box(p, true); h.style.justifyContent = Justify.SpaceBetween; h.style.alignItems = Align.Center; Square(h, "back", back); Title(h, title, 32); if (coins) _coins = CoinPill(h, D.Coins); else Box(h).Size(50, 50); return h;
        }
        public void Toast(string s)
        {
            if (_toastBox == null) return; _toastBox.Clear(); var t = Title(_toastBox, s, 44); t.style.opacity = 1; t.schedule.Execute(() => { t.style.transitionProperty = new List<StylePropertyName> { new StylePropertyName("opacity") }; t.style.transitionDuration = new List<TimeValue> { new TimeValue(400, TimeUnit.Millisecond) }; t.style.opacity = 0; }).StartingIn(900);
        }
        static void PopIn(VisualElement e) { float t = 0; e.style.scale = new Scale(new Vector3(.8f, .8f, 1)); e.schedule.Execute(x => { t = Mathf.Min(1, t + x.deltaTime / 260f); float k = 1 + 2.2f * Mathf.Pow(t - 1, 3) + 1.2f * Mathf.Pow(t - 1, 2); e.style.scale = new Scale(new Vector3(.8f + .2f * k, .8f + .2f * k, 1)); }).Every(16).Until(() => t >= 1); }

        // ---------- menu ----------
        public void Loading()
        {
            var c = Column(Page(Loading, null, Teal)); c.style.alignItems = Align.Center; Title(c, GameInfo.Title, 48); Text(c, "Rolling in...", 20, Cream).Gap(24); Bar(c, 220, out _load).Gap(12); _loadW = 214;
        }
        VisualElement _load; float _loadW;
        /// <summary>The first screen. It looks the same as the picture that the phone shows before the game runs.</summary>
        public void Splash()
        {
            var p = Page(Splash, null, Hex(0xF3703A)); var pic = Pic(null, "splash", 1); pic.Fill(); pic.style.width = pic.style.height = StyleKeyword.Auto; Cover(pic); if (_size.x > _size.y * .58f) TopOf(pic, _size.x / _panel.scale * .2f); _root.Insert(1, pic);
            var b = Box(p).At(0, NA, 0, 90); b.pickingMode = PickingMode.Ignore; b.style.alignItems = Align.Center; Bar(b, 220, out _load); _loadW = 214;
        }
        /// <summary>Moves the bar of the loading screen, from 0 to 1.</summary>
        public void Loaded(float k) { if (_load != null) _load.style.width = _loadW * Mathf.Clamp01(k); }
        public void Menu()
        {
            var p = Page(Menu, () => Application.Quit(), Clear); var top = Box(p, true).Pad(20, 16); top.pickingMode = PickingMode.Ignore; top.style.justifyContent = Justify.SpaceBetween; Square(top, "gear", () => Settings(Menu)); var pill = CoinPill(top, D.Coins).parent; pill.RegisterCallback<ClickEvent>(_ => Shop(2));
            Logo(p, GameInfo.Title, 50).Pad(0, 14); var b = Box(p).At(24, NA, 24, 30).Arrive(0, 140); int n = D.Unlocked; Pulse(Btn(b, Gold, 88, "Play", 38, () => _g.Play(n), "play", Theme.All[LevelBuilder.WorldOf(n)].Name + ", level " + n));
            var r = Box(b, true).Gap(14); Tile(r, "map", "Map", Teal, Map); Tile(r, "shop", "Shop", Red, () => Shop(0)).style.marginLeft = 8; var m = Tile(r, "target", "Missions", Purple, Missions); m.style.marginLeft = 8; if (_g.Rules.Missions.AnyToCollect) Dot(m); var d = Tile(r, "reward", "Reward", Blue, Daily); d.style.marginLeft = 8; if (_g.DailyReady) Dot(d);
        }
        static void Dot(VisualElement p) { var dot = new VisualElement { pickingMode = PickingMode.Ignore }.Size(18, 18).Round(9).Bg(Gold).Border(2, Ink).At(NA, 5, 5, NA); p.Add(dot); Pulse(dot, .22f, 6); }
        static VisualElement Tile(VisualElement p, string icon, string text, Color c, Action click) { var b = Btn(p, c, 78, click, 20).Grow().Pad(6, 4); b.style.paddingBottom = 11; b.style.flexDirection = FlexDirection.Column; Icon(b, icon, 26, Color.white).style.marginBottom = 4; Text(b, text, 16, Color.white, true); return b; }

        void Map()
        {
            var p = Page(Map, _g.ShowMenu, Hex(0x7CCBE8)); Head(p, "Journey map", _g.ShowMenu).Pad(20, 16); var s = new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Hidden, touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped }.Grow(); p.Add(s);
            for (int w = 4; w >= 0; w--)
            {
                int k = w; bool open = _g.Rules.WorldOpen(w), here = LevelBuilder.WorldOf(D.Unlocked) == w; var row = Box(s).Size(300, 270); row.style.alignSelf = w % 2 == 0 ? Align.FlexStart : Align.FlexEnd; row.style.marginBottom = 6; row.style.alignItems = Align.Center;
                Pic(row, "map" + w, 250, 218, open ? Color.white : new Color(.62f, .62f, .7f, 1)); var b = Btn(row, here ? Gold : Cream, 56, () => { if (open) Levels(k); else Toast("Beat " + Theme.All[k - 1].BossName); }).Gap(-14); Icon(b, open ? here ? "play" : "check" : "lock", 24, Ink).style.marginRight = 8;
                var v = Box(b); Text(v, Theme.All[w].Name, 18, Ink, true).style.unityTextAlign = TextAnchor.MiddleLeft; Text(v, here ? "Level " + LevelBuilder.IndexOf(D.Unlocked) + " of 20" : "Levels " + (w * 20 + 1) + "-" + (w * 20 + 20), 14, Ink).style.unityTextAlign = TextAnchor.MiddleLeft;
                if (here) s.schedule.Execute(() => s.ScrollTo(row)).StartingIn(50);
                // Clouds beside the islands, and a dotted way down to the world before.
                var cl = Box(row).At(w % 2 == 0 ? 292 : NA, 40, w % 2 == 0 ? NA : 292, NA).Size(76, 40); cl.pickingMode = PickingMode.Ignore; cl.style.opacity = .85f; for (int i = 0; i < 3; i++) { float z = i == 1 ? 38 : 26; cl.Add(new VisualElement { pickingMode = PickingMode.Ignore }.Bg(Color.white).Size(z, z).Round(z / 2).At(i * 21, i == 1 ? 0 : 12, NA, NA)); } cl.Add(new VisualElement { pickingMode = PickingMode.Ignore }.Bg(Color.white).Size(68, 16).Round(8).At(0, 24, NA, NA)); float drift = 0, off = w * 1.7f; cl.schedule.Execute(x => { drift += x.deltaTime / 1000f; cl.style.translate = new Translate(9 * Mathf.Sin(drift * .5f + off), 3 * Mathf.Sin(drift * .8f + off), 0); }).Every(33);
                if (w > 0) for (int i = 0; i < 5; i++) { float x0 = w % 2 == 0 ? 236 + i * 17 : 46 - i * 17, y0 = 236 + i * (11 + i); row.Add(new VisualElement { pickingMode = PickingMode.Ignore }.Bg(here || open ? Gold : Cream).Border(2.5f, Ink).Size(13, 13).Round(6.5f).At(x0, y0, NA, NA)); }
            }
        }
        void Levels(int w)
        {
            var th = Theme.All[w]; var sky = Hex(th.SkyMid); var ink = InkOn(sky); var p = Page(() => Levels(w), Map, sky); Head(p, th.Name, Map).Pad(20, 16); var got = Box(p, true).Center(); Icon(got, "star", 22, Hex(0xE09000)).style.marginRight = 6; Text(got, _g.Rules.WorldStars(w) + " of " + Progress.MaxWorldStars, 18, ink, true); bool piece = D.Lanterns[w]; Pic(got, "lantern", 30, -1, piece ? Color.white : ink == Ink ? new Color(.25f, .18f, .2f, .45f) : new Color(1, 1, 1, .35f)).style.marginLeft = 22; Text(got, piece ? "Lantern piece found" : "Find the lantern piece", 16, ink).style.marginLeft = 6;
            var s = new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Hidden, touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped }.Grow(); s.contentContainer.style.flexDirection = FlexDirection.Row; s.contentContainer.style.flexWrap = Wrap.Wrap; s.contentContainer.Pad(10, 11); p.Add(s);
            for (int i = 1; i <= 20; i++)
            {
                int n = w * 20 + i; var kind = LevelBuilder.KindOf(n); bool open = _g.Rules.CanPlay(n), now = n == D.Unlocked; bool boss = kind == LevelKind.Boss; var c = now ? Gold : open ? boss ? Hex(0xFFB9A0) : Cream : boss ? Hex(0xD9A08C) : Hex(0xD8C3A0); var b = Btn(s, c, 82, () => { if (open) _g.Play(n); }, 18).Pad(4, 2); b.style.paddingBottom = 10; b.style.flexDirection = FlexDirection.Column; b.style.width = Length.Percent(22); b.style.marginLeft = b.style.marginRight = Length.Percent(1.5f); b.style.marginBottom = 10;
                if (kind != LevelKind.Normal) Text(b, kind == LevelKind.Boss ? "Boss" : "Bonus", 14, Ink); else Text(b, i.ToString(), 24, Ink, true);
                if (!open) Icon(b, "lock", 20, Ink); else if (kind == LevelKind.Bonus) Pic(b, "coin", 26); else if (now && D.Stars[n] == 0) Text(b, "Play", 15, Ink); else Stars(b, D.Stars[n], 16);
            }
            Text(p, w == 4 ? "Beat the boss to light the great lantern" : _g.Rules.WorldOpen(w + 1) ? "Boss beaten!" : "Beat the boss to open " + Theme.All[w + 1].Name, 16, ink).Pad(12, 20);
        }

        // ---------- playing ----------
        public void Hud()
        {
            var p = Page(Hud, _g.Pause, Clear); _shownCoins = _shownTime = _shownPower = -1; _drag = new VisualElement().Fill(); _root.Insert(0, _drag); _toastBox.style.top = Mathf.Max(250, _safe.height / _panel.scale * .24f);   // below the clock and the fire meter
            _drag.RegisterCallback<PointerDownEvent>(e => { if (_finger >= 0 && _drag.HasPointerCapture(_finger)) _drag.ReleasePointer(_finger); _finger = e.pointerId; _last = e.position; _drag.CapturePointer(_finger); }); _drag.RegisterCallback<PointerMoveEvent>(e => { if (_finger < 0 && e.pressedButtons != 0) { _finger = e.pointerId; _last = e.position; _drag.CapturePointer(_finger); return; } if (e.pointerId != _finger) return; Vector2 q = e.position, d = q - _last; _last = q; float w = _root.resolvedStyle.width; if (w > 0) _g.Swipe(new Vector2(d.x, -d.y) / w); });
            _drag.RegisterCallback<PointerUpEvent>(e => Lift(e.pointerId)); _drag.RegisterCallback<PointerCancelEvent>(e => Lift(e.pointerId)); _drag.RegisterCallback<PointerCaptureOutEvent>(e => { if (e.pointerId == _finger) _finger = -1; });
            var lv = _g.View.Sim.Level; var top = Box(p, true).Pad(16, 16); top.pickingMode = PickingMode.Ignore; top.style.justifyContent = Justify.SpaceBetween; top.style.alignItems = Align.FlexStart; Square(top, "pause", _g.Pause);
            var mid = Box(top); mid.pickingMode = PickingMode.Ignore; mid.style.alignItems = Align.Center; Title(mid, lv.Kind == LevelKind.Boss ? Theme.All[lv.World].BossName : lv.Kind == LevelKind.Bonus ? "Bonus level" : "Level " + _g.Level, 22); if (lv.Title != "" && lv.Kind != LevelKind.Boss) Title(mid, lv.Title, 15); _barW = 150; var bar = Bar(mid, _barW, out _bar).Gap(5); _rival = null; if (lv.Goal == Goal.Rival) { _rival = Box(bar).Size(10, 10).Round(5).Bg(Purple); _rival.style.position = Position.Absolute; _rival.style.top = 0; } _time = lv.TimeLimit > 0 ? Title(mid, "", 34) : null; _hudCoins = CoinPill(top, 0);
            _powers = Box(p, true); _powers.pickingMode = PickingMode.Ignore; _powers.style.justifyContent = Justify.Center;
            _heat = Box(p).Gap(4); _heat.pickingMode = PickingMode.Ignore; _heat.style.alignItems = Align.Center; Bar(_heat, 120, out _heatBar); _comboT = Title(_heat, "", 20); _heat.style.opacity = 0; _shownCombo = -1;
            if (_g.View.Sim.State == SimState.Ready && lv.Title != "") { _goal = Box(p).At(20, 150, 20, NA); _goal.pickingMode = PickingMode.Ignore; _goal.style.alignItems = Align.Center; Title(_goal, lv.Title, 40).Arrive(0, -40); Title(_goal, GoalText(lv), 21).Gap(6); }
            if (_g.View.Sim.State == SimState.Ready) { _hint = Box(p).At(0, NA, 0, 8); _hint.pickingMode = PickingMode.Ignore; _hint.style.alignItems = Align.Center; Icon(_hint, "hand", 42, Cream); Title(_hint, lv.Kind == LevelKind.Bonus ? "Grab all you can" : _g.Level <= 2 ? "Swipe up to roll" : "Swipe to start", 28); float t = 0; var h = _hint[0]; h.schedule.Execute(x => { t += x.deltaTime / 1000f; h.style.translate = new Translate(0, -10 * Mathf.Repeat(t, 1.2f), 0); }).Every(16); }
        }
        /// <summary>What to do in this level, in one line.</summary>
        static string GoalText(LevelData lv) => lv.Goal == Goal.Coins ? "Collect " + lv.Need + " coins before the finish" : lv.Goal == Goal.Clock ? "Finish in " + Mathf.RoundToInt(lv.TimeLimit) + " seconds" : lv.Say;
        VisualElement _goal, _rival, _heat, _heatBar; Label _comboT; int _shownCombo; float _still;
        void Lift(int id) { if (id != _finger) return; if (_drag.HasPointerCapture(id)) _drag.ReleasePointer(id); _finger = -1; }
        public void TickHud(Sim s)
        {
            if (_hint != null) _hint.style.opacity = _g.View.Rig.Arriving ? 0 : 1; // not in front of the ball while the camera flies in
            if (_hint != null && s.State != SimState.Ready) { _hint.RemoveFromHierarchy(); _hint = null; _goal?.RemoveFromHierarchy(); _goal = null; if (_g.Level == 1) Toast("Steer with swipes"); }
            if (_rival != null) _rival.style.left = (_barW - 16) * Mathf.Clamp01(s.RivalS / s.Level.FinishS);
            _bar.style.width = (_barW - 6) * s.Progress; if (s.CoinsTaken != _shownCoins) { _shownCoins = s.CoinsTaken; _hudCoins.text = s.Level.Need > 0 ? _shownCoins + "/" + s.Level.Need : _shownCoins.ToString(); }
            if (_time != null) { int t = Mathf.CeilToInt(s.TimeLeft); if (t != _shownTime) { _shownTime = t; _time.text = "0:" + t.ToString("00"); } }
            // A ball that stands still waits for a push.
            if (s.State != SimState.Rolling || s.Ball.V.LengthSquared() > .5f) _still = 0; else if ((_still += Mathf.Min(.1f, Time.unscaledDeltaTime)) > 4) { _still = -3; Toast("Swipe up!"); }
            // The fire meter. It hides while it is empty.
            bool fire = s.FireT > 0; _heat.style.opacity = Mathf.Clamp01(s.Heat * 12); _heatBar.style.width = 114 * Mathf.Clamp01(s.Heat); int combo = fire ? 1000 : s.Combo > 1 ? s.Combo : 0;
            if (combo != _shownCombo) { _shownCombo = combo; _comboT.text = fire ? "Coins x2" : combo > 0 ? "Combo x" + combo : ""; _heatBar.Bg(fire ? Hex(0xFF4A1E) : Hex(0xFF9A2E)); }
            int m = (s.MagnetT > 0 ? 1 : 0) | (s.Shield ? 2 : 0) | (s.BoostT > 0 ? 4 : 0); if (m == _shownPower) return; _shownPower = m; _powers.Clear(); string[] n = { "magnet", "shield", "boost" }; Color[] c = { Red, Blue, Gold };
            for (int i = 0; i < 3; i++) if ((m >> i & 1) == 1) { var b = Box(_powers).Size(44, 44).Round(22).Bg(c[i]).Border(3, Ink).Center(); b.style.marginLeft = b.style.marginRight = 4; Icon(b, n[i], 24, i == 2 ? Ink : Color.white); }
        }
        public void Pause()
        {
            var c = Column(Page(Pause, _g.Resume, Clear, true)); Title(c, "Paused", 44); int n = _g.Level; Text(c, "Level " + n + ", " + Theme.All[LevelBuilder.WorldOf(n)].Name, 18, Cream).Gap(4); PopIn(Card(c, out var b).Gap(16));
            Btn(b, Gold, 64, "Resume", 28, _g.Resume, "play"); Btn(b, Cream, 56, "Restart", 22, _g.Restart, "restart").Gap(12); Btn(b, Cream, 56, "Settings", 22, () => Settings(Pause), "gear").Gap(12); Btn(b, Cream, 56, "Quit to menu", 22, _g.ShowMenu, "home").Gap(12);
        }
        static string FallWord(Sim s) => s.Why == Lost.Caught ? "Caught!" : s.Why == Lost.Time ? "Time is up!" : s.Why == Lost.Rival ? "The rival won!" : s.Why == Lost.Coins ? "Too few coins!" : s.Level.World == 1 ? "Splash!" : "Oops!";
        static string FallLine(Sim s) => s.Why == Lost.Coins ? "You have " + s.CoinsTaken + " of " + s.Level.Need + ". Look for more on the way." : "You got " + Mathf.RoundToInt(s.Progress * 100) + "% of the way";
        public void Fall(Sim s)
        {
            var c = Column(Page(() => Fall(s), _g.ShowMenu, Clear, true)); Title(c, FallWord(s), s.Why > Lost.Caught ? 42 : 50); Text(c, FallLine(s), 20, Cream).Gap(4); PopIn(Card(c, out var b).Gap(18));
            bool ad = s.CanContinue && _g.Ads.RewardReady && s.Progress > .08f; if (ad) Btn(b, Green, 68, "Continue here", 24, _g.ContinueAfterAd, "video", "Watch an ad. Once per level."); Btn(b, Gold, 62, ad ? "Restart for free" : "Try again", 25, _g.Restart, "restart").Gap(ad ? 12 : 0); Btn(b, Cream, 54, "Quit to menu", 20, _g.ShowMenu, "home").Gap(12);
        }
        public void Skip(Sim s)
        {
            var c = Column(Page(() => Skip(s), _g.ShowMenu, Clear, true)); Title(c, "Tough level?", 42); PopIn(Card(c, out var b).Gap(18)); bool ad = _g.Ads.RewardReady;
            Text(b, "You have tried this one " + D.Fails[_g.Level] + " times. Keep going" + (ad ? ", or skip it and come back later." : ". You are getting closer."), 17, Ink); if (ad && s.CanContinue && s.Progress > .08f) Btn(b, Green, 64, "Continue here", 22, _g.ContinueAfterAd, "video", "Watch an ad. Once per level.").Gap(14);
            Btn(b, Gold, 62, "Try again", 25, _g.Restart, "restart").Gap(12); if (ad) Btn(b, Cream, 64, "Skip this level", 20, _g.SkipAfterAd, "video", "Watch an ad. No stars earned.").Gap(12); Btn(b, Cream, 54, "Quit to menu", 20, _g.ShowMenu, "home").Gap(12);
        }
        public void Win(Sim s) => Win(s, false);
        void Win(Sim s, bool doubled)
        {
            var r = _g.Reward; var lv = s.Level; bool bonus = lv.Kind == LevelKind.Bonus; var p = Page(() => Win(s, doubled), _g.LeaveWin, Clear, false); Title(p, bonus ? "Bonus done!" : lv.Kind == LevelKind.Boss ? "Boss beaten!" : "Level " + lv.Number + " done!", 42).Arrive(0, -80).Pad(24, 10); if (!bonus) { if (doubled) Stars(p, r.Stars, 66); else BigStars(p, r.Stars, 74, i => { _g.Sound.Play("power", .5f, 1 + i * .19f); if (D.Vibration) Device.Buzz(18); }); }
            var card = Card(p, out var b).At(24, NA, 24, 26); PopIn(card);
            if (!bonus) { var f = Box(b, true); Fact(f, "Finished", "Yes", true); Fact(f, "Coins", s.CoinsTaken + " / " + lv.Coins.Count, s.CoinsTaken >= lv.Coins.Count * .8f); Fact(f, "Falls", s.Falls.ToString(), s.Falls == 0); }
            int total = r.Coins * (doubled ? 2 : 1) + r.WorldBonus + r.NearCoins; var c = Box(b, true).Center(); c.Gap(12); Pic(c, "coin", 40).style.marginRight = 8; CountUp(Text(c, "", 32, Ink, true), total); string how = bonus ? "2 for every coin" : s.CoinsTaken + " coins" + (s.Mult > 1 ? ", jump x" + s.Mult : "") + (s.FireCoins > 0 ? ", fire +" + s.FireCoins : "") + (lv.Kind == LevelKind.Boss ? ", boss " + Progress.BossBonus : ""); if (r.WorldBonus > 0) how += ", world " + r.WorldBonus; if (r.NearCoins > 0) how += ", near misses +" + r.NearCoins; Text(b, how, 15, Ink);
            if (_g.RunTime > 0) { string S1(float t) => t.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " s"; bool best = _g.BestBefore > 0 && _g.RunTime < _g.BestBefore; Text(b, best ? "New best time: " + S1(_g.RunTime) + "!" : "Time " + S1(_g.RunTime) + (_g.BestBefore > 0 ? ", best " + S1(_g.BestBefore) : ""), 16, best ? Green : Ink, best).Gap(4); }
            if (_g.MissionsDone > 0) Text(b, _g.MissionsDone == 1 ? "Mission done! Collect it in the menu." : _g.MissionsDone + " missions done! Collect them in the menu.", 16, Purple, true).Gap(4);
            if (!doubled && r.Coins > 0 && _g.Ads.RewardReady) Btn(b, Green, 58, "Watch for +" + r.Coins, 22, () => _g.DoubleCoins(ok => { if (ok) Win(s, true); else Toast("No reward this time"); }), "video").Gap(12);
            var row = Box(b, true).Gap(12); var sh = Btn(row, Cream, 64, () => Device.Share("I rolled through level " + lv.Number + " of " + GameInfo.Title + "! " + GameInfo.StoreUrl)).Size(64, -1); sh.style.marginRight = 10; Icon(sh, "share", 26, Ink); var n = Btn(row, Gold, 64, "Next", 28, _g.Next).Grow(); Pulse(n, .02f); Icon(n, "next", 26, Ink).style.marginLeft = 6; if (r.Stars < 3 && !bonus) Btn(b, Cream, 48, "Play again for 3 stars", 17, _g.PlayAgain, "restart").Gap(10);
        }
        static void Fact(VisualElement p, string name, string v, bool star) { var f = Box(p).Grow().Bg(Sand).Round(14).Pad(6, 2); f.style.alignItems = Align.Center; f.style.marginLeft = f.style.marginRight = 4; Icon(f, "star", 26, star ? Hex(0xFFB31A) : Tan); Text(f, name, 15, Ink); Text(f, v, 19, Ink, true); }
        public void BossIntro()
        {
            var th = Theme.All[LevelBuilder.WorldOf(_g.Level)]; var c = Column(Page(BossIntro, _g.ShowMenu, Clear, true)); Text(c, "Boss level", 22, Gold, true); Title(c, th.BossName, 48); PopIn(Card(c, out var b).Gap(18));
            string[] say = { "Reach the finish before Rumble catches you", "Cross the busy harbour in one piece", "Slip between the rolling carts", "Outrun the Night Matatu", "Stay ahead of the Giant Snowball" }; Text(b, say[LevelBuilder.WorldOf(_g.Level)], 19, Ink); Btn(b, Gold, 66, "Start", 30, _g.Begin, "play").Gap(14);
        }
        /// <summary>The start of the story, shown once before the very first level.</summary>
        public void Intro(Action done)
        {
            var c = Column(Page(() => Intro(done), done, Hex(0x2A1450))); c.style.alignItems = Align.Center; Title(c, "The great lantern has gone out", 40).Arrive(0, -50); Pic(c, "map4", 280, 244).Arrive(0, 40, .15f); Text(c, "Your ball holds the last spark. Carry it from the savanna, past the sea, the market and the city, up to the summit.", 19, Cream).Arrive(0, 40, .4f); Btn(c, Gold, 66, "Let's roll", 28, done, "play").Size(300, -1).Gap(20).Arrive(0, 60, .7f);
        }
        /// <summary>Asks once for a rating, after a boss.</summary>
        public void Rate(Action done)
        {
            var c = Column(Page(() => Rate(done), done, Clear, true)); Title(c, "Boss beaten!", 44); PopIn(Card(c, out var b).Gap(16)); Text(b, "Would you like to rate the game? It helps other players to find us.", 18, Ink); Btn(b, Gold, 62, "Rate on Google Play", 22, () => { Application.OpenURL(GameInfo.StoreUrl); done(); }, "star").Gap(14); Btn(b, Cream, 54, "Not now", 20, done).Gap(12);
        }
        /// <summary>Asks once, after the first daily reward. The phone's own question follows only after a yes.</summary>
        void AskReminder()
        {
            void Done(bool yes) { D.AskedReminder = true; D.Reminder = yes; _g.Save(); if (yes) Reminder.Ask(ok => { D.Reminder = ok; _g.Save(); }); Daily(); }
            var c = Column(Page(AskReminder, () => Done(false), Clear, true)); Title(c, "Remind you?", 42); PopIn(Card(c, out var b).Gap(16)); Icon(b, "reward", 54, Teal).style.alignSelf = Align.Center; Text(b, "We can send one short message when tomorrow's reward is ready. You can turn it off in the settings.", 18, Ink).Gap(10); Btn(b, Gold, 62, "Yes, remind me", 24, () => Done(true), "check").Gap(14); Btn(b, Cream, 54, "No thanks", 20, () => Done(false)).Gap(12);
        }
        public void WorldOpen(Action done, bool next)
        {
            int w = LevelBuilder.WorldOf(_g.Level) + 1; var th = Theme.All[w]; var sky = Hex(th.SkyMid); var ink = InkOn(sky); var p = Page(() => WorldOpen(done, next), _g.ShowMenu, sky); var c = Column(p); c.style.alignItems = Align.Center; Text(c, "New world", 24, ink, true); Title(c, th.Name, 46); Pic(c, "map" + w, 330, 288); Text(c, th.Story, 18, ink);
            var b = Box(c).Size(330, -1).Gap(18); Btn(b, Gold, 66, "Play level " + (w * 20 + 1), 25, () => _g.Play(w * 20 + 1), "play"); if (next) Btn(b, Cream, 54, "See the map", 20, Map, "map").Gap(12); else Btn(b, Cream, 54, "Not now", 20, done).Gap(12);
        }
        public void GameFinished(Action done)
        {
            var p = Page(() => GameFinished(done), _g.ShowMenu, Hex(0x2A1450)); var c = Column(p); c.style.alignItems = Align.Center; Title(c, "The lantern is lit!", 44); Pic(c, "map4", 330, 288); Text(c, "You carried the spark from the savanna to the summit. Go back for every star and lantern piece.", 18, Cream); Btn(c, Gold, 64, "Hooray!", 28, done).Size(300, -1).Gap(18);
        }
        public void NewBall(string id, Action done)
        {
            var d = Balls.All[Balls.IndexOf(id)]; var p = Page(() => NewBall(id, done), done, Purple); var c = Column(p); c.style.alignItems = Align.Center; Title(c, "New ball!", 46); var pic = Pic(c, "Balls/" + id, 220); PopIn(pic); Title(c, d.Name, 34); Text(c, d.How, 17, Cream).Gap(4);
            var b = Box(c).Size(300, -1).Gap(20); Btn(b, Gold, 64, "Use it now", 26, () => { _g.Rules.UseBall(Balls.IndexOf(id)); _g.Save(); done(); }); Btn(b, Cream, 54, "Keep my ball", 20, done).Gap(12);
        }

        // ---------- daily reward, shop, settings ----------
        void Daily()
        {
            var c = Column(Page(Daily, _g.ShowMenu, Clear, true)); Title(c, "Daily reward", 40); var card = Card(c, out var b).Gap(14); Text(b, "Come back each day. Rewards get bigger.", 16, Ink); bool ready = _g.DailyReady; int now = D.DailyIndex; if (!ready && now == 0) now = 7; var grid = Box(b, true).Gap(10); grid.style.flexWrap = Wrap.Wrap;
            for (int i = 0; i < 7; i++)
            {
                bool got = i < now, today = i == now && ready; var e = Box(grid).Bg(got ? Hex(0xD9ECD2) : today ? Gold : Sand).Round(18).Border(3, today ? Ink : Hex(0xE3C594)).Pad(6, 2); e.style.alignItems = Align.Center; e.style.marginLeft = e.style.marginRight = Length.Percent(1); e.style.marginBottom = 8;
                e.style.width = Length.Percent(i == 6 ? 98 : 31.3f); Text(e, today ? "Today" : "Day " + (i + 1), 15, Ink); if (got) Icon(e, "check", 34, Green); else if (i == 6 && !D.Balls.Contains("goldlion")) { var r = Box(e, true).Center(); Pic(r, "Balls/goldlion", 50); Text(r, "Golden Lion ball", 17, Ink, true).style.marginLeft = 8; } else Pic(e, "coin", 34); Text(e, Progress.Daily[i].ToString(), 19, Ink, true);
            }
            if (ready) Btn(b, Gold, 62, "Collect " + Progress.Daily[D.DailyIndex], 26, () => { var fresh = new List<string>(); _g.Rules.ClaimDaily(_g.Today, fresh); _g.Save(); _g.Sound.Play("coins"); if (fresh.Count > 0) NewBall(fresh[0], _g.ShowMenu); else if (!D.AskedReminder && Reminder.Possible) AskReminder(); else Daily(); }).Gap(6); else { Text(b, "Come back tomorrow for the next one.", 16, Ink); Btn(b, Cream, 54, "Back", 22, _g.ShowMenu).Gap(8); }
        }
        void Missions()
        {
            var ms = _g.Rules.Missions; ms.Refresh(_g.Today); var c = Column(Page(Missions, _g.ShowMenu, Clear, true)); Title(c, "Daily missions", 40); Card(c, out var b).Gap(14); Text(b, "Three small goals, new every day.", 16, Ink);
            for (int i = 0; i < Core.Missions.Count; i++)
            {
                int k = i; bool paid = D.MissionPaid[i]; var r = Box(b, true).Bg(paid ? Hex(0xD9ECD2) : Sand).Round(18).Pad(10, 12).Gap(10); r.style.alignItems = Align.Center; var v = Box(r).Grow(); Text(v, ms.Text(i), 17, Ink, true).style.unityTextAlign = TextAnchor.MiddleLeft;
                var low = Box(v, true).Gap(5); low.style.alignItems = Align.Center; Bar(low, 110, out var fill); fill.style.width = 104f * ms.Have(i) / Mathf.Max(1, D.MissionNeed[i]); Text(low, ms.Have(i) + " of " + D.MissionNeed[i], 14, Ink).style.marginLeft = 8;
                if (paid) Icon(r, "check", 34, Green); else if (ms.CanCollect(i)) Pulse(Btn(r, Gold, 50, "+" + Core.Missions.Pay[i], 20, () => { bool all = D.MissionBonus; ms.Collect(k); _g.Save(); _g.Sound.Play("coins"); Missions(); if (!all && D.MissionBonus) Toast("All done! +" + Core.Missions.AllBonus); })); else { Pic(r, "coin", 26).style.marginRight = 4; Text(r, Core.Missions.Pay[i].ToString(), 19, Ink, true); }
            }
            Text(b, D.MissionBonus ? "All three done. Come back tomorrow for new ones." : "Collect all three for " + Core.Missions.AllBonus + " extra coins.", 16, Ink).Gap(12); Btn(b, Cream, 54, "Back", 22, _g.ShowMenu).Gap(10);
        }
        void Shop(int tab)
        {
            _shopTab = tab; if (_shopBall < 0) _shopBall = Balls.IndexOf(D.Ball); var p = Page(() => Shop(_shopTab), _g.ShowMenu, tab == 0 ? Clear : Teal); Head(p, "Shop", _g.ShowMenu, true).Pad(20, 16); var t = Box(p, true).Pad(0, 13); string[] names = { "Balls", "Trails", "Coins" };
            for (int i = 0; i < 3; i++) { int k = i; var b = Btn(t, i == tab ? Gold : Cream, 46, names[i], 20, () => Shop(k)).Grow(); b.style.marginLeft = b.style.marginRight = 3; }
            if (tab == 0) { ShopBalls(p); return; } var body = Box(p).Grow().Pad(10, 16); if (tab == 1) ShopTrails(body); else ShopCoins(body);
        }
        static ScrollView Scroll(VisualElement p) { var s = new ScrollView(ScrollViewMode.Vertical) { verticalScrollerVisibility = ScrollerVisibility.Hidden, touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped }.Grow(); s.contentContainer.style.flexDirection = FlexDirection.Row; s.contentContainer.style.flexWrap = Wrap.Wrap; p.Add(s); return s; }
        void ShopBalls(VisualElement p)
        {
            var b = Balls.All[_shopBall]; bool own = _g.Rules.Owns(b), used = D.Ball == b.Id; _g.LookAtShop(true, _shopBall);
            // The chosen ball turns in the real world above the list.
            var gap = Box(p); gap.pickingMode = PickingMode.Ignore; gap.style.height = Length.Percent(30); var low = Box(p).Grow().Bg(Teal).Pad(10, 16); low.style.borderTopLeftRadius = low.style.borderTopRightRadius = 26; low.style.borderTopWidth = 4; low.style.marginBottom = -_safe.y / _panel.scale; low.style.paddingBottom = 10 + _safe.y / _panel.scale; low.style.borderTopColor = Ink; p = low; var top = Box(p, true); top.style.alignItems = Align.Center; var name = Title(Box(top).Grow(), b.Name, 27); name.style.unityTextAlign = TextAnchor.MiddleLeft; var r = Box(top).Size(176, -1);
            if (!own && b.Price <= 0) { Text(r, b.How, 15, Cream).style.unityTextAlign = TextAnchor.MiddleLeft; if (_g.Rules.Goal(b.Id, out int have, out int need)) { Bar(r, 170, out var fill).Gap(4); fill.style.width = 164f * have / need; Text(r, have + " of " + need, 14, Cream); } } else Btn(r, used ? Cream : Gold, 54, used ? "In use" : own ? "Use it" : "Buy for " + b.Price.ToString("N0"), 20, () => { if (own) _g.Rules.UseBall(_shopBall); else if (_g.Rules.BuyBall(_shopBall) == Buy.NotEnoughCoins) { Toast("Not enough coins"); return; } else _g.Sound.Play("coins"); _g.Save(); Shop(0); });
            var s = Scroll(p); var last = (BallGroup)(-1); string[] g = { "Starter", "Common", "Rare", "Legendary", "Earned with stars and rewards", "Lantern pieces" };
            for (int i = 0; i < Balls.All.Length; i++)
            {
                int k = i; var d = Balls.All[i]; if (d.Group != last) { last = d.Group; if (i > 0) { var h = Text(s, g[(int)last], 18, Cream, true).Gap(8); h.style.width = Length.Percent(100); h.style.unityTextAlign = TextAnchor.MiddleLeft; } }
                bool o = _g.Rules.Owns(d); var e = Btn(s, k == _shopBall ? Gold : Cream, 112, () => { _shopBall = k; Shop(0); }).Pad(4, 2); e.style.paddingBottom = 9; e.style.flexDirection = FlexDirection.Column; e.style.width = Length.Percent(31.3f); e.style.marginLeft = e.style.marginRight = Length.Percent(1); e.style.marginTop = 7; Pic(e, "Balls/" + d.Id, 58); Text(e, d.Name, 14, Ink); Text(e, D.Ball == d.Id ? "In use" : o ? "Owned" : d.Price > 0 ? d.Price.ToString("N0") : "Locked", 14, D.Ball == d.Id && k != _shopBall ? Green : Ink);
                if (k == _shopBall && k > 8) s.schedule.Execute(() => s.ScrollTo(e)).StartingIn(40);
            }
        }
        void ShopTrails(VisualElement p)
        {
            var s = Scroll(p);
            for (int i = 0; i < Progress.Trails.Length; i++)
            {
                int k = i; var d = Progress.Trails[i]; bool own = D.Trails.Contains(d.Id), used = D.Trail == d.Id; var e = Btn(s, used ? Gold : Cream, 118, () => { if (own) _g.Rules.UseTrail(k); else if (_g.Rules.BuyTrail(k) == Buy.NotEnoughCoins) { Toast("Not enough coins"); return; } else _g.Sound.Play("coins"); _g.Save(); Shop(1); }).Pad(8, 4); e.style.paddingBottom = 12; e.style.flexDirection = FlexDirection.Column; e.style.width = Length.Percent(48); e.style.marginLeft = e.style.marginRight = Length.Percent(1); e.style.marginTop = 8;
                var dots = Box(e, true).Size(-1, 44); dots.style.alignItems = Align.Center; for (int j = 0; j < 6 && d.Price > 0; j++) { float z = 10 + j * 4; var c = d.Id == "rainbow" ? Color.HSVToRGB(j / 6f, .7f, 1) : Color.Lerp(Hex(d.ColorB), Hex(d.ColorA), j / 5f); dots.Add(new VisualElement { pickingMode = PickingMode.Ignore }.Size(z, z).Round(z / 2).Bg(c).Border(1.5f, Ink)); }
                Text(e, d.Name, 18, Ink, true); Text(e, used ? "In use" : own ? "Owned" : d.Price.ToString("N0") + " coins", 15, Ink);
            }
        }
        void ShopCoins(VisualElement p)
        {
            if (!_g.Store.Ready) { Pic(p, "coin", 90).Gap(40).style.alignSelf = Align.Center; Text(p, "The coin shop needs the internet and Google Play. Everything else works offline.", 18, Cream).Gap(14); p.schedule.Execute(() => { if (_g.Store.Ready) Shop(2); }).Every(500); return; }
            var s = Scroll(p); void Row(string id, string name, string sub) { var b = Btn(s, Cream, 92, () => { int at = _page; _g.Store.Buy(id, ok => { _g.Save(); if (at != _page) return; if (ok) { _g.Sound.Play("coins"); Shop(2); } else Toast("Not bought"); }); }).Gap(10); b.style.width = Length.Percent(100); if (id != Progress.RemoveAdsId) Pic(b, "coin", 46); else Icon(b, "shield", 42, Green); var v = Box(b).Grow(); v.style.marginLeft = 12; Text(v, name, 21, Ink, true).style.unityTextAlign = TextAnchor.MiddleLeft; Text(v, sub, 14, Ink).style.unityTextAlign = TextAnchor.MiddleLeft; Text(b, _g.Store.Price(id) ?? "", 20, Ink, true); }
            if (!D.NoAds) Row(Progress.RemoveAdsId, "Remove Ads", "No ads between levels. Pay once, keep it forever."); string[] sub_ = { "Handful of coins", "Bag of coins", "Cart of coins" }; for (int i = 0; i < Progress.Packs.Length; i++) Row(Progress.Packs[i].Id, Progress.Packs[i].Coins.ToString("N0"), sub_[i]);
        }
        void Settings(Action back)
        {
            var c = Column(Page(() => Settings(back), back, Clear, true)); Title(c, "Settings", 40); Card(c, out var b).Gap(14); var on4 = Box(b, true); on4.style.flexWrap = Wrap.Wrap; on4.style.justifyContent = Justify.SpaceBetween; void Row(string n, bool on, Action<bool> set) { var r = Box(on4, true); r.style.width = Length.Percent(47); r.style.justifyContent = Justify.SpaceBetween; r.style.alignItems = Align.Center; r.style.marginBottom = 10; Text(r, n, 15, Ink); Switch(r, on, v => { set(v); _g.Save(); }); }
            Row("Sound", D.Sound, v => D.Sound = v); Row("Music", D.Music, v => D.Music = v); Row("Vibration", D.Vibration, v => { D.Vibration = v; if (v) Device.Buzz(40); }); if (Reminder.Possible) Row("Reminder", D.Reminder, v => { D.AskedReminder = true; D.Reminder = v; if (v) Reminder.Ask(ok => { if (ok) return; D.Reminder = false; _g.Save(); Settings(back); Toast("Turned off on this phone"); }); });
            Row("Ghost ball", D.Ghost, v => D.Ghost = v); Text(b, "Graphics quality", 18, Ink).style.unityTextAlign = TextAnchor.MiddleLeft; var q = Box(b, true).Gap(4); string[] n3 = { "Auto", "Low", "Mid", "High" }; int sel = D.AutoQuality ? 0 : D.Quality + 1; for (int i = 0; i < 4; i++) { int k = i; var e = Btn(q, sel == i ? Teal : Sand, 46, () => { _g.SetQuality(k); Settings(back); }).Grow(); e.style.marginLeft = e.style.marginRight = 3; Text(e, n3[i], 17, sel == i ? Color.white : Ink); }
            Text(b, "Swipe sensitivity", 18, Ink).Gap(12).style.unityTextAlign = TextAnchor.MiddleLeft; var w = Box(b, true).Gap(4); string[] ns = { "Slow", "Normal", "Fast" }; float[] vs = { .75f, 1f, 1.3f }; for (int i = 0; i < 3; i++) { float v = vs[i]; bool on = Mathf.Abs(D.Swipe - v) < .05f; var e = Btn(w, on ? Teal : Sand, 46, () => { D.Swipe = v; _g.Save(); Settings(back); }).Grow(); e.style.marginLeft = e.style.marginRight = 3; Text(e, ns[i], 17, on ? Color.white : Ink); }
            var two = Box(b, true).Gap(12); void Small(string n, Action f) { var e = Btn(two, Cream, 46, n, 15, f).Grow().Pad(4, 4); e.style.paddingBottom = 9; e.style.marginLeft = e.style.marginRight = 3; } if (_g.Store.Ready) Small("Restore", () => _g.Store.Restore(ok => { _g.Save(); Toast(ok ? D.NoAds ? "Restored" : "Nothing to restore" : "Try again later"); })); if (_g.Ads.PrivacyChoice) Small("Ad choices", _g.Ads.ShowPrivacy); if (GameInfo.PrivacyUrl != "") Small("Privacy", () => Application.OpenURL(GameInfo.PrivacyUrl));
            Btn(b, Gold, 58, "Done", 24, () => back(), "check").Gap(14); Text(b, "Version " + Application.version, 13, Ink).Gap(8);
        }
    }
}
