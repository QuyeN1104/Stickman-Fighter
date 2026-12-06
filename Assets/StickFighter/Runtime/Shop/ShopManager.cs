using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace StickFighter
{
    public sealed class ShopManager
    {
        [Serializable]
        private sealed class InventoryData
        {
            public int schemaVersion = 1;
            public string equippedSkin = "skin_navy";
            public string equippedAccessory = "";
            public List<string> ownedItems = new List<string> { "skin_navy" };
        }

        private static readonly Encoding Utf8 = new UTF8Encoding(false, true);
        private readonly string filePath;
        private readonly List<ShopItemDefinition> catalog = new List<ShopItemDefinition>();
        private readonly HashSet<string> owned = new HashSet<string>(StringComparer.Ordinal);
        private string equippedSkin = "skin_navy";
        private string equippedAccessory = "";

        public event Action<string> ItemPurchased;
        public event Action<string> ItemEquipped;

        public string EquippedSkinId => equippedSkin;
        public string EquippedAccessoryId => equippedAccessory;

        public ShopManager(string filePath)
        {
            this.filePath = Path.GetFullPath(filePath ?? throw new ArgumentNullException(nameof(filePath)));
            InitializeCatalog();
            LoadInventory();
        }

        public IReadOnlyList<ShopItemDefinition> GetCatalog() => catalog;

        public bool IsOwned(string id) => owned.Contains(id);

        public bool TryPurchase(string id, CurrencyWallet wallet)
        {
            var item = catalog.Find(i => i.id == id);
            if (item == null || IsOwned(id)) return false;
            if (wallet == null || !wallet.TrySpend(item.price)) return false;

            owned.Add(id);
            bool equipped = false;
            if (item.category == "Skin") { equippedSkin = id; equipped = true; }
            else if (item.category == "Accessory") { equippedAccessory = id; equipped = true; }

            SaveInventory();
            ItemPurchased?.Invoke(id);
            if (equipped) ItemEquipped?.Invoke(id);
            return true;
        }

        public void Equip(string id)
        {
            if (!IsOwned(id)) return;
            var item = catalog.Find(i => i.id == id);
            if (item == null) return;

            if (item.category == "Skin") equippedSkin = id;
            else if (item.category == "Accessory") equippedAccessory = id;

            SaveInventory();
            ItemEquipped?.Invoke(id);
        }

        public Color GetEquippedSkinColor()
        {
            var item = catalog.Find(i => i.id == equippedSkin);
            return item != null ? item.color : new Color(.024f, .114f, .286f);
        }

        private void InitializeCatalog()
        {
            catalog.Clear();
            // Skins
            catalog.Add(new ShopItemDefinition("skin_navy", "Skin", "CLASSIC NAVY", "DEFAULT PALETTE",
                0, "The original deep navy color of the Stick Fighter champion.",
                new Color(.024f, .114f, .286f), "guard"));
            catalog.Add(new ShopItemDefinition("skin_cyan", "Skin", "NEON CYAN", "SPECIAL PALETTE",
                500, "Vibrant neon body glow that electrifies strikes and stands out in every arena match.",
                new Color(0.11f, 0.83f, 0.89f), "guard"));
            catalog.Add(new ShopItemDefinition("skin_crimson", "Skin", "CRIMSON FURY", "WARRIOR PALETTE",
                500, "Blazing red shade channeling intense combat determination.",
                new Color(0.95f, 0.22f, 0.22f), "kick"));
            catalog.Add(new ShopItemDefinition("skin_ninja", "Skin", "SHADOW NINJA", "STEALTH PALETTE",
                750, "Midnight black silhouette tailored for swift and evasive counterattacks.",
                new Color(0.12f, 0.14f, 0.18f), "punch"));
            catalog.Add(new ShopItemDefinition("skin_gold", "Skin", "GOLDEN MASTER", "CHAMPION PALETTE",
                1000, "Gleaming golden luster reserved for elite tournament victors.",
                new Color(1.0f, 0.82f, 0.12f), "kick"));

            // Accessories
            catalog.Add(new ShopItemDefinition("acc_headband", "Accessory", "NINJA HEADBAND", "HEAD ACCESSORY",
                300, "Crimson forehead cloth streaming dynamically with every sprint.",
                new Color(1f, 0.27f, 0.27f), "guard"));
            catalog.Add(new ShopItemDefinition("acc_gloves", "Accessory", "BOXING GLOVES", "HAND ACCESSORY",
                400, "Padded red leather gloves delivering satisfying visual weight to strikes.",
                new Color(0.87f, 0.13f, 0.13f), "punch"));
            catalog.Add(new ShopItemDefinition("acc_belt", "Accessory", "CHAMPION BELT", "WAIST ACCESSORY",
                500, "Gold-buckled master belt worn proudly around the waist.",
                new Color(1f, 0.84f, 0.19f), "guard"));

            // Move Packs
            catalog.Add(new ShopItemDefinition("move_uppercut", "MovePack", "DRAGON UPPERCUT", "TEMPLATE MOVE",
                450, "High-power lifting punch that drives opponents into the air.",
                new Color(0.03f, 0.5f, 0.61f), "punch"));
            catalog.Add(new ShopItemDefinition("move_tornado", "MovePack", "TORNADO KICK", "TEMPLATE MOVE",
                600, "360-degree sweep kick with broad horizontal reach and launch force.",
                new Color(0.03f, 0.5f, 0.61f), "kick"));
            catalog.Add(new ShopItemDefinition("move_ironwall", "MovePack", "IRON WALL GUARD", "TEMPLATE GUARD",
                400, "Compact defensive stance designed to minimize movement stamina penalty.",
                new Color(0.03f, 0.5f, 0.61f), "guard"));
        }

        private void LoadInventory()
        {
            owned.Clear();
            owned.Add("skin_navy"); // Always owned
            equippedSkin = "skin_navy";
            equippedAccessory = "";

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
                var data = JsonUtility.FromJson<InventoryData>(json);
                if (data != null && data.ownedItems != null)
                {
                    foreach (var id in data.ownedItems) owned.Add(id);
                    if (!string.IsNullOrEmpty(data.equippedSkin) && owned.Contains(data.equippedSkin))
                        equippedSkin = data.equippedSkin;
                    if (!string.IsNullOrEmpty(data.equippedAccessory) && owned.Contains(data.equippedAccessory))
                        equippedAccessory = data.equippedAccessory;
                    return true;
                }
            }
            catch (Exception)
            {
                // Fallback to defaults
            }
            return false;
        }

        private void SaveInventory()
        {
            try
            {
                string dir = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

                var data = new InventoryData
                {
                    schemaVersion = 1,
                    equippedSkin = equippedSkin,
                    equippedAccessory = equippedAccessory,
                    ownedItems = new List<string>(owned)
                };
                string json = JsonUtility.ToJson(data, true);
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
