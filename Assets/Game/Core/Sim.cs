using System;
using System.Collections.Generic;
using System.Numerics;

namespace BallGame.Core
{
    public enum SimState { Ready, Rolling, Jumping, Won, Fell, TimeUp }
    public enum Ev { Coin, Hit, Land, Fall, Checkpoint, Power, Finish, PadLand, ShieldBreak, TileCrack, Bump, Lantern, Caught, TimeUp, Near, Spring, Dash, Smash, Splash, Beaten, Short, Animal,
        /// <summary>The ball went through a magic gate, a giant smashed something, several tricks in a row, and the fire meter is full.</summary>
        Form, Crush, Combo, Fire }
    /// <summary>Why a run ended without a win.</summary>
    public enum Lost { No, Fell, Caught, Time, Rival, Coins }
    public struct SimEvent { public Ev Kind; public Vector3 P; public float Amount; }

    /// <summary>All numbers that change how the ball feels.</summary>
    public sealed class Feel
    {
        public float Gravity = 26f, LandBrake = 26f, LandBounce = .36f;
        /// <summary>Speed gained by a swipe as long as the screen is wide.</summary>
        public float PushForward = 13f, PushBack = 19f, PushSide = 17f;
        public float MaxSpeed = 21f, SideSpeed = 17f, BoostSpeed = 26f, JumpSpeed = 27f;
        /// <summary>Seconds for sideways and forward speed to fade.</summary>
        public float SideFade = 0.42f, RollFade = 7.5f;
        public float AirControl = 0.45f;
        /// <summary>Seconds over which a finger movement is spread, so that steering has no steps in it.</summary>
        public float SwipeEase = 0.035f;
        /// <summary>How fast a boss is when it is close behind.</summary>
        public float BossPace = 10.6f;
        public float Bounce = 0.22f, HitBounce = 0.75f, HitMin = 5.5f, HitMax = 13f;
    }

    public sealed class Sim
    {
        public const float Dt = 1f / 120f, R = Obstacle.BallR;
        public readonly LevelData Level;
        public Feel Feel = new Feel();
        public Ball Ball;
        public Quaternion Spin = Quaternion.Identity;
        public SimState State;
        public float Time, PlayTime;
        public int CoinsTaken, Falls, Mult = 1;
        /// <summary>Obstacles passed very closely without a touch. Each pays CoinsPerNear at the end, apart from the coins on the track.</summary>
        public int NearMisses; public const int CoinsPerNear = 5; const float NearGap = 0.6f;
        readonly float[] _near; readonly bool[] _nearDone;
        /// <summary>What the last magic gate made of the ball, and how big the ball is right now.</summary>
        public Form Form, Before; public float Size = R;
        public static float SizeOf(Form f) => f == Form.Giant ? 1.15f : f == Form.Tiny ? .22f : f == Form.Balloon ? .8f : R;
        /// <summary>The fire meter from 0 to 1. Near misses, jumps and smashed things fill it. When it is full the ball burns, and coins count double for a while.</summary>
        public float Heat, FireT; public const float FireTime = 8;
        /// <summary>Tricks in a row, and coins picked up while burning. Those are paid a second time at the end, but do not count for the stars.</summary>
        public int Combo, FireCoins; float _comboT, _airT;
        /// <summary>Power-ups picked up, for the daily missions.</summary>
        public int PowersTaken;
        /// <summary>Keeps the path of the ball so that a later try can race it. Empty while looking ahead.</summary>
        public GhostRecorder Rec;
        public bool UsedContinue, GotLantern;
        public float MagnetT, BoostT, GhostT; public bool Shield;
        public int LastCheckpoint;
        public bool[] CoinGone, PowerGone;
        /// <summary>Where the chasing boss is along the guide line.</summary>
        public float BossS; public bool BossOn;
        /// <summary>The middle of the boss on the track. BossS counts as if its nose were 1.6 before its middle; long ones stand further back, so that the ball is caught at the nose and not inside.</summary>
        public float BossMid => BossS - (Level.Boss == BossKind.Matatu ? 2.2f : Level.Boss == BossKind.Rhino ? .95f : .7f);
        public readonly List<SimEvent> Events = new List<SimEvent>();
        public bool Quiet;              // no events, used when looking ahead
        public Lost Why;
        /// <summary>The rival ball: where it is along the guide line and to the side.</summary>
        public float RivalS, RivalX; float _rivalV;
        /// <summary>The land and the water below the track. The game sets them, so that a fallen ball lands there. Water is far below zero where there is none.</summary>
        public Func<float, float, float> Ground { get => Level.Ground; set => Level.Ground = value; }
        public Func<float, float, float> Water { get => Level.Water; set => Level.Water = value; }
        bool _wet;
        /// <summary>How far a ball of a size at a place has to move to get out of a house, a trunk or a rock.</summary>
        public Func<Vector3, float, Vector3> PushOut;
        Vector3 _om;                    // how the ball turns
        float _jumpTime, _hitCool, _fallTime, _potCool, _landed; Vector3 _ground = Vector3.UnitY;
        Vector2 _swipe, _owed; float _acc;
        public Vector3 PrevP;
        /// <summary>A picture mostly falls between two steps. This says how far, from 0 to 1. Everything is drawn at that moment, or it would tremble next to the ball on fast screens.</summary>
        public float Between { get; private set; } = 1; Quaternion _spinWas = Quaternion.Identity; float _sizeWas = R, _bossWas, _rivalWas, _sideWas;
        float Seen(float was, float now) => M.Abs(now - was) > 1 ? now : M.Lerp(was, now, Between);
        public float SeenTime => Time - (1 - Between) * Dt; public Vector3 SeenP => Vector3.Lerp(PrevP, Ball.P, Between); public Quaternion SeenSpin => Quaternion.Slerp(_spinWas, Spin, Between); public float SeenSize => Seen(_sizeWas, Size);
        void Remember() { PrevP = Ball.P; _spinWas = Spin; _sizeWas = Size; _bossWas = BossS; _rivalWas = RivalS; _sideWas = RivalX; Between = 1; }

