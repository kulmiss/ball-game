using System;
using System.Numerics;

namespace BallGame.Core
{
    /// <summary>The follow camera: low behind the ball, leaning into turns, wider when fast. It flies in at the start and circles the ball after a win.</summary>
    public sealed class CameraRig
    {
        public Vector3 Pos, Look, UpDir = Vector3.UnitY; public float Fov = 58f, Shake;
        Vector3 _dir = Vector3.UnitZ, _focus, _was; float _t, _lean, _dip, _orbit, _intro = 1, _far, _over, _above, _chase, _chase0, _jump, _jump0, _dipT, _lift, _fell; bool _set;
        public float Back = 6.1f, Up = 3.7f, Ahead = 6.2f;

        /// <summary>Starts again right behind the ball. With intro the camera first flies in from the front.</summary>
        /// <summary>True while the camera still flies in at the start.</summary>
        public bool Arriving => _intro < .93f;
        public void Snap(bool intro = false) { _set = false; _intro = intro ? 0 : 1; _lean = _dip = _orbit = _over = _above = _chase = _chase0 = _jump = _jump0 = _dipT = _lift = _fell = Shake = 0; }

        /// <summary>How far to move towards something that itself went from a to b during this picture. Uneven pictures give the same path as even ones.</summary>
        static float Follow(float a, float b, float rate, float dt)
        { if (dt < 1e-5f) return 0; float lag = (b - a) / (rate * dt); return b - lag + (lag - a) * M.Exp(-rate * dt); }
        /// <summary>Moves k to 1 or back to 0 with a soft start and a soft end.</summary>
        static void Glide(ref float k, ref float first, bool on, float dt) { float e = 1 - M.Exp(-dt * 7f); first += ((on ? 1 : 0) - first) * e; k += (first - k) * e; }
        /// <summary>How steeply one must look down at the ball to see it over the boss behind it.</summary>
        static float BossAngle(LevelData level, float at, Vector3 ball)
        {
            var f = level.At(Math.Max(0, at)); float back = Math.Min(0, at); bool round = level.Boss == BossKind.Snowball || level.Boss == BossKind.Boulder;
            if (round) { var to = f.At(0, 2.4f, back) - ball; float away = MathF.Sqrt(to.X * to.X + to.Z * to.Z); return MathF.Atan2(to.Y, Math.Max(.1f, away)) + MathF.Asin(Math.Min(1, 2.8f / Math.Max(2.8f, to.Length()))); }
            // Both upper edges count: on a slope the rear one can stand higher.
            float most = 0; for (int i = -1; i < 2; i += 2) { var to = f.At(0, level.Boss == BossKind.Matatu ? 4.3f : 3.6f, back + 3.5f * i) - ball; most = Math.Max(most, MathF.Atan2(to.Y, Math.Max(.1f, MathF.Sqrt(to.X * to.X + to.Z * to.Z)))); }
            return most;
        }
        /// <summary>Reacts to what just happened. Bigger hits shake more.</summary>
        public void On(in SimEvent e)
        {
            switch (e.Kind)
            {
                case Ev.Hit: Shake = M.Clamp(.5f + e.Amount * .06f, .6f, 1.5f); break;
                case Ev.Bump: Shake = Math.Max(Shake, .4f); break;
                case Ev.Land: if (e.Amount > 4) { float hit = Math.Min(1, e.Amount / 14); Shake = Math.Max(Shake, hit * .5f); if (_dipT > .25f || hit > _dip * 1.5f) { _dip = hit; _dipT = 0; } } break;
                case Ev.Crush: Shake = 1.1f; break;
                case Ev.Fire: Shake = Math.Max(Shake, .6f); break;
                case Ev.ShieldBreak: Shake = .8f; break;
                case Ev.Caught: Shake = 1.7f; break;
                case Ev.PadLand: Shake = Math.Max(Shake, .3f); break;
            }
        }

