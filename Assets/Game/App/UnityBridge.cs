using System.Collections.Generic;
using BallGame.Core;
using UnityEngine;
using UnityEngine.Rendering;
using N = System.Numerics;

namespace BallGame
{
    /// <summary>Turns data from the game core into Unity types.</summary>
    public static class UnityBridge
    {
        public static Vector3 U(this N.Vector3 v) => new Vector3(v.X, v.Y, v.Z);
        public static Quaternion U(this N.Quaternion q) => new Quaternion(q.X, q.Y, q.Z, q.W);
        public static Color32 Rgb(int c, byte a = 255) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, a);

        public static Mesh ToMesh(MeshData d, string name)
        {
            var v = new List<Vector3>(d.V.Count); var n = new List<Vector3>(d.V.Count); var c = new List<Color32>(d.V.Count); var u = new List<Vector2>(d.V.Count);
            for (int i = 0; i < d.V.Count; i++) { v.Add(d.V[i].U()); n.Add(d.N[i].U()); c.Add(Rgb(d.C[i], d.A[i])); u.Add(new Vector2(d.U[i].X, d.U[i].Y)); }
            var m = new Mesh { name = name, indexFormat = d.V.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetUVs(0, u); m.SetTriangles(d.T, 0); m.RecalculateBounds(); m.UploadMeshData(true); return m;
        }

        /// <summary>A sphere whose texture has its middle on +Z, matching Balls.Texture.</summary>
        public static Mesh BallMesh(int seg, int rings, float r)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int y = 0; y <= rings; y++) for (int x = 0; x <= seg; x++)
            {
                float a = (x / (float)seg - 0.5f) * 2 * Mathf.PI, b = (y / (float)rings - 0.5f) * Mathf.PI; var d = new Vector3(Mathf.Cos(b) * Mathf.Sin(a), Mathf.Sin(b), Mathf.Cos(b) * Mathf.Cos(a));
                v.Add(d * r); n.Add(d); uv.Add(new Vector2(x / (float)seg, y / (float)rings));
                if (x < seg && y < rings) { int i = y * (seg + 1) + x; t.AddRange(new[] { i, i + 1, i + seg + 1, i + 1, i + seg + 2, i + seg + 1 }); }
            }
            var m = new Mesh { name = "Ball" }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetColors(new Color32[v.Count]); m.SetTriangles(t, 0); m.RecalculateBounds(); return m;
        }
        public static Texture2D BallTexture(int ball, int w)
        { var t = new Texture2D(w, w / 2, TextureFormat.RGB24, true) { name = "Ball paint", wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp }; t.LoadRawTextureDataSafe(Balls.Texture(ball, w, w / 2)); return t; }
        static void LoadRawTextureDataSafe(this Texture2D t, byte[] rgb)
        { var c = new Color32[rgb.Length / 3]; for (int i = 0; i < c.Length; i++) c[i] = new Color32(rgb[i * 3], rgb[i * 3 + 1], rgb[i * 3 + 2], 255); t.SetPixels32(c); t.Apply(true, true); }

        static Texture2D _star;
        /// <summary>A small four-pointed sparkle.</summary>
        public static Texture2D Star { get { if (_star != null) return _star; const int s = 64; _star = new Texture2D(s, s, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp }; var c = new Color32[s * s]; for (int y = 0; y < s; y++) for (int x = 0; x < s; x++) { float a = (x + .5f) / s * 2 - 1, b = (y + .5f) / s * 2 - 1; c[y * s + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(1.2f - (Mathf.Abs(a * b) * 14 + a * a + b * b) * 1.2f))); } _star.SetPixels32(c); _star.Apply(); return _star; } }
        static Texture2D _dot;
        /// <summary>A soft round dot for particles and shadows.</summary>
        static Texture2D _band;
        /// <summary>Soft at both long sides, for the streak behind the ball.</summary>
        public static Texture2D Band { get { if (_band != null) return _band; const int h = 32; _band = new Texture2D(4, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp }; var c = new Color32[4 * h]; for (int y = 0; y < h; y++) for (int x = 0; x < 4; x++) c[y * 4 + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.SmoothStep(0, 1, 1 - Mathf.Abs((y + .5f) / h * 2 - 1)))); _band.SetPixels32(c); _band.Apply(); return _band; } }
        public static Texture2D Dot { get { if (_dot != null) return _dot; const int s = 64; _dot = new Texture2D(s, s, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp }; var c = new Color32[s * s]; for (int y = 0; y < s; y++) for (int x = 0; x < s; x++) { float d = new Vector2(x - s / 2f + .5f, y - s / 2f + .5f).magnitude / (s / 2f); c[y * s + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.SmoothStep(0, 1, 1 - d))); } _dot.SetPixels32(c); _dot.Apply(); return _dot; } }
    }
}