        public Sim(LevelData lv)
        { Level = lv; CoinGone = new bool[lv.Coins.Count]; PowerGone = new bool[lv.Powers.Count]; _near = new float[lv.Obstacles.Count]; _nearDone = new bool[lv.Obstacles.Count]; Restart(); }

        public bool Chase => Level.Boss == BossKind.Rhino || Level.Boss == BossKind.Matatu || Level.Boss == BossKind.Snowball || Level.Boss == BossKind.Boulder;
        public bool Racing => Level.Goal == Goal.Rival;
        /// <summary>From minus one to one: how hard the wind blows to the right. It swells, holds and dies down, then turns.</summary>
        public float Gust { get { if (Level.Wind <= 0) return 0; float t = Time / 5.2f, c = M.Frac(t); return M.Smooth((c - .30f) / .16f) * (1 - M.Smooth((c - .80f) / .16f)) * (((int)t & 1) == 0 ? 1 : -1); } }
        /// <summary>Going on from the last checkpoint makes no sense when too few coins are left on the way.</summary>
        public bool CanContinue => !UsedContinue && Why != Lost.Coins && (Level.Need == 0 || CoinsTaken + CoinsAhead(Level.Checkpoints[LastCheckpoint].S) >= Level.Need);
        int CoinsAhead(float s) { int n = 0; for (int i = 0; i < CoinGone.Length; i++) if (!CoinGone[i] && Level.Coins[i].S > s) n++; return n; }
        public float Progress => M.Clamp01(Ball.S / Level.FinishS);
        public float TimeLeft => Level.TimeLimit > 0 ? Math.Max(0, Level.TimeLimit - PlayTime) : 0;
        public int Stars => State != SimState.Won || Level.Kind == LevelKind.Bonus ? 0 : 1 + (CoinsTaken >= Level.Coins.Count * 0.8f ? 1 : 0) + (Falls == 0 ? 1 : 0);

        public void Restart()
        {
            Array.Clear(CoinGone, 0, CoinGone.Length); Array.Clear(PowerGone, 0, PowerGone.Length);
            foreach (var o in Level.Obstacles) o.Reset();
            Time = PlayTime = 0; CoinsTaken = 0; Falls = 0; Mult = 1; UsedContinue = false; GotLantern = false; LastCheckpoint = 0; Shield = false;
            NearMisses = PowersTaken = FireCoins = 0; Array.Clear(_nearDone, 0, _nearDone.Length); if (!Quiet && Level.Kind != LevelKind.Bonus) Rec = new GhostRecorder();
            RivalS = 3; PutAt(3f); BossS = -14f; BossOn = false; Why = Lost.No;
        }
        /// <summary>Continue after a fall from the last checkpoint. Costs the "no falls" star.</summary>
        public void Continue()
        {
            UsedContinue = true; Falls++; Rec = null;   // only a run in one go can be raced
            foreach (var o in Level.Obstacles) o.Reset();
            float s = Level.Checkpoints[LastCheckpoint].S; RivalS = s; PutAt(s); BossS = s - 18f; Why = Lost.No; BossOn = false; GhostT = 1.5f;
            // Enough time for the way that is left, also for a player who is not fast.
            if (Level.TimeLimit > 0) PlayTime = Math.Min(PlayTime, Math.Max(0, Level.TimeLimit - Math.Max(8, (Level.FinishS - s) / 12f + 3)));
        }
        void PutAt(float s)
        {
            var f = Level.At(s); Form = Before = Level.FormAt(s); Size = SizeOf(Form); Heat = FireT = _comboT = _airT = 0; Combo = 0; Ball.P = f.At(0, Size); PrevP = Ball.P; Ball.V = Vector3.Zero; Ball.S = s; Ball.Grounded = true; Spin = Quaternion.Identity; Remember();
            State = SimState.Ready; MagnetT = BoostT = GhostT = 0; _jumpTime = _hitCool = _fallTime = _potCool = _landed = _cryCool = 0; Array.Clear(_near, 0, _near.Length); _swipe = _owed = Vector2.Zero; _acc = 0; _ground = f.U; _groundV = _om = Vector3.Zero; _wet = false; RivalX = RivalLane; _rivalV = 0;
        }
        float RivalLane => Level.At(RivalS).W * .5f;

        public void CopyFrom(Sim o)
        {
            Feel = o.Feel; Ball = o.Ball; State = o.State; Time = o.Time; PlayTime = o.PlayTime; CoinsTaken = o.CoinsTaken; Falls = o.Falls; Mult = o.Mult;
            MagnetT = o.MagnetT; BoostT = o.BoostT; GhostT = o.GhostT; Shield = o.Shield; BossS = o.BossS; BossOn = o.BossOn; LastCheckpoint = o.LastCheckpoint;
            _hitCool = o._hitCool; RivalS = o.RivalS; RivalX = o.RivalX; _rivalV = o._rivalV; _om = o._om; _ground = o._ground; _groundV = o._groundV; _jumpTime = o._jumpTime; _landed = o._landed; _potCool = o._potCool; _fallTime = o._fallTime; GotLantern = o.GotLantern;
            Form = o.Form; Before = o.Before; Size = o.Size; Heat = o.Heat; FireT = o.FireT; Combo = o.Combo; FireCoins = o.FireCoins; _comboT = o._comboT; _airT = o._airT;
            Array.Copy(o.CoinGone, CoinGone, CoinGone.Length); Array.Copy(o.PowerGone, PowerGone, PowerGone.Length);
            for (int i = 0; i < Level.Obstacles.Count; i++)
            {
                var a = Level.Obstacles[i]; var b = o.Level.Obstacles[i];
                Array.Copy(b.St, a.St, a.St.Length); Array.Copy(b.Shapes, a.Shapes, a.Shapes.Length); a.Broke = b.Broke; a.Push = b.Push;
            }
        }

        void Say(Ev k, Vector3 p, float a = 0) { if (!Quiet) Events.Add(new SimEvent { Kind = k, P = p, Amount = a }); }