        public void Update(Sim s, Vector3 ball, float dt)
        {
            float a = s.Ball.S; var want = M.Norm(s.Level.At(a + 8).P - s.Level.At(a - 1).P); want.Y *= 0.6f; want = M.Norm(want);
            var focus = ball; _t += dt;
            // Small hops should not shake the view, and a falling ball leaves the view.
            if (!_set) { _dir = want; _focus = _was = focus; _set = true; }
            _fell += ((s.State == SimState.Fell ? 1 : 0) - _fell) * (1 - M.Exp(-dt * 6f)); if (s.State == SimState.Fell) focus = _focus + (ball - _focus) * new Vector3(1f, 1 - .55f * _fell, 1f);
            var before = _dir; _dir = M.Norm(Vector3.Lerp(_dir, want, 1 - M.Exp(-dt * 3.6f)));
            // Along the track the camera stays close, to the side it follows a little later.
            var ahead = M.Norm(new Vector3(_dir.X, 0, _dir.Z)); var right = Vector3.Cross(Vector3.UnitY, ahead); Vector3 from = _was - _focus, to = focus - _focus; _was = focus;
            _focus += ahead * Follow(Vector3.Dot(from, ahead), Vector3.Dot(to, ahead), 22f, dt) + right * Follow(Vector3.Dot(from, right), Vector3.Dot(to, right), 10f + 14f * _fell, dt) + Vector3.UnitY * Follow(from.Y, to.Y, 7f + 5f * M.Smooth(M.Abs(to.Y) - 1.5f), dt);
            float speed = s.Ball.V.Length(), fast = M.Clamp01((speed - 8f) / 13f), fov = 55f + 15f * fast; if (s.BoostT > 0) fov += 7; if (s.State == SimState.Won) fov = 58;
            _far += (fast - _far) * (1 - M.Exp(-dt * 2.5f)); Fov += (fov - Fov) * (1 - M.Exp(-dt * 3.5f));
            bool chase = s.BossOn; Glide(ref _chase, ref _chase0, chase, dt); Glide(ref _jump, ref _jump0, s.State == SimState.Jumping, dt);   // steps back smoothly for the boss and for the big jump
            float back = Back + _chase * (7.4f + (s.BossS - s.BossMid)) + _jump * 1.8f - fast * .5f, up = Up + _chase * (4.8f + .5f * (s.BossS - s.BossMid)) + _jump * 1.6f - fast * .25f;
            float big = s.SeenSize - Sim.R; back += big * (big > 0 ? 4.2f : 5.5f); up += big * (big > 0 ? 2.2f : 3.6f);   // steps back from a giant and close to a tiny ball
            var flat = M.Norm(new Vector3(_dir.X, 0, _dir.Z)); var side = Vector3.Cross(Vector3.UnitY, flat);
            // Lean into the turn and a little with the ball.
            float turn = dt > 1e-4f ? Vector3.Dot(_dir - before, side) / dt : 0, lean = s.State == SimState.Rolling ? M.Clamp(turn * .16f + Vector3.Dot(s.Ball.V, side) * .006f, -.10f, .10f) : 0; _lean += (lean - _lean) * (1 - M.Exp(-dt * 4f));
            _dipT += dt; float dq = _dipT / .1f, dip = _dip * .42f * dq * dq * M.Exp(2 - 2 * dq);   // sinks and comes up again, without a sudden start
            Pos = _focus - _dir * back + Vector3.UnitY * (up - dip); Look = _focus + flat * (Ahead + 1.6f * _far) + Vector3.UnitY * (_dir.Y * Ahead + 0.7f - dip * .5f);
            // When the boss is close the view climbs, so that it never stands in front of the ball.
            float hidden = 0; if (chase) { float now = MathF.Atan2(Pos.Y - ball.Y, Math.Max(.1f, back)); hidden = Math.Max(0, Math.Min(BossAngle(s.Level, s.BossMid, ball) + .05f, 1.1f) - now); }
            _above += (hidden - _above) * (1 - M.Exp(-dt * (hidden > _above ? 9f : 3f)));
            if (_above > .001f) { var arm = Pos - ball; Pos = ball + Vector3.Transform(arm, Quaternion.CreateFromAxisAngle(side, _above)); }
            // After a fall the view rises over a house that stands in the way.
            bool below = s.State == SimState.Fell || (s.State == SimState.Rolling && ball.Y < s.Level.At(a).P.Y - 2); float block = 0; if (below && s.PushOut != null) for (int i = 0; i < 3; i++) { var o = s.PushOut(Vector3.Lerp(Pos, ball, i * .3f), 1.6f); block = Math.Max(block, M.Clamp01(o.Length() / 1.6f)); }
            _over += (block - _over) * (1 - M.Exp(-dt * 5f)); Pos += Vector3.UnitY * (_over * 5f) + flat * (_over * 2.4f);
            // And it never dips into a hill.
            float low = 0; if (below && s.Ground != null) low = Math.Max(0, Math.Max(s.Ground(Pos.X, Pos.Z), s.Water != null ? s.Water(Pos.X, Pos.Z) : -1e9f) + 1.3f - Pos.Y); _lift += (low - _lift) * (1 - M.Exp(-dt * (low > _lift ? 14f : 3f))); Pos += Vector3.UnitY * _lift;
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
