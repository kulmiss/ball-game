using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Text;

namespace BallGame.Core
{
    /// <summary>The sculpted models from tools/art/sculpt.py. The host loads the file once at the start.</summary>
    public static class ModelBank
    {
        static readonly List<string> Names = new List<string>(); static readonly List<MeshData> Meshes = new List<MeshData>();
        static readonly Dictionary<string, int> ByName = new Dictionary<string, int>();
        public static bool Loaded => Meshes.Count > 0;
        public static int Count => Meshes.Count;
        /// <summary>The number of a model, or -1.</summary>
        public static int Index(string name) => ByName.TryGetValue(name, out int i) ? i : -1;
        /// <summary>Numbers from FarStart on are the light versions of the same models, for use far away.</summary>
        public const int FarStart = 1000;
        static readonly Dictionary<int, MeshData> Light = new Dictionary<int, MeshData>();
        public static MeshData Get(int i) { if (i >= FarStart) return Far(i - FarStart); return i >= 0 && i < Meshes.Count ? Meshes[i] : new MeshData(); }
        /// <summary>A level is made beside the game, so two may ask at the same time.</summary>
        static MeshData Far(int i) { lock (Light) return MakeFar(i); }
        static MeshData MakeFar(int i)
        {
            if (Light.TryGetValue(i, out var l)) return l; var m = Get(i); if (m.T.Count < 450) return Light[i] = m;
            Vector3 lo = new Vector3(1e9f), hi = -lo; foreach (var v in m.V) { lo = Vector3.Min(lo, v); hi = Vector3.Max(hi, v); }
            return Light[i] = m.Coarse((hi - lo).Length() / 15);
        }
        /// <summary>The light version of a model, or the mesh itself if it is not one of the models.</summary>
        public static MeshData Far(MeshData m) { int i = Meshes.IndexOf(m); return i < 0 ? m : Far(i); }
        public static MeshData Get(string name) => Get(Index(name));

        public static void Load(byte[] file)
        {
            Names.Clear(); Meshes.Clear(); Light.Clear(); ByName.Clear(); var r = new BinaryReader(new MemoryStream(file)); if (r.ReadInt32() != 0x314D4742) throw new InvalidDataException("Not a model file"); int n = r.ReadInt32();
            for (int k = 0; k < n; k++)
            {
                string name = Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte())); int nv = r.ReadInt32(), nt = r.ReadInt32(); var m = new MeshData();
                for (int i = 0; i < nv; i++) m.V.Add(new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
                for (int i = 0; i < nv; i++) m.N.Add(M.Norm(new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte())));
                for (int i = 0; i < nv; i++) m.C.Add((r.ReadByte() << 16) | (r.ReadByte() << 8) | r.ReadByte());
                for (int i = 0; i < nv; i++) m.U.Add(new Vector2(r.ReadSingle(), r.ReadSingle()));
                m.A.AddRange(r.ReadBytes(nv)); for (int i = 0; i < nt; i++) m.T.Add(r.ReadUInt16());
                ByName[name] = Meshes.Count; Names.Add(name); Meshes.Add(m);
            }
        }
    }
}
