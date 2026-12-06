using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace StickFighter
{
    public sealed class AchievementManager
    {
        [Serializable]
        private sealed class Container
        {
            public int schemaVersion = 1;
            public List<AchievementDefinition> achievements = new List<AchievementDefinition>();
        }

        private static readonly Encoding Utf8 = new UTF8Encoding(false, true);
        private readonly string filePath;
        private readonly List<AchievementDefinition> achievements = new List<AchievementDefinition>();

        public event Action<AchievementDefinition> AchievementUnlocked;
        public event Action<AchievementDefinition> AchievementClaimed;

        public AchievementManager(string filePath)
        {
            this.filePath = Path.GetFullPath(filePath ?? throw new ArgumentNullException(nameof(filePath)));
            Initialize();
        }

        public IReadOnlyList<AchievementDefinition> GetAll() => achievements;

        public void GetSummary(out int completed, out int total)
        {
            total = achievements.Count;
            completed = 0;
            foreach (var a in achievements)
                if (a.IsCompleted) completed++;
        }

        public bool TryClaim(string id, CurrencyWallet wallet)
        {
            if (wallet == null) return false;
            var feat = achievements.Find(a => a.id == id);
            if (feat == null || !feat.IsCompleted || feat.claimed) return false;
            feat.claimed = true;
            Save();
            wallet.AddCoins(feat.reward);
            AchievementClaimed?.Invoke(feat);
            return true;
        }

        public void OnMatchFinished(bool victory, bool flawless, int combo, int guardBlocks, int winStreak)
        {
            bool modified = false;
            if (victory)
            {
                modified |= UpdateProgress("first_win", 1, true);
                modified |= UpdateProgress("win_streak_5", winStreak, false);
                if (flawless) modified |= UpdateProgress("flawless_win", 1, true);
            }
            if (guardBlocks > 0) modified |= UpdateProgress("iron_wall", guardBlocks, true);
            if (combo >= 3) modified |= UpdateProgress("combo_master", 3, true);
            if (modified) Save();
        }

        public void OnMoveSaved(int totalMovesInLibrary)
        {
            bool modified = false;
            modified |= UpdateProgress("move_artisan", 1, true);
            modified |= UpdateProgress("move_collector", totalMovesInLibrary, false);
            if (modified) Save();
        }

        public void OnTrainingElapsed(float durationSeconds)
        {
            if (float.IsNaN(durationSeconds) || float.IsInfinity(durationSeconds) || durationSeconds <= 0f) return;
            int seconds = Mathf.RoundToInt(Mathf.Min(durationSeconds, 86400f));
            bool modified = UpdateProgress("training_dedication", seconds, true);
            if (modified) Save();
        }

        private bool UpdateProgress(string id, int value, bool add)
        {
            if (add && value <= 0) return false;
            var feat = achievements.Find(a => a.id == id);
            if (feat == null || feat.IsCompleted) return false;
            int prev = feat.current;
            feat.current = add ? feat.current + value : Mathf.Max(feat.current, value);
            if (feat.current != prev)
            {
                if (feat.IsCompleted) AchievementUnlocked?.Invoke(feat);
                return true;
            }
            return false;
        }

        private void Initialize()
        {
            achievements.Clear();
            bool loaded = (File.Exists(filePath) && ReadFile(filePath))
                || (File.Exists(filePath + ".bak") && ReadFile(filePath + ".bak"));

            bool added = MergeCatalog();
            if (!loaded || added) Save();
        }

        private bool MergeCatalog()
        {
            var defaults = new[]
            {
                new AchievementDefinition("first_win", "Combat", "FIRST BLOOD",
                    "Win your first battle against CPU opponent", 1, 100, "punch"),
                new AchievementDefinition("move_artisan", "Creation", "MOVE ARTISAN",
                    "Create and save your first custom move in Pose Studio", 1, 100, "punch"),
                new AchievementDefinition("win_streak_5", "Combat", "5-WIN STREAK",
                    "Achieve a consecutive 5-win streak without defeat", 5, 300, "kick"),
                new AchievementDefinition("iron_wall", "Combat", "IRON WALL",
                    "Block 20 incoming attacks using Guard hold or directions", 20, 150, "guard"),
                new AchievementDefinition("combo_master", "Combat", "COMBO MASTER",
                    "Execute a 3-hit combo in a single combat exchange", 3, 200, "kick"),
                new AchievementDefinition("flawless_win", "Combat", "FLAWLESS VICTORY",
                    "Win a match taking 0 damage from start to finish", 1, 250, "guard"),
                new AchievementDefinition("move_collector", "Creation", "MOVE COLLECTOR",
                    "Store 5 custom moves in your personal move library", 5, 250, "punch"),
                new AchievementDefinition("training_dedication", "Training", "TRAINING DEDICATION",
                    "Practice in the Training Gym for at least 3 minutes", 180, 100, "guard")
            };

            bool added = false;
            foreach (var def in defaults)
            {
                if (achievements.Exists(a => a.id == def.id)) continue;
                achievements.Add(def);
                added = true;
            }
            return added;
        }

        private bool ReadFile(string path)
        {
            try
            {
                string json = File.ReadAllText(path, Utf8);
                var container = JsonUtility.FromJson<Container>(json);
                if (container != null && container.achievements != null && container.achievements.Count > 0)
                {
                    achievements.AddRange(container.achievements);
                    return true;
                }
            }
            catch (Exception)
            {
                // Fallback to seeding
            }
            return false;
        }

        private void Save()
        {
            try
            {
                string dir = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

                var container = new Container { schemaVersion = 1, achievements = achievements };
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
