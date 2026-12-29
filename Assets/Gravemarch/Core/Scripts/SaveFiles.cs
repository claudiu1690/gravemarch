using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Gravemarch.Core
{
    /// Save safety (2026-12-29): every save is flushed to disk before it replaces the old one, the save before it stays beside
    /// it as ".backup", and a damaged save is set aside and replaced by that backup when the game starts.
    internal static class SaveFiles
    {
        internal const string BackupSuffix = ".backup", DamagedSuffix = ".damaged";
        const string OldProduct = "Gravemarch March Test";   // the save folder's name before 2026-12-29
        static readonly string[] Names =
            { "gravemarch_save.json", "gravemarch_save.knight.json", "gravemarch_save.sorcerer.json", DeedsStore.FileName };

        internal static void Write(string path, string text)
        {
            string temp = path + ".tmp";
            using (var file = new FileStream(temp, FileMode.Create, FileAccess.Write))
            {
                var bytes = new UTF8Encoding(false).GetBytes(text);
                file.Write(bytes, 0, bytes.Length);
                file.Flush(true);
            }
            if (File.Exists(path)) File.Replace(temp, path, path + BackupSuffix);
            else File.Move(temp, path);
        }

        /// Sets a damaged file aside (never deletes it) and puts its backup back. True when the backup was used.
        internal static bool Recover(string path, Func<string, bool> readable)
        {
            try
            {
                string backup = path + BackupSuffix;
                bool exists = File.Exists(path);
                if (exists && readable(path)) return false;
                bool restore = File.Exists(backup) && readable(backup);
                if (!exists && !restore) return false;
                if (exists)
                {
                    string aside = path + DamagedSuffix;
                    for (int copy = 2; File.Exists(aside); copy++) aside = $"{path}.{copy}{DamagedSuffix}";
                    File.Move(path, aside);
                }
                if (restore) File.Copy(backup, path);
                Debug.LogWarning($"[Save] {Path.GetFileName(path)} was {(exists ? "damaged" : "missing")}; " +
                    (restore ? "its backup was restored" : "it was set aside and there is no backup"));
                return restore;
            }
            catch (Exception e) { Debug.LogWarning("[Save] recovery failed: " + e.Message); return false; }
        }

        /// The game was renamed from "Gravemarch March Test", which moved its save folder: copy the old saves once.
        internal static void CarryOverRename()
        {
            var folder = new DirectoryInfo(Application.persistentDataPath);
            if (folder.Parent != null) CarryOver(Path.Combine(folder.Parent.FullName, OldProduct), folder.FullName);
        }

        /// Copies only, and only into a folder that holds no saves yet; the old folder is left as it was.
        internal static void CarryOver(string from, string to)
        {
            try
            {
                if (!Directory.Exists(from) || string.Equals(Path.GetFullPath(from), Path.GetFullPath(to), StringComparison.OrdinalIgnoreCase)) return;
                foreach (string name in Names)
                    if (File.Exists(Path.Combine(to, name))) return;
                Directory.CreateDirectory(to);
                int copied = 0;
                foreach (string name in Names)
                {
                    string source = Path.Combine(from, name);
                    if (!File.Exists(source)) continue;
                    File.Copy(source, Path.Combine(to, name));
                    copied++;
                }
                if (copied > 0) Debug.Log($"[Save] copied {copied} save files from the old folder");
            }
            catch (Exception e) { Debug.LogWarning("[Save] could not copy the old saves: " + e.Message); }
        }
    }
}