        /// <summary>Moves the game by one screen frame. swipe is finger movement in screen widths. Returns how far between two steps we are.</summary>
        public float Advance(float dt, Vector2 swipe)
        {
            _swipe += swipe; _acc += Math.Min(dt, 0.1f);
            int n = (int)(_acc / Dt); if (n == 0) return Between = _acc / Dt;
            var each = _swipe / n; _swipe = Vector2.Zero; _acc -= n * Dt; float part = 1 - M.Exp(-Dt / Feel.SwipeEase);
            for (int i = 0; i < n; i++) { _owed += each; var now = _owed.LengthSquared() < 1e-7f ? _owed : _owed * part; _owed -= now; Step(now); }
            return Between = _acc / Dt;
        }

        public void Step(Vector2 swipe)
        {
            Remember(); Time += Dt;
            StepObstacles();
            if (State == SimState.Ready)
            {
                if (swipe.LengthSquared() < 1e-8f) return;
                State = SimState.Rolling; BossOn = Chase;
            }
            if (State == SimState.Won || State == SimState.TimeUp) { Ball.V *= M.Exp(-Dt * 3f); Ball.V.Y -= Feel.Gravity * Dt; Move(); if (Ground != null) { float g = Math.Max(Ground(Ball.P.X, Ball.P.Z), Water != null ? Water(Ball.P.X, Ball.P.Z) : -1e9f) + Size; if (Ball.P.Y < g) { Ball.P.Y = g; Ball.V.Y = Math.Max(0, Ball.V.Y); } } return; }
            if (State == SimState.Fell) { _fallTime += Dt; if (_fallTime < 4f) Tumble(); return; }
            if (State == SimState.Rolling) PlayTime += Dt;   // the clock stops at the finish line
            Change(); if (Form == Form.Balloon) Fly(swipe); else Drive(swipe); Move(); Tricks(); Collect(); if (!Quiet) { NearMiss(); if (State == SimState.Rolling) Rec?.Add(PlayTime, Ball.P); } Timers(); Rules();
        }

        void StepObstacles()
        {
            var l = Level.Obstacles;
            for (int i = 0; i < l.Count; i++)
            {
                var o = l[i];
                if (M.Abs(o.S - Ball.S) < o.Reach + 2f) o.Step(Time, Dt, Ball);
                else if (o.Shapes.Length > 0 && o.Shapes[0].HasPrev) o.ClearMotion();
            }
        }

        /// <summary>The magic gates. The ball grows and shrinks quickly, but not in one step.</summary>
        void Change()
        {
            var f = Level.FormAt(Ball.S); if (f != Form) { Before = Form; Form = f; if (f == Form.Balloon) BoostT = 0; Say(Ev.Form, Ball.P, (int)f); }
            Size += M.Clamp(SizeOf(Form) - Size, -2.4f * Dt, 2.4f * Dt);
        }
        /// <summary>A balloon floats over the track and over gaps, always a little forward. The finger moves it as usual.</summary>
        void Fly(Vector2 sw)
        {
            var f = Level.At(Ball.S); var side = f.R; var fwd = M.Norm(new Vector3(f.F.X, 0, f.F.Z)); const float high = 2.6f, slow = 7, fast = 13;
            float vs = Vector3.Dot(Ball.V, side), vf = Vector3.Dot(Ball.V, fwd); Ball.V += side * Push(sw.X * Feel.PushSide * .8f, 11 - vs * (sw.X < 0 ? -1f : 1f), 5);
            Ball.V += fwd * (sw.Y >= 0 ? Push(sw.Y * Feel.PushForward, fast - vf, 4) : Push(sw.Y * Feel.PushBack, vf - 3, 4));
            if (vf < slow) Ball.V += fwd * (Math.Min(slow - vf, 1) * 10 * Dt); else if (vf > fast) Ball.V -= fwd * ((vf - fast) * (1 - M.Exp(-Dt / .5f)));
            Ball.V -= side * (vs * (1 - M.Exp(-Dt / .5f))); if (Level.Wind > 0) Ball.V += side * (Gust * Level.Wind * .5f * Dt);
            float want = f.P.Y + high + .22f * M.Sin(Time * 2.4f); Ball.V.Y += ((want - Ball.P.Y) * 10 - Ball.V.Y * 4.5f) * Dt;
            // Soft walls of air keep it over the track, so that it always comes down on it.
            float x = Vector3.Dot(Ball.P - f.P, side), over = M.Abs(x) - Math.Max(.3f, f.W - .5f); if (over > 0) { float to = x < 0 ? -1 : 1; Ball.V -= side * (to * (over * 45 + Math.Max(0, Vector3.Dot(Ball.V, side) * to) * 9) * Dt); }
        }

