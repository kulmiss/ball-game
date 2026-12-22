using System;
using System.IO;
using BallGame.Core;
using UnityEngine;

namespace BallGame
{
    /// <summary>Keeps progress in a file on the phone, with a backup in case writing is interrupted.</summary>
    public static class SaveStore
    {
        static string File_ => Path.Combine(Application.persistentDataPath, "save.json");
        static string Backup => File_ + ".bak";
        public static SaveData Load() => Read(File_) ?? Read(Backup) ?? new SaveData();
        static SaveData Read(string p)
        {
            try { if (!File.Exists(p)) return null; var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(p)); return d == null || d.Version < 1 ? null : d.Fix(); }
            catch (Exception e) { Debug.LogWarning("Could not read save: " + e.Message); return null; }
        }
        public static void Write(SaveData d)
        {
            try
            {
                string tmp = File_ + ".tmp"; File.WriteAllText(tmp, JsonUtility.ToJson(d));
                if (File.Exists(File_)) { if (File.Exists(Backup)) File.Delete(Backup); File.Move(File_, Backup); }
                File.Move(tmp, File_);
            }
            catch (Exception e) { Debug.LogError("Could not save: " + e.Message); }
        }
    }
}
