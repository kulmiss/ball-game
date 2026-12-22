using System;
using System.Numerics;

namespace BallGame.Core
{
    /// <summary>Small deterministic random generator. Gives the same levels on every device.</summary>
    public struct Rng
    {
        uint _s;
        public Rng(uint seed) { _s = seed * 2654435761u ^ 0x9E3779B9u; if (_s == 0) _s = 1; for (int i = 0; i < 4; i++) Next(); }
        public uint Next() { _s ^= _s << 13; _s ^= _s >> 17; _s ^= _s << 5; return _s; }
        public float Value() => (Next() >> 8) / 16777216f;
        public float Range(float a, float b) => a + (b - a) * Value();
        /// <summary>Whole number from a up to, but not including, b.</summary>
        public int Range(int a, int b) => a + (int)(Next() % (uint)(b - a));
        public bool Chance(float p) => Value() < p;
        public float Sign() => (Next() & 64) != 0 ? 1f : -1f;
    }

    /// <summary>Space convention is Unity's: X right, Y up, Z forward.</summary>
    public static class M
    {
        public const float PI = 3.14159265f;
        public const float Deg = PI / 180f;
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static float Clamp01(float v) => Clamp(v, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * t;
        public static float Smooth(float t) { t = Clamp01(t); return t * t * (3f - 2f * t); }
        public static float Sin(float a) => (float)Math.Sin(a);
        public static float Cos(float a) => (float)Math.Cos(a);
        public static float Sqrt(float a) => (float)Math.Sqrt(a);
        public static float Exp(float a) => (float)Math.Exp(a);
        public static float Abs(float a) => a < 0 ? -a : a;
        public static float Frac(float a) => a - (float)Math.Floor(a);
        public static Vector3 Norm(Vector3 v)
        {
            float l = v.Length();
            return l > 1e-6f ? v / l : Vector3.UnitY;
        }
        /// <summary>Rotation whose X, Y and Z axes are right, up and forward.</summary>
        public static Quaternion Basis(Vector3 r, Vector3 u, Vector3 f)
        {
            var m = new Matrix4x4(r.X, r.Y, r.Z, 0, u.X, u.Y, u.Z, 0, f.X, f.Y, f.Z, 0, 0, 0, 0, 1);
            return Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(m));
        }
        public static Vector3 Rot(Quaternion q, Vector3 v) => Vector3.Transform(v, q);
        public static Quaternion AxisAngle(Vector3 axis, float rad) => Quaternion.CreateFromAxisAngle(axis, rad);
        /// <summary>Applies a first, then b.</summary>
        public static Quaternion Then(Quaternion a, Quaternion b) => Quaternion.Normalize(b * a);
    }
}
