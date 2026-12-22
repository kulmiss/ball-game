using System.Numerics;

namespace BallGame.Core
{
    /// <summary>The follow camera: behind and above the ball, turning smoothly with the track.</summary>
    public sealed class CameraRig
    {
        public Vector3 Pos, Look; public float Fov = 58f, Shake;
        Vector3 _dir = Vector3.UnitZ, _focus; float _t; bool _set;
        public float Back = 6.6f, Up = 4.3f, Ahead = 5.5f;

        public void Snap() => _set = false;
        public void Update(Sim s, Vector3 ball, float dt)
        {
            float a = s.Ball.S; var want = M.Norm(s.Level.At(a + 7).P - s.Level.At(a - 1).P); want.Y *= 0.55f; want = M.Norm(want);
            var focus = ball; _t += dt;
            // Small hops should not shake the view, and a falling ball leaves the view.
            if (!_set) { _dir = want; _focus = focus; _set = true; }
            if (s.State == SimState.Fell) { focus = _focus + (ball - _focus) * new Vector3(0.6f, 0.12f, 0.6f); }
            _dir = M.Norm(Vector3.Lerp(_dir, want, 1 - M.Exp(-dt * 3.2f)));
            _focus.X += (focus.X - _focus.X) * (1 - M.Exp(-dt * 10f)); _focus.Z += (focus.Z - _focus.Z) * (1 - M.Exp(-dt * 22f));
            _focus.Y += (focus.Y - _focus.Y) * (1 - M.Exp(-dt * (M.Abs(focus.Y - _focus.Y) > 2f ? 12f : 7f)));
            float speed = s.Ball.V.Length(), fov = 56f + M.Clamp((speed - 8f) * 0.7f, 0, 11f); if (s.BoostT > 0) fov += 5;
            Fov += (fov - Fov) * (1 - M.Exp(-dt * 3f));
            bool chase = s.BossOn; float back = Back + (chase ? 7f : 0) + (s.State == SimState.Jumping ? 1.5f : 0), up = Up + (chase ? 4.2f : 0) + (s.State == SimState.Jumping ? 1.2f : 0);
            var flat = M.Norm(new Vector3(_dir.X, 0, _dir.Z));
            Pos = _focus - _dir * back + Vector3.UnitY * up; Look = _focus + flat * Ahead + Vector3.UnitY * (_dir.Y * Ahead + 0.4f);
            if (Shake > 0.001f) { Pos += new Vector3(M.Sin(_t * 71), M.Sin(_t * 83), 0) * (Shake * 0.22f); Shake *= M.Exp(-dt * 7f); }
        }
    }
}
