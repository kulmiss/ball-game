using System;
using System.Collections;
using System.Collections.Generic;
using BallGame.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BallGame
{
    /// <summary>Starts everything and moves the player between menus and levels.</summary>
    public sealed class Game : MonoBehaviour
    {
        public enum Mode { Menu, Playing, Paused, Over }
        public SaveData Data { get; private set; }
        public Progress Rules { get; private set; }
        public Sound Sound { get; private set; }
        public GameView View { get; private set; }
        public IAds Ads = new NoAds();
        public IStore Store = new NoStore();
        public Mode Now { get; private set; }
        public int Level { get; private set; }
        public LevelReward Reward { get; private set; }

        /// <summary>Test use only: plays instead of the finger.</summary>
        public Func<System.Numerics.Vector2> Robot;

        Screens _ui; UniversalRenderPipelineAsset _pipe; Vector2 _swipe; float _endT; bool _ending; int _loadedFor = -1; float _menuT;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { new GameObject("Game").AddComponent<Game>(); }

        void Awake()
        {
            // Numbers look the same everywhere. Some countries part thousands with a sign that the game's font does not have.
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            Application.targetFrameRate = 60; QualitySettings.vSyncCount = 0;
            Data = SaveStore.Load(); Rules = new Progress(Data); Rules.Award(null); Remind(false);
            Now = Mode.Over; Ads = new NoAds();
            var cam = new GameObject("Camera") { tag = "MainCamera" }.AddComponent<Camera>(); cam.gameObject.AddComponent<AudioListener>(); cam.nearClipPlane = 0.2f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color32(243, 112, 58, 255);
            var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional;
            RenderSettings.sun = sun;
            _ui = new GameObject("Screens").AddComponent<Screens>(); _ui.Setup(this); _ui.Splash();
            Sound = new GameObject("Sound").AddComponent<Sound>(); Sound.Data = Data;
            View = new GameObject("View").AddComponent<GameView>(); View.Cam = cam; View.Sun = sun;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset a) { _pipe = Instantiate(a); QualitySettings.renderPipeline = _pipe; }
            UiKit.Click = () => Sound.Play("click", 0.7f);
        }
        void Start() => StartCoroutine(FirstScreen());
        /// <summary>The splash screen shows at once. Everything else loads behind it, in small steps.</summary>
        IEnumerator FirstScreen()
        {
            yield return null; yield return null; float first = Time.realtimeSinceStartup; yield return View.Setup(); NewGuard(); float set = Time.realtimeSinceStartup; _ui.Loaded(.2f);
            yield return Prepare(Data.Unlocked, k => _ui.Loaded(.2f + .7f * k)); float level = Time.realtimeSinceStartup; View.SetBall(Balls.IndexOf(Data.Ball)); yield return View.Warm(); _ui.Loaded(1); yield return null; ShowMenu();
            Debug.Log($"[Start] first picture {first:0.00} s, shared parts {set:0.00}, first level {level:0.00}, menu {Time.realtimeSinceStartup:0.00}"); yield return null; yield return null;
            // Ads, shop and counting wait until the menu is there. In the editor ads are only pretended, so that the play test never waits for one.
            var ads = Application.isEditor ? null : Services.MakeAds?.Invoke(); Ads = ads ?? (Debug.isDebugBuild ? new PretendAds() : (IAds)new NoAds()); yield return null; if (!Application.isEditor) Store = Services.MakeStore?.Invoke(GiveOrder) ?? Store; yield return null; Services.Counts = (Application.isEditor ? null : Services.MakeCounts?.Invoke()) ?? new NoCounts();
            yield return Sound.Ready();
        }

        /// <summary>Hands out a purchase once and saves. True also if this order was handled before, so that the store can close it.</summary>
        bool GiveOrder(string product, string order) => ((order != null && Data.Orders.Contains(order)) || Rules.Deliver(product, order)) && Save();   // not stored on the phone: the store keeps it open and tries again
        public bool Save() => SaveStore.Write(Data);
        void OnApplicationPause(bool away) { if (Data == null) return; Remind(away); if (!away) { NewDay(); return; } Save(); if (Now == Mode.Playing && !_ending) Pause(); }
        int _day;
        /// <summary>The app was kept open since yesterday: the menu shows today's reward and goals.</summary>
        void NewDay() { if (Now != Mode.Menu || _day == Today) return; _day = Today; Rules.Missions.Refresh(Today); _ui.Again(); }
        /// <summary>Something lies over the game, such as the privacy form or the phone's own menu.</summary>
        void OnApplicationFocus(bool here) { if (!here && !Application.isEditor && Now == Mode.Playing && !_ending) Pause(); }
        void OnApplicationQuit() { if (Data != null) Save(); }

        /// <summary>Plans the message for tomorrow when the player leaves, and takes it back when they return.</summary>
        void Remind(bool leaving) { if (leaving && Data.Reminder) Reminder.Plan(Progress.ReminderAt(DateTime.Now), GameInfo.Title, "Your daily reward is ready. Come and collect it!"); else Reminder.Cancel(); }
        // ---------- smoothness and detail ----------
        SpeedGuard _guard; bool _slowNoted; int _fastLevels; readonly EvenClock _clock = new EvenClock();
        /// <summary>Starts watching the speed again, with the detail this phone had last time. A new phone starts with what its chips can show.</summary>
        void NewGuard()
        {
            string phone = "2 " + SystemInfo.deviceModel; if (Data.DetailFor != phone || Data.Detail < 0) { Data.DetailFor = phone; Data.SlowStarts = 0; Data.Detail = PhoneClass.Detail(SystemInfo.graphicsDeviceName, SystemInfo.systemMemorySize); }
            // Low, medium and high are steps 1, 3 and 5 of the automatic detail. A phone that was too slow three times is not asked for more than 60 again.
            int d = Application.isEditor ? SpeedGuard.Most : Data.AutoQuality ? Data.Detail : 1 + Data.Quality * 2; _guard = new SpeedGuard(d, Application.isEditor || Data.SlowStarts >= 3 ? 60 : Device.BestRate, !Data.AutoQuality || Application.isEditor); _slowNoted = false; _fastLevels = 0; ApplyQuality();
            Debug.Log($"[Speed] {SystemInfo.graphicsDeviceName}, {SystemInfo.systemMemorySize} MB, screen {Device.BestRate:0}: detail {_guard.Detail}, {_guard.Target} pictures a second");
        }
        /// <summary>0 lets the game choose, 1 to 3 are low, medium and high.</summary>
        public void SetQuality(int k) { Data.AutoQuality = k == 0; if (k == 0) Data.Detail = -1; else Data.Quality = k - 1; Data.SlowStarts = 0; NewGuard(); Save(); }
        /// <summary>Shows one of the six details at once, for the pictures of the play test.</summary>
        public void ShowDetail(int d) { _guard = new SpeedGuard(d); ApplyQuality(); }
        void WatchSpeed() { if (Robot == null && Now == Mode.Playing && !Application.isEditor && _guard.Frame(Time.unscaledDeltaTime)) SpeedChanged(); }
        void SpeedChanged()
        {
            if (Data.AutoQuality) Data.Detail = _guard.Detail; if (_guard.GaveUpSpeed && !_slowNoted) { _slowNoted = true; Data.SlowStarts++; } ApplyQuality(); Debug.Log($"[Speed] detail {_guard.Detail}, {_guard.Target} pictures a second");
        }
        /// <summary>A folding phone was opened or closed, so another number of points is right.</summary>
        public void ScreenChanged() { _edges = false; if (_guard != null) { ApplyQuality(); _guard.Rest(); } }
        void ApplyQuality()
        {
            int d = _guard.Detail; Critters.Reach = d == 0 ? .6f : d == 1 ? .75f : 1; View.Far = d == 0 ? .75f : 1; View.Sun.shadows = d <= 1 ? LightShadows.None : LightShadows.Soft; View.Fine(d >= 4);
            QualitySettings.anisotropicFiltering = d >= 4 ? AnisotropicFiltering.ForceEnable : d >= 2 ? AnisotropicFiltering.Enable : AnisotropicFiltering.Disable;
            Application.targetFrameRate = _guard.Target; Device.WantRate(_guard.Target); if (_pipe == null) return;
            // Weaker phones draw fewer points than their screen has. A phone with a small screen keeps all of them.
            _pipe.renderScale = Mathf.Clamp(new[] { 620f, 740, 860, 1000, 1200, 1440 }[d] / Mathf.Max(1, Mathf.Min(Screen.width, Screen.height)), .5f, 1); _pipe.supportsHDR = d >= 4; _pipe.msaaSampleCount = d == 0 ? 1 : d <= 2 ? 2 : 4; _pipe.shadowDistance = d == 5 ? 60 : d == 4 ? 50 : d == 3 ? 38 : 28;
        }
        public int Today => Progress.DayOf(DateTime.Now);
        public bool DailyReady => Rules.DailyReady(Today);

        // ---------- racing the best run, and the daily missions ----------
        Ghost _best; readonly RunCounter _count = new RunCounter();
        /// <summary>For the winning screen: the time of this run, the best one before it (0 if none) and how many missions it finished.</summary>
        public float RunTime { get; private set; } public float BestBefore { get; private set; } public int MissionsDone { get; private set; }
        void ReadyToRace() { _count.Clear(); _best = View.Sim.Level.Kind == LevelKind.Bonus ? null : SaveStore.ReadGhost(View.Sim.Level); View.Race(Data.Ghost ? _best : null); }
        void KeepBest(Sim sim)
        {
            var run = sim.Rec?.Done; RunTime = run?.Time ?? 0; BestBefore = _best?.Time ?? 0; if (run == null || (_best != null && run.Time >= _best.Time)) return; _best = run; SaveStore.WriteGhost(Level, run);
        }

        // ---------- moving between screens ----------
        bool _loading;
        /// <summary>True while a level loads.</summary>
        public bool Busy => _loading;
        public void ShowMenu()
        {
            if (_loading) return; if (_loadedFor != Data.Unlocked) { _ui.Loading(); StartCoroutine(LoadThenMenu()); return; }
            Now = Mode.Menu; _day = Today; Rules.Missions.Refresh(Today); View.Race(null); View.Sim.Restart(); View.Rig.Snap(true); _shopShown = -1; View.SetBall(Balls.IndexOf(Data.Ball)); _ui.Menu(); Sound.Tune("menu");
        }
        IEnumerator LoadThenMenu() { yield return Prepare(Data.Unlocked, _ui.Loaded); ShowMenu(); }
        /// <summary>Gets a level ready. Nothing is drawn or steered meanwhile.</summary>
        IEnumerator Prepare(int level, Action<float> done)
        {
            Now = Mode.Over; _ending = false; if (_loadedFor == level) { View.Sim.Restart(); View.Rig.Snap(true); _loading = false; yield break; }
            _loading = true; _loadedFor = -1; yield return null; yield return View.Load(level, done); _loadedFor = level; _loading = false;
        }
        public void Play(int level)
        {
            if (_loading || !Rules.CanPlay(level)) return; Level = level; if (_loadedFor != level) _ui.Loading(); _loading = true; StartCoroutine(LoadThenPlay());   // from here on a second tap does nothing
        }
        IEnumerator LoadThenPlay()
        {
            yield return Prepare(Level, _ui.Loaded); View.SetBall(Balls.IndexOf(Data.Ball)); View.SetTrail(Data.Trail); Sound.Tune("world" + View.Sim.Level.World);
            if (View.Sim.Level.Kind == LevelKind.Boss) { View.Draw(0, 0, true); _ui.BossIntro(); } else if (Level == 1 && !Data.SeenIntro) { Data.SeenIntro = true; Save(); _ui.Intro(Begin); } else Begin();
        }
        public void Begin() { if (Robot == null && !Application.isEditor) { if (_guard.Target > 60 && ++_fastLevels >= 5) Data.SlowStarts = 0; if (_guard.NextLevel()) SpeedChanged(); } ReadyToRace(); Services.Counts.LevelStart(Level); Roll(); if (Rules.NeedsShield(Level)) { View.Sim.Shield = true; _ui.Toast("Free shield!"); } }
        void Roll() { _swipe = Vector2.zero; _ending = false; Now = Mode.Playing; _guard.Rest(); _ui.Hud(); }
        public void Restart() { View.Sim.Restart(); View.Rig.Snap(); Begin(); }
        public void Pause() { if (Now != Mode.Playing || _ending) return; Now = Mode.Paused; _ui.Pause(); }
        public void Resume() { _swipe = Vector2.zero; Now = Mode.Playing; _ui.Hud(); }
        
        // ---------- ads ----------
        int _adNo; bool _adOpen; float _adT;
        /// <summary>Holds all buttons until the ad is over, so that a second tap cannot start anything behind it.</summary>
        void WithReward(Action<bool> done) { if (_adOpen) return; int no = OpenAd(); Ads.ShowReward(ok => { if (CloseAd(no)) done(ok); }); _adFail = () => done(false); if (!_adOpen) _adFail = null; }
        void Between(Action<bool> done) { if (_adOpen) return; int no = OpenAd(); Ads.ShowBetweenLevels(shown => { if (CloseAd(no)) done(shown); }); _adFail = () => done(false); if (!_adOpen) _adFail = null; }
        Action _adFail;
        int OpenAd() { _adOpen = true; _adT = 0; _ui.Block(true); return ++_adNo; }
        bool CloseAd(int no) { if (!_adOpen || no != _adNo) return false; _adOpen = false; _adFail = null; _ui.Block(false); return true; }
        /// <summary>The game stands still behind a real ad. If it keeps running, the ad never came, and the player must not wait forever.</summary>
        void WatchAd() { if (!_adOpen || !Application.isFocused || (_adT += Mathf.Min(.1f, Time.unscaledDeltaTime)) < 10) return; var go = _adFail; CloseAd(_adNo); AudioListener.pause = false; go?.Invoke(); }

        public void ContinueAfterAd() => WithReward(ok => { if (!ok) { _ui.Toast("No reward this time"); return; } View.Sim.Continue(); View.Rig.Snap(); Roll(); });
        public void SkipAfterAd() => WithReward(ok => { if (ok && Rules.Skip(Level)) { Services.Counts.LevelSkip(Level); Save(); Play(Level + 1); } else _ui.Toast("No reward this time"); });
        public void DoubleCoins(Action<bool> done) => WithReward(ok => { if (ok) { Rules.AddCoins(Reward.Coins); Save(); } done(ok); });
        /// <summary>From the score screen: maybe an ad, then a new world, new balls, and the next level.</summary>
        public void Next()
        {
            void Onward() { if (Level < LevelBuilder.LevelCount) Play(Level + 1); else ShowMenu(); }
            if (Rules.AdDue(Level)) Between(shown => { if (shown) { Rules.AdShown(); Save(); } Celebrate(Onward, true); }); else Celebrate(Onward, true);
        }
        /// <summary>The other two ways to leave the score screen. They show what was won too.</summary>
        public void PlayAgain() => Celebrate(() => Play(Level), false);
        public void LeaveWin() => Celebrate(ShowMenu, false);
        void Celebrate(Action last, bool next)
        {
            var steps = new Queue<Action<Action>>(); var r = Reward;
            if (next && GameInfo.InStore && !Data.AskedReview && LevelBuilder.KindOf(Level) == LevelKind.Boss) { Data.AskedReview = true; Save(); steps.Enqueue(_ui.Rate); }
            foreach (var id in r.NewBalls) { var b = id; steps.Enqueue(d => _ui.NewBall(b, d)); }
            if (r.FinishedGame) steps.Enqueue(_ui.GameFinished); else if (r.OpenedWorld) steps.Enqueue(d => _ui.WorldOpen(d, next));   // last, because its map button leaves this row
            void Run() { if (steps.Count > 0) steps.Dequeue()(Run); else last(); }
            Run();
        }

        // ---------- every frame ----------
        /// <summary>Finger movement in screen widths, right and up are positive.</summary>
        public void Swipe(Vector2 v) => _swipe += v;

        float _backT;
        /// <summary>Android's "back". After the swipe from the edge, Unity can leave the key down for ever, and the next "back" would do nothing. So a key that stays down is let go here.</summary>
        void BackKey()
        {
            var keys = Keyboard.current; if (keys == null) return; if (keys.escapeKey.wasPressedThisFrame) { _backT = 0; if (!_adOpen) _ui.Back(); }
            if (!keys.escapeKey.isPressed) _backT = 0; else if ((_backT += Time.unscaledDeltaTime) > .6f) { _backT = 0; InputSystem.ResetDevice(keys); }
        }
        int _stay = int.MinValue; bool _edges;
        void Update()
        {
            BackKey(); WatchAd();
            // The screen stays on while a ball rolls. A game that was left in a menu lets the phone sleep.
            int stay = Now == Mode.Menu || Now == Mode.Paused || (Now == Mode.Over && !_ending && !_loading) ? SleepTimeout.SystemSetting : SleepTimeout.NeverSleep; if (stay != _stay) Screen.sleepTimeout = _stay = stay;
            bool edges = Now == Mode.Playing; if (edges != _edges) Device.KeepEdges(_edges = edges);
            var sim = View.Sim; if (_loading || sim == null) return; float dt = Application.isEditor ? Time.deltaTime : _clock.Next(Time.deltaTime, _guard.Target);
            if (Now == Mode.Menu) { View.Draw(1, dt, false); _menuT += dt; View.MenuCamera(_menuT); Sound.Roll(0, false); return; }
            if (Now == Mode.Paused || (Now == Mode.Over && !_ending)) { Sound.Roll(0, false); return; }
            var s = _swipe * Data.Swipe; _swipe = Vector2.zero; float k = 1;
            if (Robot == null) k = sim.Advance(dt, new System.Numerics.Vector2(s.x, s.y)); else for (int i = 0; i < 3; i++) sim.Step(Robot());
            foreach (var e in sim.Events) { View.Rig.On(e); On(e); } sim.Events.Clear();
            View.Draw(k, dt, true); if (Now == Mode.Playing) _ui.TickHud(sim); WatchSpeed(); Sound.Roll(sim.Ball.V.Length(), sim.Ball.Grounded && sim.State == SimState.Rolling);
            if (_ending && (_endT -= dt) <= 0) { _ending = false; End(); }
        }
        /// <summary>Shows a ball of the shop in the 3D world behind the menu.</summary>
        public void LookAtShop(bool on, int ball = 0) { if (View == null) return; View.ShopLook = Critters.HideGreeters = on && Now == Mode.Menu; if (View.ShopLook && _shopShown != ball) { _shopShown = ball; View.SetBall(ball); } }
        int _shopShown = -1;
        void Buzz(int ms) { if (Data.Vibration) Device.Buzz(ms); }
        void Finishing(float wait) { if (_ending) return; _ending = true; _endT = wait; Score(); }
        void On(in SimEvent e)
        {
            var p = e.P.U();
            switch (e.Kind)
            {
                case Ev.Coin: Sound.Coin(); View.Burst(p, View.Sim.FireT > 0 ? 0xFF7A2E : 0xFFD23A, View.Sim.FireT > 0 ? 9 : 5); break;
                case Ev.Hit: Sound.Play("hit"); Buzz(35); View.Burst(p, 0xFFF6E0, 12); break;
                case Ev.Bump: Sound.Play("bump", 0.5f); break;
                case Ev.Land: if (e.Amount > 4) { Sound.Play("land", Mathf.Clamp01(e.Amount / 14)); View.Puff(p, 12); } break;
                case Ev.Fall: Sound.Play("fall"); Buzz(60); Finishing(1.6f); break;
                case Ev.Caught: Sound.Play("caught"); Buzz(90); _ui.Toast("Caught!"); Finishing(1.6f); break;
                case Ev.Near: Sound.Play("jump", .45f, 1.7f); Buzz(12); View.Burst(p, 0xFFFFFF, 10); _ui.Toast("Close! +" + Sim.CoinsPerNear); break;
                case Ev.Checkpoint: if (Data.Ghost && _best?.Lead((int)e.Amount, View.Sim.PlayTime) is float lead && View.Sim.Rec != null) _ui.Toast(Mathf.Abs(lead) < .05f ? "Neck and neck!" : lead.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).TrimStart('-') + (lead >= 0 ? " s ahead!" : " s behind")); Sound.Play("checkpoint", 0.8f); View.Burst(p, 0x5BE07A, 16); break;
                case Ev.Power: Sound.Play("power"); View.Burst(p, 0x5AC0F0, 16); break;
                case Ev.ShieldBreak: Sound.Play("shield"); Buzz(30); View.Burst(p, 0x7AC8FF, 20); break;
                case Ev.TileCrack: Sound.Play("crack", 0.7f); break;
                case Ev.Lantern: Sound.Play("lantern"); Buzz(40); View.Burst(p, 0xFFB31A, 30); _ui.Toast("Lantern piece!"); break;
                case Ev.Finish: Sound.Play("jump"); View.Cheer(p); _ui.Toast("Swipe!"); break;
                case Ev.PadLand: Sound.Play("win"); Buzz(50); View.Cheer(p); _ui.Toast("x" + (int)e.Amount + "!"); Finishing(2f); break;
                case Ev.TimeUp: Sound.Play(View.Sim.Level.Kind == LevelKind.Bonus ? "win" : "fall"); _ui.Toast("Time up!"); Finishing(1.4f); break;
                case Ev.Form: { var f = (Form)(int)e.Amount; Sound.Play(f == Form.Normal || f == Form.Tiny ? "shrink" : "grow", .8f, f == Form.Balloon ? 1.25f : 1); Buzz(25); View.Burst(p, Props.FormColor(f), 26); if (f != Form.Normal) _ui.Toast(f == Form.Giant ? "Giant!" : f == Form.Tiny ? "Tiny!" : "Balloon!"); break; }
                case Ev.Crush: Sound.Play("smash"); Buzz(45); View.Burst(p, 0xFFC93A, 22); View.Puff(p, 18); break;
                case Ev.Combo: Sound.Play("click", .35f, Mathf.Pow(2, Mathf.Min(e.Amount, 12) / 12f)); break;
                case Ev.Fire: Sound.Play("fire"); Buzz(60); View.Burst(p, 0xFF7A2E, 34); _ui.Toast("On fire! Coins x2"); break;
                case Ev.Spring: Sound.Play("jump", .9f, 1.15f); Buzz(25); View.Puff(p, 10); View.Burst(p, 0xFF7A2E, 14); break;
                case Ev.Dash: Sound.Play("power", .55f, 1.5f); View.Burst(p, 0x7FE8FF, 12); break;
                case Ev.Smash: Sound.Play("crack", .9f, .8f); Buzz(20); View.Burst(p, 0xE08A4A, 12); View.Puff(p, 8); break;
                case Ev.Animal: Sound.Cry((Beast)(int)e.Amount); View.Puff(p, 6); break;
                case Ev.Splash: Sound.Play("land", .9f, .7f); View.Splash(p); break;
                case Ev.Beaten: Sound.Play("fall"); Buzz(50); _ui.Toast("The rival won!"); Finishing(1.2f); break;
                case Ev.Short: Sound.Play("fall"); Buzz(50); _ui.Toast("Too few coins!"); Finishing(1.2f); break;
            }
            if (View.Sim.State == SimState.Won) Finishing(2.6f);
        }
        /// <summary>Counts and saves the run at once. The screen that shows it comes a moment later, and the phone may close the game before that.</summary>
        void Score()
        {
            var sim = View.Sim; bool bonus = sim.Level.Kind == LevelKind.Bonus; MissionsDone = Rules.Missions.Add(Today, _count.Take(sim, sim.State == SimState.Won || bonus)).Count; { bool won = sim.State == SimState.Won || bonus; Services.Counts.LevelEnd(Level, won, won ? sim.Stars : 0, Mathf.RoundToInt(sim.Progress * 100)); }
            if (sim.State == SimState.Won || bonus)
            {
                KeepBest(sim); Reward = Rules.Finish(sim.Level, sim.CoinsTaken, bonus ? 1 : sim.Mult, sim.Stars, sim.GotLantern, sim.NearMisses, sim.FireCoins); Save();
            }
            else { Rules.Fell(Level); Save(); }
        }
        void End()
        {
            Now = Mode.Over; var sim = View.Sim; if (sim.State == SimState.Won || sim.Level.Kind == LevelKind.Bonus) _ui.Win(sim); else { if (Rules.CanSkip(Level)) _ui.Skip(sim); else _ui.Fall(sim); if (MissionsDone > 0) _ui.Toast("Mission done!"); }
        }
    }
}
