using System.Numerics;

namespace BallGame.Core
{
    /// <summary>
    /// Plays the game by looking a short time ahead. Used to prove that levels can be finished and for demo scenes.
    /// </summary>
    public sealed class AutoPilot
    {
        readonly Sim _me, _try; readonly LevelData _lv;
        int _hold;
        /// <summary>Steps between decisions, and how many seconds to look ahead.</summary>
        public int Every = 18; public float Look = 1.5f;
        /// <summary>Higher noise plays less exactly, like a new player.</summary>
        public float Noise; public uint Seed { set => _r = new Rng(value); } Rng _r = new Rng(5);
        /// <summary>Steps between seeing something and acting on it. 0 is a robot, 30 is a person.</summary>
        public int React; float _nextX, _nextV = 12f; int _wait;
        static readonly float[] Speeds = { 17f, 12f, 7f, 2f, -3f };
        float _bestX, _bestV = 12f;

        public AutoPilot(Sim s, LevelData copy) { _me = s; _lv = copy; copy.Thinking = true; _try = new Sim(copy) { Quiet = true }; }

        /// <summary>The swipe for one step that steers towards a side position and a speed.</summary>
        public static Vector2 Steer(Sim s, float x, float v)
        {
            var f = s.Level.At(s.Ball.S); var ahead = s.Level.At(s.Ball.S + 2f);
            float cx = Vector3.Dot(s.Ball.P - f.P, f.R), vx = Vector3.Dot(s.Ball.V, f.R), vf = Vector3.Dot(s.Ball.V, f.F);
            float turn = Vector3.Dot(ahead.F, f.R) * vf;
            float ax = ((x - cx) * 14f - (vx - turn) * 5f) * Sim.Dt / s.Feel.PushSide, ay = (v - vf) * 5f * Sim.Dt / s.Feel.PushForward;
            // A finger can only move so fast: about four screen widths a second.
            return new Vector2(M.Clamp(ax, -4 * Sim.Dt, 4 * Sim.Dt), M.Clamp(ay, -4 * Sim.Dt, 4 * Sim.Dt));
        }

        float Score(float x, float v)
        {
            _try.CopyFrom(_me); int n = (int)(Look / Sim.Dt); int c0 = _try.CoinsTaken; float s0 = _try.Ball.S; float pen = 0;
            for (int i = 0; i < n; i++)
            {
                _try.Step(Steer(_try, x, v));
                if (_try.State == SimState.Fell) return -1000 + i * 0.5f;
                if (_try.State == SimState.Won) break;
            }
            // Ending over nothing is almost as bad as a fall.
            if (!_try.Ball.Grounded && _try.Form != Form.Balloon && _try.State == SimState.Rolling)
            {
                for (int i = 0; i < 90 && !_try.Ball.Grounded && _try.Form != Form.Balloon && _try.State == SimState.Rolling; i++) _try.Step(Steer(_try, x, v));
                if (_try.State == SimState.Fell || (!_try.Ball.Grounded && _try.Form != Form.Balloon)) return -900;
            }
            return (_try.Ball.S - s0) + (_try.CoinsTaken - c0) * (_lv.Need > 0 ? 5f : 2.5f) - pen - 0.3f * M.Abs(x) - 0.4f * M.Abs(x - _bestX);
        }

        public Vector2 Next()
        {
            if (_hold-- <= 0)
            {
                _hold = Every; float best = float.MinValue; float w = _lv.At(_me.Ball.S + 4).W, bx = 0, bv = 5;
                bool jump = _me.State == SimState.Jumping;
                if (jump) { _bestX = 0; _bestV = 30; }
                else
                {
                    for (int a = -3; a <= 3; a++)
                        foreach (var v in Speeds)
                        {
                            float x = a / 3f * (w - 0.6f) + (a == -3 ? -2.8f * Wide() : a == 3 ? 2.8f * Wide() : 0), sc = Score(x, v);
                            if (sc > best) { best = sc; bx = x; bv = v; }
                        }
                    float px = bx + (Noise > 0 ? _r.Range(-Noise, Noise) : 0); float pv = bv + (Noise > 0 ? _r.Range(-Noise, Noise) * 2 : 0);
                    if (React <= 0) { _bestX = px; _bestV = pv; } else if (_wait <= 0) { _nextX = px; _nextV = pv; _wait = React; }   // a slow person finishes one move before the next
                }
            }
            if (_wait > 0 && --_wait == 0) { _bestX = _nextX; _bestV = _nextV; }
            return Steer(_me, _bestX, _bestV);
        }
        // Splits are wider than the guide line says.
        float Wide()
        {
            foreach (var b in _lv.Ribbons) if (b.S0 <= _me.Ball.S + 6 && b.S1 >= _me.Ball.S + 6 && b.Pts.Count > 0)
                { int i = (int)M.Clamp(_me.Ball.S + 6 - b.S0, 0, b.Pts.Count - 1); if ((b.Pts[i].P - _lv.At(b.S[i]).P).Length() > 2f && b.Style != 3) return 1; }
            return 0;
        }
    }
}
