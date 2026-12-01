using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StickFighter
{
    public sealed partial class OfflineGameController
    {
        private const float ArenaWorldHeight = 8.125f;
        private const float FloorLineFromTop = 642f / 900f;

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
                arenaTexture = new RenderTexture(1600, 900, 16, RenderTextureFormat.ARGB32) { name = "Offline Arena" };
                arenaCamera.targetTexture = arenaTexture;
                arenaCamera.aspect = 1600f / 900f;
                arenaCamera.orthographicSize = ArenaWorldHeight * .5f;
                var ground = arena.Find("Ground").GetComponent<BoxCollider2D>();
                var groundTop = ground.transform.TransformPoint(ground.offset + Vector2.up * (ground.size.y * .5f)).y;
                var cameraPosition = arenaCamera.transform.position;
                cameraPosition.y = groundTop + ArenaWorldHeight * (FloorLineFromTop - .5f);
                arenaCamera.transform.position = cameraPosition;
                // Gym artwork supplies the floor and walls. Their colliders still bound the fight.
                arenaCamera.cullingMask &= ~(1 << ground.gameObject.layer);
            }
            var imageObject = new GameObject("Physical Arena", typeof(RectTransform), typeof(RawImage));
            var rect = imageObject.GetComponent<RectTransform>();
            rect.SetParent(root, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            arenaViewport = rect;
            var image = imageObject.GetComponent<RawImage>();
            image.texture = arenaTexture;
            image.raycastTarget = false;
            var firstHud = id == "Training" ? Find(root, "Text YOU") : Find(root, "Text Quick jab  +  Front kick");
            rect.SetSiblingIndex(firstHud.GetSiblingIndex());
        }
    }
}
