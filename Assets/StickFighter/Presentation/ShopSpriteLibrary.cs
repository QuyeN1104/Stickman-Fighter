using System;
using UnityEngine;

namespace StickFighter
{
    public sealed class ShopSpriteLibrary : MonoBehaviour
    {
        [Serializable]
        public struct Entry
        {
            public string id;
            public Sprite sprite;
        }

        [SerializeField] private Sprite coinSprite;
        [SerializeField] private Entry[] entries;

        public Sprite CoinSprite => coinSprite;

        public void Configure(Sprite coin, Entry[] itemEntries)
        {
            coinSprite = coin;
            entries = itemEntries;
        }

        public Sprite GetSprite(string id)
        {
            if (entries == null) return null;
            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i].id == id) return entries[i].sprite;
            }
            return null;
        }

        public Sprite GetWornAccessorySprite(string id) =>
            id == "acc_headband" ? Resources.Load<Sprite>("WornHeadband") : GetSprite(id);
    }
}
