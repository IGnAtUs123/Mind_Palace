using System;
using System.IO;
using UnityEngine;

namespace KomnataPamyati
{
    public class SaveSystem
    {
        readonly string main, backup, temp, settings;
        public string Warning { get; private set; }

        public SaveSystem(string folder)
        {
            Directory.CreateDirectory(folder);
            main = Path.Combine(folder, "progress.json");
            backup = Path.Combine(folder, "progress.bak");
            temp = Path.Combine(folder, "progress.tmp");
            settings = Path.Combine(folder, "settings.json");
        }

        public Progress LoadProgress()
        {
            Warning = null;
            var p = TryRead(main) ?? TryRead(backup);
            if (p != null) return p;
            if (File.Exists(main) || File.Exists(backup)) Warning = "Файл прогресса повреждён. Прогресс начат заново.";
            return new Progress();
        }

        static Progress TryRead(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var p = JsonUtility.FromJson<Progress>(File.ReadAllText(path));
                return p != null && p.version == 1 && p.completedLevels != null && p.bestScores != null ? p : null;
            }
            catch (Exception) { return null; }
        }

        // Сначала временный файл, затем замена основного; прежняя версия остаётся в progress.bak
        public void SaveProgress(Progress p)
        {
            File.WriteAllText(temp, JsonUtility.ToJson(p, true));
            if (TryRead(main) != null) File.Copy(main, backup, true);
            File.Copy(temp, main, true);
            File.Delete(temp);
        }

        public Settings LoadSettings()
        {
            try { if (File.Exists(settings)) return JsonUtility.FromJson<Settings>(File.ReadAllText(settings)) ?? new Settings(); }
            catch (Exception) { }
            return new Settings();
        }

        public void SaveSettings(Settings s) { File.WriteAllText(settings, JsonUtility.ToJson(s, true)); }
    }
}
