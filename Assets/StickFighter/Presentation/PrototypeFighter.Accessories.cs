using System;
using UnityEngine;

namespace StickFighter
{
    public sealed partial class PrototypeFighter
    {
        public void EquipAccessory(string accessoryId, Sprite sprite)
        {
            if (string.IsNullOrEmpty(accessoryId) || sprite == null || rig == null) return;
            if (accessoryId == "acc_headband")
            {
                MountAccessory("Head", sprite, new Vector3(0f, 0.08f, 0f), 0.14f, 12);
            }
            else if (accessoryId == "acc_gloves")
            {
                MountAccessory("Left Elbow", sprite, new Vector3(0f, -0.22f, 0f), 0.11f, 12);
                MountAccessory("Right Elbow", sprite, new Vector3(0f, -0.22f, 0f), 0.11f, 12);
            }
            else if (accessoryId == "acc_belt")
            {
                MountAccessory("Torso", sprite, new Vector3(0f, -0.18f, 0f), 0.14f, 12);
            }
        }

        private void MountAccessory(string boneName, Sprite sprite, Vector3 localOffset, float scale, int sortingOrder)
        {
            Transform target = null;
            for (int i = 0; i < rig.Length; i++)
            {
                if (rig[i].name.Equals(boneName, StringComparison.OrdinalIgnoreCase))
                {
                    target = rig[i];
                    break;
                }
            }
            if (target == null) return;
            var existing = target.Find("Accessory_" + boneName);
            if (existing != null) Destroy(existing.gameObject);
            var obj = new GameObject("Accessory_" + boneName);
            obj.transform.SetParent(target, false);
            obj.transform.localPosition = localOffset;
            obj.transform.localScale = Vector3.one * scale;
            var sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
        }
    }
}
