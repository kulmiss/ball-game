using System;
using System.Numerics;

namespace BallGame.Core
{
    /// <summary>The follow camera: low behind the ball, leaning into turns, wider when fast. It flies in at the start and circles the ball after a win.</summary>
    public sealed class CameraRig
    {
        public Vector3 Pos, Look, UpDir = Vector3.UnitY; public float Fov = 58f, Shake;
        Vector3 _dir = Vector3.UnitZ, _focus, _was; float _t, _lean, _dip, _orbit, _intro = 1, _hold, _slow, _far, _pace = 1, _over; bool _set;
        public float Back = 6.1f, Up = 3.7f, Ahead = 6.2f;

        /// <summary>Starts again right behind the ball. With intro the camera first flies in from the front.</summary>
        /// <summary>True while the camera still flies in at the start.</summary>
        public bool Arriving => _intro < .93f;
        public void Snap(bool intro = false) { _set = false; _intro = intro ? 0 : 1; _lean = _dip = _orbit = _over = _hold = _slow = Shake = 0; _pace = 1; }

        /// <summary>How fast the game should run right now, from real time. Hits freeze it for a moment, big jumps slow it down.</summary>
        public float Pace(float dt)
        {
            if (_hold > 0) { _hold -= dt; _pace = .06f; return _pace; }
            float want = 1; if (_slow > 0) { _slow -= dt; want = .38f; }
            return _pace = want < _pace ? want : _pace + (want - _pace) * (1 - M.Exp(-dt * 7f));
        }
        /// <summary>How far to move towards something that itself went from a to b during this picture. Uneven pictures give the same path as even ones.</summary>
        static float Follow(float a, float b, float rate, float dt)
        { if (dt < 1e-5f) return 0; float lag = (b - a) / (rate * dt); return b - lag + (lag - a) * M.Exp(-rate * dt); }
        /// <summary>Reacts to what just happened. Bigger hits shake more.</summary>
        public void On(in SimEvent e)
        {
            switch (e.Kind)
            {
                case Ev.Hit: Shake = M.Clamp(.5f + e.Amount * .06f, .6f, 1.5f); _hold = M.Clamp(e.Amount * .006f, .03f, .085f); break;
                case Ev.Bump: Shake = Math.Max(Shake, .4f); break;
                case Ev.Land: if (e.Amount > 4) { _dip = Math.Min(1, e.Amount / 14); Shake = Math.Max(Shake, _dip * .5f); } break;
                case Ev.ShieldBreak: Shake = .8f; _hold = .05f; break;
                case Ev.Caught: Shake = 1.7f; _hold = .1f; break;
                case Ev.Finish: _slow = .55f; break;
                case Ev.PadLand: Shake = 1.1f; _dip = 1; _hold = .06f; _slow = .5f; break;
            }
        }

