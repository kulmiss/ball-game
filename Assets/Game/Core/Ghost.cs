using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;

namespace BallGame.Core
{
    /// <summary>The path of the fastest run through a level. A see-through ball follows it.</summary>
    public sealed class Ghost
    {
        public const float Rate = 15f; const byte Version = 1;
        /// <summary>Changes with the layout, so that a ghost from an older version of a level is never shown.</summary>
        public uint Stamp; public float Time; public readonly List<float> Splits = new List<float>(); public readonly List<Vector3> Path = new List<Vector3>();

        public static uint StampOf(LevelData lv)
        { uint h = 2166136261; void Mix(int v) { h = (h ^ (uint)v) * 16777619; } Mix(lv.Number); Mix((int)lv.FinishS); for (int i = 0; i < lv.Guide.Count; i += 7) { var p = lv.Guide[i].P; Mix((int)Math.Round(p.X * 4)); Mix((int)Math.Round(p.Y * 4)); } return h; }

        /// <summary>Where the ghost is after t seconds, on a smooth line through the kept points.</summary>
        public Vector3 At(float t)
        {
            int n = Path.Count; float k = M.Clamp(t * Rate, 0, n - 1); int i = Math.Min((int)k, n - 2); if (n < 2) return n > 0 ? Path[0] : Vector3.Zero; k -= i;
            Vector3 a = Path[Math.Max(0, i - 1)], b = Path[i], c = Path[i + 1], d = Path[Math.Min(n - 1, i + 2)];
            return 0.5f * (2 * b + (c - a) * k + (2 * a - 5 * b + 4 * c - d) * (k * k) + (3 * b - a - 3 * c + d) * (k * k * k));
        }
        /// <summary>How many seconds the player is ahead at a checkpoint. Below zero the ghost was faster. Null if unknown.</summary>
        public float? Lead(int checkpoint, float time) => checkpoint >= 1 && checkpoint <= Splits.Count ? Splits[checkpoint - 1] - time : (float?)null;

        public byte[] Save()
        {
            var m = new MemoryStream(); var w = new BinaryWriter(m); w.Write(Version); w.Write(Stamp); w.Write(Time); w.Write((byte)Splits.Count); foreach (var s in Splits) w.Write(s); w.Write((ushort)Path.Count);
            // Each point is kept as the step from the last one, in half centimetres.
            Vector3 at = Vector3.Zero; bool first = true; foreach (var p in Path) { var d = (p - at) * 200; if (first) { first = false; w.Write(p.X); w.Write(p.Y); w.Write(p.Z); at = p; continue; } short x = Q(d.X), y = Q(d.Y), z = Q(d.Z); w.Write(x); w.Write(y); w.Write(z); at += new Vector3(x, y, z) / 200; }
            w.Flush(); return m.ToArray();
        }
        static short Q(float v) => (short)Math.Round(M.Clamp(v, -32000, 32000));
        /// <summary>Reads a kept ghost. Null if it is damaged or belongs to another layout.</summary>
        public static Ghost Load(byte[] file, LevelData lv)
        {
            try
            {
                if (file == null || file.Length < 12) return null; var r = new BinaryReader(new MemoryStream(file)); if (r.ReadByte() != Version) return null; var g = new Ghost { Stamp = r.ReadUInt32(), Time = r.ReadSingle() }; if (g.Stamp != StampOf(lv) || !(g.Time > 1 && g.Time < 3600)) return null;
                int s = r.ReadByte(); for (int i = 0; i < s; i++) g.Splits.Add(r.ReadSingle()); int n = r.ReadUInt16(); if (n < 2) return null; var at = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); g.Path.Add(at);
                for (int i = 1; i < n; i++) { at += new Vector3(r.ReadInt16(), r.ReadInt16(), r.ReadInt16()) / 200; g.Path.Add(at); }
                // A damaged file must never put the ghost somewhere impossible.
                foreach (var p in g.Path) if (!(M.Abs(p.X) < 1e5f && M.Abs(p.Y) < 1e5f && M.Abs(p.Z) < 1e5f)) return null; foreach (var t in g.Splits) if (!(t >= 0 && t <= g.Time)) return null; if (n < g.Time * Rate - 2 || s != lv.Checkpoints.Count - 1) return null;
                return g;
            }
            catch (IOException) { return null; }
        }
    }

    /// <summary>Writes down the path during a run.</summary>
    public sealed class GhostRecorder
    {
        readonly Ghost _g = new Ghost();
        /// <summary>The whole run, once the finish line is crossed.</summary>
        public Ghost Done { get; private set; }
        public void Add(float time, Vector3 p) { if (Done == null && _g.Path.Count < 60 * Ghost.Rate * 5 && time * Ghost.Rate >= _g.Path.Count) _g.Path.Add(p); }
        public void Pass(int checkpoint, float time) { while (_g.Splits.Count < checkpoint) _g.Splits.Add(time); }
        public void Finish(LevelData lv, float time) { if (Done != null || _g.Path.Count < 2 || _g.Path.Count < time * Ghost.Rate - 2) return; _g.Time = time; _g.Stamp = Ghost.StampOf(lv); Done = _g; }
    }
}