        /// <summary>A push gets weaker when only little speed is left to gain, and even the wildest swipe never gives more than that.</summary>
        static float Push(float want, float room, float soft) { room = Math.Max(0, room); return M.Clamp(want * M.Clamp01(room / soft), -room, room); }
        void Drive(Vector2 sw)
        {
            var f = Level.At(Ball.S); var n = Ball.Grounded ? _ground : Vector3.UnitY;
            var fwd = M.Norm(f.F - n * Vector3.Dot(f.F, n)); var side = Vector3.Cross(n, fwd);
            float air = Ball.Grounded ? 1f : Feel.AirControl;
            bool jump = State == SimState.Jumping;
            // A wild swipe cannot fling the ball away: the push gets weaker the faster it already goes that way.
            float vs = Vector3.Dot(Ball.V, side); Ball.V += side * Push(sw.X * Feel.PushSide * (Form == Form.Tiny ? .75f : 1) * air, Feel.SideSpeed - vs * (sw.X < 0 ? -1f : 1f), 5);
            float vf = Vector3.Dot(Ball.V, fwd);
            float max = jump ? Feel.JumpSpeed : BoostT > 0 ? Feel.BoostSpeed : Form == Form.Tiny ? 14 : Feel.MaxSpeed;
            float push = sw.Y >= 0 ? Push(sw.Y * Feel.PushForward * (jump ? 1.6f : 1f), max - vf, 4) : Push(sw.Y * Feel.PushBack, vf + 5f, 3);
            // A slow ball still rolls down the ramp and makes the jump. Once it has landed it rolls out by itself.
            if (jump && _landed > 0) push = 0; else if (jump && Ball.Grounded && vf < 7) Ball.V += fwd * (14 * Dt);
            Ball.V += fwd * (push * air);
            if (jump)
            {   // The last jump always comes down on the steps: near the side the outward speed fades out softly.
                var p = Level.Pads[0].F; float x = Vector3.Dot(Ball.P - p.P, p.R), to = x < 0 ? -1f : 1f, most = Math.Max(-3f, (3.4f - M.Abs(x)) * 5f), v = Vector3.Dot(Ball.V, p.R) * to;
                if (v > most) Ball.V -= p.R * (to * (v - most));
            }
            else if (State == SimState.Rolling) TakeAWay();
            Ball.V.Y -= Feel.Gravity * Dt; if (Level.Wind > 0 && !jump) Ball.V += f.R * (Gust * Level.Wind * Dt);
            if (!Ball.Grounded) return;
            if (Ball.S < 1.5f && Vector3.Dot(Ball.V, fwd) < 0) Ball.V -= fwd * Vector3.Dot(Ball.V, fwd);   // nobody rolls off the back of the start
            if (BoostT > 0) Ball.V += fwd * (30f * Dt * M.Clamp01((max - vf) / 4f));
            // Sideways speed fades fast, forward speed slowly. Both are measured against moving ground.
            var rel = Ball.V - _groundV; float rs = Vector3.Dot(rel, side), rf = Vector3.Dot(rel, fwd);
            Ball.V -= side * (rs * (1 - M.Exp(-Dt / Feel.SideFade)));
            if (_landed > 0) { float l = M.Abs(rf); if (l > 1e-3f) Ball.V -= fwd * (rf / l * Math.Min(l, Feel.LandBrake * Dt)); return; }
            float fade = Feel.RollFade; if (vf > max) fade = 0.8f; else if (M.Abs(rf) < 2f) fade = 1.6f;
            Ball.V -= fwd * (rf * (1 - M.Exp(-Dt / fade)));
        }
        Vector3 _groundV;

        /// <summary>Where the track splits, a ball that rolls straight on is led to the nearer way instead of into the hole.</summary>
        void TakeAWay()
        {
            foreach (var k in Level.Forks)
            {
                if (Ball.S < k.S0 || Ball.S >= k.S1) continue; float at = Ball.S - k.S0; int i = Math.Min((int)at, k.L.Count - 2); at -= i; var f = Level.At(Ball.S); var d = Ball.P - f.P; if (Vector3.Dot(d, f.U) < 0) return;
                float x = Vector3.Dot(d, f.R), l = M.Lerp(k.L[i], k.L[i + 1], at), r = M.Lerp(k.R[i], k.R[i + 1], at); bool right = x > (l + r) * .5f; float to = right ? 1 : -1, over = right ? x - r : l - x; if (over > .7f) return;
                float open = (right ? k.R[i + 1] - k.R[i] : k.L[i] - k.L[i + 1]) * Math.Max(0, Vector3.Dot(Ball.V, f.F)), least = Math.Min(9, open + (.7f - over) * 6), v = Vector3.Dot(Ball.V, f.R) * to; if (v < least) Ball.V += f.R * (to * Math.Min(least - v, 90 * Dt)); return;
            }
        }

        void Move()
        {
            Ball.P += Ball.V * Dt;
            bool was = Ball.Grounded; Ball.Grounded = false; var gv = Vector3.Zero;
            TrackContacts(was);
            ObstacleContacts(ref gv);
            PadContacts();
            _groundV = gv;
            Ball.S = FindS(Ball.S);
            Turn(Ball.Grounded, _ground, _groundV);
        }

        /// <summary>The ball has weight: on the ground it needs a moment to grip, in the air it keeps turning as it did.</summary>
        void Turn(bool grip, Vector3 n, Vector3 under)
        {
            if (grip) _om += (Vector3.Cross(n, Ball.V - under) / Size - _om) * (1 - M.Exp(-Dt / .07f)); else _om *= 1 - (Form == Form.Balloon ? 2.5f : .25f) * Dt; var om = _om;
            float w = om.Length(); if (w > 0.01f) Spin = Quaternion.Normalize(M.AxisAngle(om / w, w * Dt) * Spin);
        }

        /// <summary>After a fall the ball lands on the ground, bounces and rolls out there, or splashes into the water.</summary>
        void Tumble()
        {
            Ball.V.Y -= Feel.Gravity * Dt; Ball.P += Ball.V * Dt; bool on = false; var n = Vector3.UnitY; if (!_wet) TrackContacts(false); if (_fallTime > .02f && Ground != null)
            {
                float g = Ground(Ball.P.X, Ball.P.Z), w = Water != null ? Water(Ball.P.X, Ball.P.Z) : -1e9f;
                if (w > g && Ball.P.Y < w + Size * .6f)
                {
                    // Water: a splash, then the ball bobs up and floats.
                    if (!_wet) { _wet = true; Say(Ev.Splash, new Vector3(Ball.P.X, w, Ball.P.Z), Ball.V.Length()); Ball.V *= .45f; }
                    Ball.V *= M.Exp(-Dt * 2.6f); Ball.V.Y += (Feel.Gravity + (w + .05f - Ball.P.Y) * 30f) * Dt * M.Clamp01((w + Size * .6f - Ball.P.Y) / .4f);
                }
                if (Ball.P.Y < g + Size)
                {
                    n = M.Norm(new Vector3(Ground(Ball.P.X - .5f, Ball.P.Z) - Ground(Ball.P.X + .5f, Ball.P.Z), 1, Ground(Ball.P.X, Ball.P.Z - .5f) - Ground(Ball.P.X, Ball.P.Z + .5f))); on = true;
                    // Out of the ground the short way: up from flat land, and sideways from the wall of a canyon.
                    Ball.P += n * Soft(n, (g + Size - Ball.P.Y) * n.Y);
                    float vn = Vector3.Dot(Ball.V, n); if (vn < 0) { if (vn < -2.5f) { Say(Ev.Land, Ball.P, -vn); Ball.V -= n * (vn * 1.42f); Ball.V *= .86f; } else Ball.V -= n * vn; }
                    Ball.V *= M.Exp(-Dt * 1.5f);
                }
            }
            if (PushOut != null)
            {
                // Houses, trunks and rocks are solid too.
                var o = PushOut(Ball.P, Size); float l = o.Length(); if (l > 1e-4f) { o /= l; Ball.P += o * Math.Min(l, .12f); float vo = Vector3.Dot(Ball.V, o); if (vo < 0) { if (vo < -3) Say(Ev.Land, Ball.P, -vo); Ball.V -= o * (vo * 1.4f); } }
            }
            if (Animal != null && _cryCool <= 0 && Ball.V.LengthSquared() > 2) { int a = Animal(Ball.P); if (a >= 0) { Cry((Beast)a); Ball.V = new Vector3(Ball.V.X * -.5f, Math.Max(Ball.V.Y, 4.5f), Ball.V.Z * -.5f); } }
            if (_cryCool > 0) _cryCool -= Dt; Turn(on, n, Vector3.Zero);
        }
        /// <summary>Which animal stands at a place, or minus one.</summary>
        public Func<Vector3, int> Animal; float _cryCool;
        /// <summary>An animal complains, but not twice in the same moment.</summary>
        void Cry(Beast b) { if (_cryCool > 0) return; _cryCool = .7f; Say(Ev.Animal, Ball.P, (int)b); }