        public void Update(Sim s, Vector3 ball, float dt)
        {
            float a = s.Ball.S; var want = M.Norm(s.Level.At(a + 8).P - s.Level.At(a - 1).P); want.Y *= 0.6f; want = M.Norm(want);
            var focus = ball; _t += dt;
            // Small hops should not shake the view, and a falling ball leaves the view.
            if (!_set) { _dir = want; _focus = _was = focus; _set = true; }
            if (s.State == SimState.Fell) { focus = _focus + (ball - _focus) * new Vector3(1f, 0.45f, 1f); }
            var before = _dir; _dir = M.Norm(Vector3.Lerp(_dir, want, 1 - M.Exp(-dt * 3.6f)));
            // Along the track the camera stays close, to the side it follows a little later.
            var ahead = M.Norm(new Vector3(_dir.X, 0, _dir.Z)); var right = Vector3.Cross(Vector3.UnitY, ahead); Vector3 from = _was - _focus, to = focus - _focus; _was = focus;
            _focus += ahead * Follow(Vector3.Dot(from, ahead), Vector3.Dot(to, ahead), 22f, dt) + right * Follow(Vector3.Dot(from, right), Vector3.Dot(to, right), s.State == SimState.Fell ? 24f : 10f, dt) + Vector3.UnitY * Follow(from.Y, to.Y, 7f + 5f * M.Smooth(M.Abs(to.Y) - 1.5f), dt);
            float speed = s.Ball.V.Length(), fast = M.Clamp01((speed - 8f) / 13f), fov = 55f + 15f * fast; if (s.BoostT > 0) fov += 7; if (s.State == SimState.Won) fov = 58;
            _far += (fast - _far) * (1 - M.Exp(-dt * 2.5f)); Fov += (fov - Fov) * (1 - M.Exp(-dt * 3.5f));
            bool chase = s.BossOn, jump = s.State == SimState.Jumping; float back = Back + (chase ? 7.4f : 0) + (jump ? 1.8f : 0) - fast * .5f, up = Up + (chase ? 4.8f : 0) + (jump ? 1.6f : 0) - fast * .25f;
            var flat = M.Norm(new Vector3(_dir.X, 0, _dir.Z)); var side = Vector3.Cross(Vector3.UnitY, flat);
            // Lean into the turn and a little with the ball.
            float turn = dt > 1e-4f ? Vector3.Dot(_dir - before, side) / dt : 0, lean = s.State == SimState.Rolling ? M.Clamp(turn * .16f + Vector3.Dot(s.Ball.V, side) * .006f, -.10f, .10f) : 0; _lean += (lean - _lean) * (1 - M.Exp(-dt * 4f));
            _dip *= M.Exp(-dt * 6f); float dip = _dip * M.Sin(Math.Min(1, (1 - _dip) * 2.2f) * M.PI) * .5f;
            Pos = _focus - _dir * back + Vector3.UnitY * (up - dip); Look = _focus + flat * (Ahead + 1.6f * _far) + Vector3.UnitY * (_dir.Y * Ahead + 0.7f - dip * .5f);
            // After a fall the view rises over a house that stands in the way.
            float block = 0; if (s.State == SimState.Fell && s.PushOut != null) for (int i = 0; i < 3; i++) { var o = s.PushOut(Vector3.Lerp(Pos, ball, i * .3f), 1.6f); block = Math.Max(block, M.Clamp01(o.Length() / 1.6f)); }
            _over += (block - _over) * (1 - M.Exp(-dt * 5f)); Pos += Vector3.UnitY * (_over * 5f) + flat * (_over * 2.4f);
            if (s.State == SimState.Won)
            {
                // Goes round to the front, so that the ball is seen with the cheering animals on both sides behind it.
                _orbit += dt; float k = M.Smooth(_orbit / 1.0f), w = M.PI * M.Smooth(_orbit / 1.9f) + .16f * M.Sin(_orbit * .7f), c = M.Cos(w), front = M.Clamp01(-c), beside = 1 - c * c; var d = flat * c + side * M.Sin(w);
                Pos = Vector3.Lerp(Pos, _focus - d * (8.2f + 1.6f * front - 1.9f * beside) + Vector3.UnitY * (3.3f + 1.6f * beside), k); Look = Vector3.Lerp(Look, _focus + Vector3.UnitY * (.8f + .9f * front) + d * 2.5f, k);
            }
            else _orbit = 0;
            if (_intro < 1)
            {
                // Flies in over the track. The first swipe makes it hurry.
                _intro = Math.Min(1, _intro + dt * (s.State == SimState.Ready ? .5f : 2.4f)); float k = 1 - M.Smooth(_intro); var f = s.Level.At(a + 42 * k); Pos = Vector3.Lerp(Pos, f.P + side * (2.6f * M.Sin(k * M.PI)) + Vector3.UnitY * (4f + 8 * k) - flat * 5, k > .999f ? 1 : M.Smooth(k * 1.3f)); Look = Vector3.Lerp(Look, s.Level.At(a + 42 * k + 20).P + Vector3.UnitY * 1.5f, M.Smooth(k));
            }
            UpDir = M.Norm(Vector3.UnitY + side * _lean);
            if (Shake > 0.001f) { float q = Shake * Shake * .16f + Shake * .06f; Pos += (side * M.Sin(_t * 71) + Vector3.UnitY * M.Sin(_t * 83)) * q; UpDir = M.Norm(UpDir + side * (M.Sin(_t * 57) * Shake * .012f)); Shake *= M.Exp(-dt * 6f); }
        }
    }
}
