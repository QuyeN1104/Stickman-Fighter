using System;
using UnityEngine;

namespace StickFighter
{
    [Serializable]
    public sealed class ShopItemDefinition
    {
        public string id;
        public string category;
        public string name;
        public string typeTag;
        public int price;
        public string description;
        public Color color;
        public string pose;

        public ShopItemDefinition() { }

        public ShopItemDefinition(string id, string category, string name, string typeTag,
            int price, string description, Color color, string pose)
        {
            this.id = id;
            this.category = category;
            this.name = name;
            this.typeTag = typeTag;
            this.price = price;
            this.description = description;
            this.color = color;
            this.pose = pose;
        }
    }
}