        /// <summary>Follows the guide line from the last known place.</summary>
        float FindS(float s)
        {
            var g = Level.Guide;
            for (int k = 0; k < 6; k++)
            {
                int i = (int)M.Clamp(s, 0, g.Count - 2); var d = g[i + 1].P - g[i].P;
                float t = Vector3.Dot(Ball.P - g[i].P, d) / d.LengthSquared(), ns = M.Clamp(i + t, 0, g.Count - 1.01f);
                if (M.Abs(ns - s) < 0.01f) return ns;
                if ((int)ns == i) return ns;
                s = M.Clamp(ns, s - 1.5f, s + 1.5f);
            }
            return s;
        }

        void Resolve(Vector3 n, float depth, float bounce, bool ground)
        {
            Ball.P += n * depth; float vn = Vector3.Dot(Ball.V, n);
            if (vn < 0)
            {
                if (vn < -3f) { Say(Ev.Land, Ball.P, -vn); Ball.V -= n * (vn * (1 + bounce)); }
                else Ball.V -= n * vn;
            }
            if (ground && n.Y > 0.6f) { Ball.Grounded = true; _ground = n; }
        }

        /// <summary>
        /// A ball is never deeper in the track than it moved in this step. If it is, it got squeezed in between two roads or came at the end of a rail:
        /// then it is moved out softly, not in one moment.
        /// </summary>
        float Soft(Vector3 n, float depth) => Math.Min(depth, Math.Max(0, -Vector3.Dot(Ball.V, n)) * Dt + .05f);
        void TrackContacts(bool was)
        {
            var rb = Level.Ribbons;
            for (int j = 0; j < rb.Count; j++)
            {
                var b = rb[j]; if (Ball.S < b.S0 - 4 || Ball.S > b.S1 + 4) continue;
                var pts = b.Pts; int n = pts.Count - 1, i = (int)M.Clamp(Ball.S - b.S0, 0, n - 1);
                // Find the piece of track under the ball.
                float t = 0;
                for (int k = 0; k < 4; k++)
                {
                    var d = pts[i + 1].P - pts[i].P; t = Vector3.Dot(Ball.P - pts[i].P, d) / d.LengthSquared();
                    if (t < 0 && i > 0) i--; else if (t > 1 && i < n - 1) i++; else break;
                }
                bool past = t < 0 || t > 1; float tc = M.Clamp01(t);
                var f = Frame.Lerp(pts[i], pts[i + 1], tc); var rel = Ball.P - f.P;
                float x = Vector3.Dot(rel, f.R), h = Vector3.Dot(rel, f.U), ax = M.Abs(x);
                if (h < -1.2f || h > 1.1f + Size || ax > f.W + .7f + Size || (h < -0.45f && !past && ax <= f.W)) continue;
                float rail = x < 0 ? M.Lerp(b.RailL[i], b.RailL[i + 1], tc) : M.Lerp(b.RailR[i], b.RailR[i + 1], tc); float sx = x < 0 ? -1 : 1;
                if (!past && ax <= f.W)
                {
                    float gap = h - Size;
                    if (gap <= 0) Resolve(f.U, Soft(f.U, -gap), Feel.Bounce, true);
                    else if (was && gap < 0.14f && b.Style == 0 && Vector3.Dot(Ball.V, f.U) < 2.5f)
                    { Ball.P -= f.U * gap; Ball.V -= f.U * Vector3.Dot(Ball.V, f.U); Ball.Grounded = true; _ground = f.U; }   // hug the track over small crests
                }
                else
                {
                    // Rolling over an edge or an end of the track. The side of the track is solid too.
                    var q = f.P + f.R * M.Clamp(x, -f.W, f.W) + f.U * M.Clamp(h, -.7f, 0); var e = Ball.P - q; float dist = e.Length();
                    if (dist < Size && dist > 1e-4f) Resolve(e / dist, Soft(e / dist, Size - dist), 0, true);
                }
                if (!past && rail > 0.05f)
                {
                    const float thick = 0.35f; float qx = M.Clamp(ax, f.W, f.W + thick), qy = M.Clamp(h, 0, rail);
                    float dx = ax - qx, dy = h - qy, d2 = dx * dx + dy * dy;
                    if (d2 < Size * Size && d2 > 1e-6f) { float dd = M.Sqrt(d2); var nn = f.R * (sx * dx / dd) + f.U * (dy / dd); Resolve(nn, Soft(nn, Size - dd), 0.15f, dy > 0.3f); }
                }
            }
        }

