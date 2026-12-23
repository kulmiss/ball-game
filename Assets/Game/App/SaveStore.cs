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
        static string GhostFile(int level) => Path.Combine(Application.persistentDataPath, "ghosts", level + ".bin");
        /// <summary>The fastest run of a level, or null.</summary>
        public static Ghost ReadGhost(LevelData lv) { try { var f = GhostFile(lv.Number); return File.Exists(f) ? Ghost.Load(File.ReadAllBytes(f), lv) : null; } catch (Exception e) { Debug.LogWarning("Could not read ghost: " + e.Message); return null; } }
        public static void WriteGhost(int level, Ghost g) { try { var f = GhostFile(level); Directory.CreateDirectory(Path.GetDirectoryName(f)); File.WriteAllBytes(f, g.Save()); } catch (Exception e) { Debug.LogWarning("Could not save ghost: " + e.Message); } }
        static string Backup => File_ + ".bak";
        public static SaveData Load() => Read(File_) ?? Read(Backup) ?? new SaveData();
        static SaveData Read(string p)
        {
            try { if (!File.Exists(p)) return null; var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(p)); return d == null || d.Version < 1 ? null : d.Fix(); }
            catch (Exception e) { Debug.LogWarning("Could not read save: " + e.Message); return null; }
        }
        /// <summary>Returns false if the phone could not store it, for example because it is full.</summary>
        public static bool Write(SaveData d)
        {
            try
            {
                string tmp = File_ + ".tmp"; var bytes = System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(d));
                using (var f = new FileStream(tmp, FileMode.Create, FileAccess.Write)) { f.Write(bytes, 0, bytes.Length); f.Flush(true); }   // really on the disk before the old one goes
                if (File.Exists(File_)) { if (File.Exists(Backup)) File.Delete(Backup); File.Move(File_, Backup); }
                File.Move(tmp, File_); return true;
            }
            catch (Exception e) { Debug.LogError("Could not save: " + e.Message); return false; }
        }
    }
}
