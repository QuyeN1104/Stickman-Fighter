using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StickFighter
{
    public sealed partial class OfflineGameController
    {
        private void EnsureDisplayCamera()
        {
            if (uiDisplayCamera != null) return;
            var canvas = GetComponent<Canvas>();
            int displayIndex = canvas != null ? canvas.targetDisplay : 0;
            foreach (var existing in Camera.allCameras)
            {
                if (existing == arenaCamera || existing.gameObject.scene != gameObject.scene
                    || existing.targetTexture != null || existing.targetDisplay != displayIndex
                    || arena != null && existing.transform.IsChildOf(arena)) continue;
                uiDisplayCamera = existing;
                return;
            }
            var display = new GameObject("UI Display Camera");
            display.transform.SetParent(transform, false);
            uiDisplayCamera = display.AddComponent<Camera>();
            // The arena renders to a texture and is disabled in menus. Keep the UI display alive separately.
            uiDisplayCamera.clearFlags = CameraClearFlags.SolidColor;
            uiDisplayCamera.backgroundColor = GameplayUi.Mist;
            uiDisplayCamera.cullingMask = 0;
            uiDisplayCamera.depth = -1000f;
            uiDisplayCamera.orthographic = true;
            uiDisplayCamera.allowHDR = false;
            uiDisplayCamera.allowMSAA = false;
            uiDisplayCamera.targetDisplay = displayIndex;
        }

        private void SetupArenaView(string id)
        {
            var root = views[id].transform;
            foreach (Transform child in root)
                if (child.name.StartsWith("Stickman ", StringComparison.Ordinal)) child.gameObject.SetActive(false);
            if (arenaTexture == null)
            {
                arenaCamera.clearFlags = CameraClearFlags.SolidColor;
                arenaCamera.backgroundColor = Color.clear;
                arenaTexture = new RenderTexture(1600, 432, 16, RenderTextureFormat.ARGB32) { name = "Offline Arena" };
                arenaCamera.targetTexture = arenaTexture;
            }
            var imageObject = new GameObject("Physical Arena", typeof(RectTransform), typeof(RawImage));
            var rect = imageObject.GetComponent<RectTransform>();
            rect.SetParent(root, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(0, -210);
            rect.sizeDelta = new Vector2(1600, 432);
            arenaViewport = rect;
            var image = imageObject.GetComponent<RawImage>();
            image.texture = arenaTexture;
            image.raycastTarget = false;
            var firstHud = id == "Training" ? Find(root, "Text YOU") : Find(root, "Text Quick jab  +  Front kick");
            rect.SetSiblingIndex(firstHud.GetSiblingIndex());
        }
    }
}