        void ObstacleContacts(ref Vector3 gv)
        {
            var l = Level.Obstacles;
            for (int i = 0; i < l.Count; i++)
            {
                var o = l[i]; if (M.Abs(o.S - Ball.S) > o.Reach) continue; if (o.Posts && o.Broke <= 0 && M.Abs(o.S - Ball.S) < 1.5f) PostContacts(o, i);
                // Nothing stays standing when a giant rolls through.
                if (Form == Form.Giant && o.Broke <= 0 && M.Abs(o.S - Ball.S) < Size && Smashable(o)) Crush(i, Ball.P);
                for (int k = 0; k < o.Shapes.Length; k++)
                {
                    if (!o.Shapes[k].On || !o.Shapes[k].HasPrev) continue;
                    var kind = o.Shapes[k].Touch;
                    if (kind < Touch.Launch && kind != Touch.Floor && GhostT > 0)
                    {
                        // The protection does not end inside something, or the ball would be thrown out of it in one moment.
                        if (GhostT <= 2 * Dt && o.Broke <= 0 && o.Shapes[k].Hit(Ball.P, Size, out _, out _, out _)) GhostT = 3 * Dt; continue;
                    }
                    if (o.Broke > 0 && kind != Touch.Floor) continue;
                    if (!o.Shapes[k].Hit(Ball.P, Size, out var n, out var depth, out var at)) continue;
                    var sv = o.Shapes[k].VelocityAt(at, Dt);
                    if (kind == Touch.Floor)
                    {
                        if (o is BreakingTiles bt && !bt.Cracked(k)) Say(Ev.TileCrack, at);
                        o.OnTouch(k, Ball); Ball.V -= sv; Resolve(n, depth, Feel.Bounce, true); Ball.V += sv; if (n.Y > 0.6f) gv = sv; continue;
                    }
                    if (kind == Touch.Launch)
                    {
                        if (_hitCool > 0 || Vector3.Dot(Ball.V, o.F.F) < -1) continue; var sp = (Spring)o; o.OnTouch(k, Ball); var fw = M.Norm(new Vector3(o.F.F.X, 0, o.F.F.Z));
                        Ball.V = fw * sp.Out + o.F.R * (Vector3.Dot(Ball.V, o.F.R) * .5f) + Vector3.UnitY * sp.Up; Ball.Grounded = false; BoostT = 0; _hitCool = .3f; Say(Ev.Spring, at); return;
                    }
                    if (kind == Touch.Dash) { if (BoostT < .5f) Say(Ev.Dash, at); BoostT = Math.Max(BoostT, 1.1f); continue; }
                    if (kind == Touch.Loose) { float hit = ((Pots)o).Knock(k, ref Ball, n, depth); if (hit > 2.5f && _potCool <= 0) { _potCool = .09f; Say(Ev.Smash, at, hit); Trick(.14f); } continue; }
                    if (Form == Form.Giant && Smashable(o)) { Crush(i, at); break; }
                    o.OnTouch(k, Ball); _nearDone[i] = true; if (o.Kind == ObstacleKind.Zebra) Cry(Beast.Zebra);
                    if (Shield) { Shield = false; GhostT = 1.2f; Say(Ev.ShieldBreak, at); break; }
                    // Knock the ball mostly sideways, never straight up.
                    n.Y = M.Clamp(n.Y, -0.1f, 0.25f); n = M.Norm(n); Ball.P += n * depth;
                    float vn = Vector3.Dot(Ball.V - sv, n);
                    if (vn < 0)
                    {
                        float outV = kind == Touch.Bumper ? 11f : M.Clamp(-vn * Feel.HitBounce, Feel.HitMin, Feel.HitMax);
                        float want = Vector3.Dot(sv, n) + outV * (kind == Touch.Bumper ? 1 : 0.8f);
                        Ball.V += n * (Math.Min(want, 15f) - Vector3.Dot(Ball.V, n));
                        if (o is Thorn th) Ball.V += o.F.R * (th.Free * 5f);   // a balloon that comes straight on is led past the pole
                        if (_hitCool <= 0) { Say(kind == Touch.Bumper ? Ev.Bump : Ev.Hit, at, -vn); _hitCool = 0.2f; if (kind != Touch.Bumper) { Combo = 0; if (FireT <= 0) Heat *= .5f; } }
                    }
                }
            }
        }

        /// <summary>The two posts that carry a hammer, a snowball or a gate are solid.</summary>
        void PostContacts(Obstacle o, int i)
        {
            var d = Ball.P - o.F.P; float x = Vector3.Dot(d, o.F.R), z = Vector3.Dot(d, o.F.F), h = Vector3.Dot(d, o.F.U); if (h < -1.5f || h > 6) return; float dx = x - (x < 0 ? -1 : 1) * (o.W + .9f), l = M.Sqrt(dx * dx + z * z);
            float r = Size + .28f; if (l < r && Form == Form.Giant) Crush(i, Ball.P); else if (l < r && l > 1e-4f) Resolve((o.F.R * dx + o.F.F * z) / l, r - l, .3f, false);
        }

        /// <summary>Animals are never hurt, what carries the ball stays whole, and pots, springs and arrows work as always.</summary>
        static bool Smashable(Obstacle o) => o.Kind != ObstacleKind.Platform && o.Kind != ObstacleKind.Tiles && o.Kind != ObstacleKind.Bridge && o.Kind != ObstacleKind.Zebra && o.Kind != ObstacleKind.Pots && o.Kind != ObstacleKind.Spring && o.Kind != ObstacleKind.Dash;
        /// <summary>A giant ball smashes what is in its way.</summary>
        void Crush(int i, Vector3 at) { Level.Obstacles[i].Break(Time, Ball.V); _nearDone[i] = true; Ball.V *= .95f; Say(Ev.Crush, at); Trick(.25f); }

        /// <summary>One more trick. Tricks in a row fill the fire meter faster.</summary>
        void Trick(float heat)
        {
            if (Quiet || State != SimState.Rolling) return; Combo++; _comboT = 4; if (Combo > 1) Say(Ev.Combo, Ball.P, Combo);
            if (FireT > 0) { FireT = Math.Min(FireTime, FireT + 1); return; }
            Heat += heat * (1 + .12f * Math.Min(Combo - 1, 5)); if (Heat >= 1) { Heat = 1; FireT = FireTime; Say(Ev.Fire, Ball.P); }
        }
        /// <summary>Counts jumps, and lets the meter run down when nothing happens.</summary>
        void Tricks()
        {
            if (Quiet) return; if (Ball.Grounded || Form == Form.Balloon) { if (_airT > .33f) Trick(.3f); _airT = 0; } else _airT += Dt;
            if (_comboT > 0) _comboT -= Dt; else Combo = 0;
            if (FireT > 0) { FireT -= Dt; Heat = Math.Max(0, FireT / FireTime); } else if (_comboT <= 0) Heat = Math.Max(0, Heat - .035f * Dt);
        }

