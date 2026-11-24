using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace StickFighter
{
    public sealed class CurrencyWallet
    {
        [Serializable]
        private sealed class Container
        {
            public int schemaVersion = 1;
            public int coins = 1500;
        }

        private static readonly Encoding Utf8 = new UTF8Encoding(false, true);
        private readonly string filePath;
        private int coins = 1500;

        public event Action<int> CoinsChanged;
        public int Coins => coins;

        public CurrencyWallet(string filePath)
        {
            this.filePath = Path.GetFullPath(filePath ?? throw new ArgumentNullException(nameof(filePath)));
            Load();
        }

        public void AddCoins(int amount)
        {
            if (amount <= 0) return;
            coins += amount;
            Save();
            CoinsChanged?.Invoke(coins);
        }

        public bool TrySpend(int amount)
        {
            if (amount <= 0) return true;
            if (coins < amount) return false;
            coins -= amount;
            Save();
            CoinsChanged?.Invoke(coins);
            return true;
        }

        private void Load()
        {
            if (!File.Exists(filePath))
            {
                if (File.Exists(filePath + ".bak")) ReadFile(filePath + ".bak");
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
                if (container != null)
                {
                    coins = Mathf.Max(0, container.coins);
                    return true;
                }
            }
            catch (Exception)
            {
                // Fallback to default
            }
            return false;
        }

        private void Save()
        {
            try
            {
                string dir = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

                var container = new Container { schemaVersion = 1, coins = coins };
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
                // Storage failure gracefully handled
            }
        }
    }
}
