using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace StickFighter
{
    public sealed class MatchHistoryDatabase
    {
        [Serializable]
        private sealed class Container
        {
            public int schemaVersion = 1;
            public List<MatchRecord> records = new List<MatchRecord>();
        }

        private static readonly Encoding Utf8 = new UTF8Encoding(false, true);
        private readonly string filePath;
        private readonly List<MatchRecord> cache = new List<MatchRecord>();

        public MatchHistoryDatabase(string filePath)
        {
            this.filePath = Path.GetFullPath(filePath ?? throw new ArgumentNullException(nameof(filePath)));
            Load();
        }

        public IReadOnlyList<MatchRecord> GetAll() => cache;

        public void RecordMatch(MatchRecord record)
        {
            if (record == null) return;
            if (string.IsNullOrEmpty(record.id)) record.id = "M" + DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            if (record.timestamp == 0) record.timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (string.IsNullOrEmpty(record.dateString)) record.dateString = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            cache.Insert(0, record);
            if (cache.Count > 100) cache.RemoveRange(100, cache.Count - 100);
            Save();
        }

        public void GetStats(out int totalMatches, out int wins, out int bestWinStreak, out int totalCoins)
        {
            totalMatches = cache.Count;
            wins = 0;
            bestWinStreak = 0;
            totalCoins = 0;
            int currentStreak = 0;
            for (int i = cache.Count - 1; i >= 0; i--)
            {
                var r = cache[i];
                totalCoins += r.coinsEarned;
                if (r.outcome == "VICTORY")
                {
                    wins++;
                    currentStreak++;
                    if (currentStreak > bestWinStreak) bestWinStreak = currentStreak;
                }
                else if (r.outcome == "DEFEAT")
                {
                    currentStreak = 0;
                }
            }
        }

        private void Load()
        {
            cache.Clear();
            if (!File.Exists(filePath))
            {
                if (File.Exists(filePath + ".bak"))
                {
                    ReadFile(filePath + ".bak");
                }
                return;
            }
            if (!ReadFile(filePath))
            {
                if (File.Exists(filePath + ".bak")) ReadFile(filePath + ".bak");
            }
        }

        private bool ReadFile(string path)
        {
            try
            {
                string json = File.ReadAllText(path, Utf8);
                var container = JsonUtility.FromJson<Container>(json);
                if (container != null && container.records != null)
                {
                    cache.AddRange(container.records);
                    return true;
                }
            }
            catch (Exception)
            {
                // Fallback to empty cache on corrupt JSON
            }
            return false;
        }

        private void Save()
        {
            try
            {
                string dir = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

                var container = new Container { schemaVersion = 1, records = cache };
                string json = JsonUtility.ToJson(container, true);
                string temp = filePath + ".tmp";
                File.WriteAllText(temp, json, Utf8);

                if (File.Exists(filePath))
                {
                    string backup = filePath + ".bak";
                    if (File.Exists(backup)) File.Delete(backup);
                    File.Copy(filePath, backup);
                }

                File.Copy(temp, filePath, true);
                File.Delete(temp);
            }
            catch (Exception)
            {
                // Storage failure gracefully ignored
            }
        }
    }
}