        /// <summary>Counts an obstacle once the ball is past it, if it came very close and never touched.</summary>
        void NearMiss()
        {
            if (State != SimState.Rolling) return; var l = Level.Obstacles;
            for (int i = 0; i < l.Count; i++)
            {
                var o = l[i]; if (_nearDone[i] || o.Broke > 0 || o.Kind == ObstacleKind.Holes || M.Abs(o.S - Ball.S) > o.Reach) continue; float gap = 9;
                for (int k = 0; k < o.Shapes.Length; k++) if (o.Shapes[k].On && o.Shapes[k].HasPrev && o.Shapes[k].Touch == Touch.Hazard) gap = Math.Min(gap, o.Shapes[k].Gap(Ball.P, Size));
                if (gap < 0.01f || GhostT > 0) { if (gap < NearGap) _nearDone[i] = true; continue; }
                if (gap < NearGap && Ball.V.LengthSquared() > 25f) _near[i] = 1;
                if (_near[i] > 0 && gap > 1f && (Ball.Grounded || Form == Form.Balloon) && (Ball.S > o.S + 0.8f || o.Kind == ObstacleKind.Boda || o.Kind == ObstacleKind.Log)) { _nearDone[i] = true; NearMisses++; Say(Ev.Near, Ball.P, NearMisses); Trick(.4f); }
            }
        }

        void PadContacts()
        {
            if (Ball.S < Level.FinishS) return;
            foreach (var p in Level.Pads)
            {
                var d = Ball.P - p.F.P; float z = Vector3.Dot(d, p.F.F), h = d.Y;
                float x = Vector3.Dot(d, p.F.R), side = M.Abs(x) - p.F.W;
                // A ball that has landed stays on the pads.
                if ((State == SimState.Won || _landed > 0) && h > 0 && h < 3f && M.Abs(z) <= p.HalfLen && side > -0.8f && side < 0.6f)
                { float outward = Vector3.Dot(Ball.V, p.F.R); if (outward * x > 0) Ball.V -= p.F.R * outward; }
                if (h > R || h < -2f || M.Abs(z) > p.HalfLen || side > 0.3f) continue;
                if (p.Mult == Level.Pads.Count && z > p.HalfLen - 1.5f && Vector3.Dot(Ball.V, p.F.F) > 0) Ball.V -= p.F.F * Vector3.Dot(Ball.V, p.F.F);   // nobody rolls off the last step
                // The ball bounces a few times, each time lower, rolls on and counts the step it stops on.
                if (Ball.V.Y < -3 && State == SimState.Jumping) { Ball.V.X *= .78f; Ball.V.Z *= .78f; }
                Resolve(Vector3.UnitY, R - h, Feel.LandBounce, true);
                if (State != SimState.Jumping) continue; if (_landed <= 0) _landed = Dt; Mult = p.Mult;
                if ((Ball.V.X * Ball.V.X + Ball.V.Z * Ball.V.Z < .25f && M.Abs(Ball.V.Y) < .5f) || _landed > 3.5f) { State = SimState.Won; Say(Ev.PadLand, Ball.P, p.Mult); }
            }
        }

        void Collect()
        {
            float reach = MagnetT > 0 ? 5.5f : 1.15f + Math.Max(0, Size - R);
            for (int i = 0; i < CoinGone.Length; i++)
            {
                if (CoinGone[i]) continue; var c = Level.Coins[i];
                if (M.Abs(c.S - Ball.S) > 7f) continue;
                if ((c.P - Ball.P).LengthSquared() < reach * reach) { CoinGone[i] = true; CoinsTaken++; if (FireT > 0) FireCoins++; Say(Ev.Coin, c.P, MagnetT > 0 ? 1 : 0); }
            }
            for (int i = 0; i < PowerGone.Length; i++)
            {
                if (PowerGone[i]) continue; var c = Level.Powers[i];
                if (M.Abs(c.S - Ball.S) > 4f || (c.P - Ball.P).LengthSquared() > (1.22f + Math.Max(0, Size - R)) * (1.22f + Math.Max(0, Size - R))) continue;
                PowerGone[i] = true; PowersTaken++; Say(Ev.Power, c.P, (int)c.Kind);
                if (c.Kind == PowerKind.Magnet) MagnetT = 8f; else if (c.Kind == PowerKind.Shield) Shield = true; else BoostT = 3f;
            }
            if (Level.Lantern is Vector3 lp && !GotLantern && (lp - Ball.P).Length() < 1.265f + Math.Max(0, Size - R)) { GotLantern = true; Say(Ev.Lantern, lp); }
        }

        void Timers()
        {
            if (MagnetT > 0) MagnetT -= Dt; if (BoostT > 0) BoostT -= Dt; if (GhostT > 0) GhostT -= Dt; if (_hitCool > 0) _hitCool -= Dt; if (_potCool > 0) _potCool -= Dt; if (_cryCool > 0) _cryCool -= Dt; if (Racing) Rival();
            if (!BossOn || State != SimState.Rolling) return;
            float gap = Ball.S - BossS;
            // The boss keeps pace: quick when far behind, a bit slower when close.
            float v = gap > 20 ? 23f : gap > 9f ? Math.Max(12.5f, Ball.V.Length() + 0.6f) : Feel.BossPace + 0.4f * Level.World;
            BossS += v * Dt;
        }

