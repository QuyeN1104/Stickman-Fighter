using System;
using UnityEngine;

namespace StickFighter
{
    [Serializable]
    public sealed class AchievementDefinition
    {
        public string id;
        public string category;
        public string title;
        public string description;
        public int target;
        public int reward;
        public string pose;
        public int current;
        public bool claimed;

        public bool IsCompleted => current >= target;
        public float Ratio => target > 0 ? Mathf.Clamp01((float)current / target) : 0f;
        public string progress => $"{current} / {target}";

        public AchievementDefinition() { }

        public AchievementDefinition(string id, string category, string title, string description,
            int target, int reward, string pose, int current = 0, bool claimed = false)
        {
            this.id = id;
            this.category = category;
            this.title = title;
            this.description = description;
            this.target = target;
            this.reward = reward;
            this.pose = pose;
            this.current = current;
            this.claimed = claimed;
        }
    }
}