        /// <summary>The rival keeps its own pace. It waits a little when far ahead and hurries when far behind, but not near the finish.</summary>
        void Rival()
        {
            float gap = RivalS - Ball.S, v = Level.RivalPace; if (State == SimState.Rolling && RivalS < Level.FinishS - 45) v *= M.Clamp(1 - gap * .018f, .72f, 1.22f); RivalS = Math.Min(RivalS + v * M.Clamp01(PlayTime / 1.2f) * Dt, Level.FinishS + 24);
            _rivalV += ((RivalLane - RivalX) * 7 - _rivalV * 3.2f) * Dt; RivalX += _rivalV * Dt; float w = Level.At(RivalS).W - .4f; if (M.Abs(RivalX) > w) { RivalX = RivalX < 0 ? -w : w; _rivalV *= -.4f; }
            // The two balls bump each other to the side.
            var p = RivalAt(); var d = Ball.P - p; float l = d.Length(); if (l < 2 * R && l > 1e-3f) { var f = Level.At(RivalS); float s = Vector3.Dot(d, f.R) < 0 ? -1 : 1; Ball.V += f.R * (s * 3.2f - Vector3.Dot(Ball.V, f.R)); Ball.P += f.R * (s * (2 * R - l) * .5f); _rivalV = -s * 3.2f; if (_hitCool <= 0) { Say(Ev.Bump, (Ball.P + p) * .5f); _hitCool = .25f; } }
        }
        /// <summary>The middle of the rival ball. It hops over obstacles and gaps.</summary>
        public Vector3 RivalAt() => RivalAt(RivalS, RivalX);
        Vector3 RivalAt(float s, float x)
        {
            float h = 0; foreach (var o in Level.Obstacles) { if (o.Kind == ObstacleKind.Dash) continue; float k = M.Clamp01(1 - M.Abs(o.S - s) / 5f); h = Math.Max(h, 2.9f * k * (2 - k)); }
            foreach (var (a, b) in Level.Gaps) if (s > a - 1 && s < b + 1) { float k = (s - a + 1) / (b - a + 2); h = Math.Max(h, Math.Min(5, (b - a) * .22f + .6f) * 4 * k * (1 - k)); }
            return Level.At(s).At(x, R + h);
        }

        void Rules()
        {
            var cps = Level.Checkpoints;
            while (LastCheckpoint + 1 < cps.Count && Ball.S > cps[LastCheckpoint + 1].S && Ball.Grounded) { LastCheckpoint++; Rec?.Pass(LastCheckpoint, PlayTime); Say(Ev.Checkpoint, Ball.P, LastCheckpoint); }
            if (State == SimState.Rolling && Racing && RivalS >= Level.FinishS && Ball.S < Level.FinishS) { Stop(Lost.Rival, Ev.Beaten); return; }
            if (State == SimState.Rolling && Ball.S >= Level.FinishS && CoinsTaken < Level.Need) { Stop(Lost.Coins, Ev.Short); return; }
            if (State == SimState.Rolling && Ball.S >= Level.FinishS && Ball.Grounded) { State = SimState.Jumping; BossOn = false; if (!Quiet) Rec?.Finish(Level, PlayTime); Say(Ev.Finish, Ball.P); }
            if (State == SimState.Rolling && Level.TimeLimit > 0 && PlayTime >= Level.TimeLimit && Ball.S < Level.FinishS) { Stop(Lost.Time, Ev.TimeUp); return; }
            if (BossOn && Ball.S - BossS < 1.6f && Ball.S < Level.FinishS)
            {
                var f = Level.At(Ball.S); Ball.V = f.F * 9f + f.R * (6f * (((int)(Time * 10) & 1) == 0 ? 1 : -1)) + Vector3.UnitY * 9f;
                Say(Ev.Caught, Ball.P); if (Level.Boss == BossKind.Rhino) Cry(Beast.Rhino); Lose(Lost.Caught); return;
            }
            float low = Level.At(Ball.S).P.Y; low = Math.Min(low, Level.At(Ball.S + 5).P.Y) - 5f;
            if (State == SimState.Jumping)
            {
                // Missing every pad, or never leaving the ramp, still wins: the ball is set down on the first pad.
                if (_landed > 0) _landed += Dt; _jumpTime += Dt; if (Ball.P.Y >= low && _jumpTime < 12f) return;
                var f = Level.Pads[0].F; Ball.P = PrevP = f.At(0, R); Ball.V = Vector3.Zero; Ball.S = FindS(Level.FinishS + 34f); Mult = 1; State = SimState.Won; Say(Ev.PadLand, Ball.P, 1);
            }
            else if (Ball.P.Y < low || (!Ball.Grounded && Ground != null && Ball.P.Y < Ground(Ball.P.X, Ball.P.Z) + Size + .1f)) Lose(Lost.Fell);
        }
        void Stop(Lost why, Ev e) { State = SimState.TimeUp; Why = why; BossOn = false; Say(e, Ball.P); }
        void Lose(Lost why) { State = SimState.Fell; Why = why; _fallTime = 0; Say(Ev.Fall, Ball.P); }

        public void BossParts(List<Part> o)
        {
            if (Racing && State != SimState.Won) { float r = Seen(_rivalWas, RivalS); o.Add(new Part(MeshId.Rival, RivalAt(r, Seen(_sideWas, RivalX)), M.Then(M.AxisAngle(Vector3.UnitX, r / R), Level.At(r).Rot), Vector3.One)); }
            if (!Chase) return;
            float time = SeenTime, boss = Seen(_bossWas, BossS), at = boss + BossMid - BossS, s = Math.Max(0, at); var f = Level.At(s); float back = Math.Min(0, at), hop = M.Abs(M.Sin(time * 9f));
            var p = f.At(0, 0, back);
            if (Level.Boss == BossKind.Rhino) o.Add(new Part(MeshId.Rhino, p + f.U * (BossOn ? hop * 0.35f : 0), M.Then(M.AxisAngle(Vector3.UnitX, BossOn ? 0.08f * M.Sin(time * 9f) : 0), f.Rot), Vector3.One));
            else if (Level.Boss == BossKind.Matatu) o.Add(new Part(MeshId.BossMatatu, p, M.Then(M.AxisAngle(Vector3.UnitY, BossOn ? 0.09f * M.Sin(time * 5f) : 0), f.Rot), Vector3.One));
            else o.Add(new Part(Level.Boss == BossKind.Boulder ? MeshId.Boulder : MeshId.BossSnowball, f.At(0, 2.4f, back), M.Then(M.AxisAngle(Vector3.UnitX, boss / 2.4f), f.Rot), Vector3.One * 2.4f));
        }
    }
}
