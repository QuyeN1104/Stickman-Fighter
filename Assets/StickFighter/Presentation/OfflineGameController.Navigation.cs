using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StickFighter
{
    public sealed partial class OfflineGameController
    {
        private void ConfigureNotice()
        {
            var noticePanel = (RectTransform)notice.transform.parent;
            noticePanel.anchorMin = noticePanel.anchorMax = new Vector2(.5f, 1f);
            noticePanel.pivot = new Vector2(.5f, 1f);
            noticePanel.anchoredPosition = new Vector2(0f, -18f);
            noticePanel.sizeDelta = new Vector2(680f, 52f);
            var noticeBg = noticePanel.GetComponent<Image>();
            if (noticeBg != null) { noticeBg.color = new Color(0.024f, 0.114f, 0.286f, 0.94f); noticeBg.raycastTarget = false; }
            notice.raycastTarget = false;
            notice.rectTransform.anchorMin = Vector2.zero; notice.rectTransform.anchorMax = Vector2.one;
            notice.rectTransform.offsetMin = new Vector2(20, 4); notice.rectTransform.offsetMax = new Vector2(-20, -4);
            notice.enableAutoSizing = true; notice.fontSizeMin = 16; notice.fontSizeMax = 21;
        }

        private void BindScreenRoutes()
        {
            foreach (var screen in screens)
            {
                foreach (var label in screen.GetComponentsInChildren<TextMeshProUGUI>(true)) label.richText = false;
                foreach (var button in screen.GetComponentsInChildren<Button>(true))
                {
                    button.onClick = new Button.ButtonClickedEvent();
                    var route = button.GetComponent<OfflineRoute>();
                    var reviewLink = button.GetComponent<UIReview.UiReviewLink>();
                    string destination = route != null ? route.Destination : reviewLink != null ? reviewLink.Destination : null;
                    if (destination != null)
                    {
                        string target = destination;
                        button.onClick.AddListener(() => Navigate(target));
                    }
                }
            }
        }

        private void BindDialogs()
        {
            BindAny("SaveDialog", SaveDraft, "Button SAVE", "Button PREVIEW SAVE");
            var previewErr = Find(views["SaveDialog"].transform, "Button Preview error state");
            if (previewErr != null) previewErr.gameObject.SetActive(false);
            BindAny("UnsavedDialog", () =>
            {
                if (pendingDraft != null)
                {
                    var next = pendingDraft;
                    pendingDraft = null;
                    OpenDraft(next);
                }
                else { LoadEditorMove(slotA); ReturnFromEditor(); }
            }, "Button DISCARD", "Button LEAVE PREVIEW");
            BindAny("UnsavedDialog", () => { pendingDraft = null; Show("SimpleEditor"); }, "Button KEEP EDITING");
            BindAny("Pause", Resume, "Button RESUME", "Button RESUME PREVIEW");
            BindAny("SaveError", () => Show("SimpleEditor"), "Button BACK");
            BindAny("SaveError", OpenSave, "Button RETRY", "Button RETRY PREVIEW");
            BindAny("Unavailable", () => Show(background), "Button BACK", "Button BACK TO MODES");
            foreach (string id in new[] { "Results", "Defeat" })
                BindAny(id, () => StartMatch(false), "Button REMATCH", "Button REMATCH PREVIEW");
        }

        private void BindAny(string id, UnityEngine.Events.UnityAction action, params string[] names)
        {
            if (!views.ContainsKey(id)) return;
            foreach (var name in names)
            {
                var found = Find(views[id].transform, name);
                if (found != null)
                {
                    var button = found.GetComponent<Button>();
                    if (button != null)
                    {
                        button.onClick = new Button.ButtonClickedEvent();
                        button.onClick.AddListener(action);
                    }
                    return;
                }
            }
        }

        private void BindSettings()
        {
            var root = views["Settings"].transform;
            Slider master = Find(root, "Slider Master volume").GetComponent<Slider>();
            Slider music = Find(root, "Slider Music").GetComponent<Slider>();
            Slider sfx = Find(root, "Slider Sound effects").GetComponent<Slider>();
            master.value = feedback.Master; music.value = feedback.Music; sfx.value = feedback.Sfx;
            master.onValueChanged.AddListener(value => feedback.Master = value);
            music.onValueChanged.AddListener(value => feedback.Music = value);
            sfx.onValueChanged.AddListener(value => feedback.Sfx = value);
            var mute = Find(root, "Toggle Mute all audio").GetComponent<Toggle>();
            var shake = Find(root, "Toggle Camera shake").GetComponent<Toggle>();
            var reduced = Find(root, "Toggle Reduced motion").GetComponent<Toggle>();
            mute.isOn = feedback.Muted; shake.isOn = feedback.Shake; reduced.isOn = feedback.ReducedMotion;
            mute.onValueChanged.AddListener(value => feedback.Muted = value);
            shake.onValueChanged.AddListener(value => feedback.Shake = value);
            reduced.onValueChanged.AddListener(value => feedback.ReducedMotion = value);
        }

        public void Navigate(string destination)
        {
            feedback.Cue(destination == "Back" ? "back" : "select");
            if (destination == "AdvancedEditor") destination = "Unavailable";
            if (destination == "ResetPreview") { ResetMatch(); return; }
            if (destination == "Training") { testMove = null; StartMatch(true); return; }
            if (destination == "Battle") { StartMatch(false); return; }
            if (destination == "Pause") { Pause(); return; }
            if (destination == "Settings")
            {
                beforeSettings = current;
                settingsBackground = background;
                if (matchActive) Pause();
                Show("Settings"); return;
            }
            if (destination == "Back")
            {
                if (current == "Home") return;
                if (current == LocalDuelScreen) { Show("FightModes"); return; }
                if (current == "Settings")
                {
                    background = settingsBackground;
                    Show(matchActive && paused && !ended ? "Pause" : beforeSettings);
                    return;
                }
                if (current == "Pause") { Resume(); return; }
                if (current == "Unavailable" || current == "Ready") { Show(background); return; }
                if (current == "SimpleEditor") { LeaveEditor(); return; }
                if (current == "SaveDialog" || current == "SaveError" || current == "UnsavedDialog")
                {
                    pendingDraft = null;
                    Show("SimpleEditor"); return;
                }
                if (matchActive)
                {
                    string next = IsDraftTraining ? "SimpleEditor" : training ? "Home" : "FightModes";
                    StopMatch();
                    testMove = null;
                    Show(next);
                    return;
                }
                Show(history.Count > 0 ? history.Pop() : "Home"); return;
            }
            if (destination == "Home" || destination == "FightModes" || destination == "Templates" || destination == "Library" || destination == "SimpleEditor" || destination == "Shop" || destination == "Achievements")
                StopMatch();
            if (destination == "Home") RefreshHomeWallet();
            if (destination == "Library") { RefreshLibrary(); RefreshCustomizeGear(); customizeGearController?.Refresh(); }
            if (destination == "Achievements") achievementsController?.Refresh();
            if (destination == "Shop") shopController?.Refresh();
            if (!views.ContainsKey(destination)) return;
            if (destination == "Home") history.Clear();
            else if (destination != "SimpleEditor" && destination != current && !IsOverlay(current) && !IsOverlay(destination))
                history.Push(current);
            Show(destination);
        }

        private void Show(string id)
        {
            if (!views.ContainsKey(id)) return;
            var events = EventSystem.current;
            if (id != current && events != null && (current == "Home" || current == "Shop" || current == "Achievements"))
                events.SetSelectedGameObject(null);
            bool overlay = IsOverlay(id);
            if (!overlay) background = id;
            current = id;
            foreach (var pair in views) pair.Value.SetActive(pair.Key == id || overlay && pair.Key == background);
            views[id].transform.SetAsLastSibling();
            notice.transform.parent.SetAsLastSibling();
            string firstButton = id == "Home" ? "Button SHOP"
                : id == "Shop" ? "Button SKINS"
                : id == "Achievements" ? "Button ACHIEVEMENTS" : null;
            if (firstButton != null)
            {
                var root = views[id];
                GameplayUi.EnableMenuButtons(root);
                GameplayUi.EnsureMenuFocus(root, Find(root.transform, firstButton)?.GetComponent<Button>());
            }
        }

        private static bool IsOverlay(string id) => id == "Pause" || id == "Results" || id == "Defeat"
            || id == LocalDuelResult || id == "SaveDialog" || id == "SaveError" || id == "UnsavedDialog" || id == "Unavailable" || id == "Ready";

        private void Notify(string message, bool error = false)
        {
            if (notice == null) return;
            notice.text = message;
            notice.transform.parent.gameObject.SetActive(true);
            notice.transform.parent.SetAsLastSibling();
            noticeUntil = Time.unscaledTime + (error ? 9f : 3f);
            if (error && feedback != null) feedback.Cue("error");
        }

        private void Bind(string id, string name, UnityEngine.Events.UnityAction action)
        {
            var button = Find(views[id].transform, name).GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent(); button.onClick.AddListener(action);
        }
        internal static Transform Find(Transform root, string name)
        {
            foreach (Transform child in root)
            {
                if (child.name == name) return child;
                var result = Find(child, name);
                if (result != null) return result;
            }
            return null;
        }

        private void Relabel()
        {
            var replacements = new Dictionary<string, string>
            {
                { "UI PREVIEW", "OFFLINE" },
                { "Try the match-screen preview", "Challenge a computer opponent" },
                { "PREVIEW MATCH", "VS COMPUTER" }, { "START PREVIEW", "START FIGHT" },
                { "RESUME PREVIEW", "RESUME" }, { "REMATCH PREVIEW", "REMATCH" },
                { "MOCK ROUND", "ELAPSED" }, { "UI PREVIEW · NO MATCH LOGIC", "VS COMPUTER" },
                { "Stationary preview · controls show pressed states only", "Move · Jump · Try your equipped moves" },
                { "Static match layout · timer, health and fighters are sample data", "Keyboard A/D, Space, J/K/L/I, SHIFT" },
                { "Example matchup · no countdown or battle is running", "Use A-C to attack / hold D to guard" },
                { "UI preview · no simulation is running", "Paused — resume when you are ready" },
                { "Sample result · no match has been played", "Edit your move or spar again" },
                { "EXAMPLE RESULT", "MATCH COMPLETE" }, { "PREVIEW SAVE", "SAVE MOVE" },
                { "LEAVE PREVIEW", "DISCARD CHANGES" }, { "RETRY PREVIEW", "TRY AGAIN" },
                { "Name field and save are a visual preview.\nNo move data will be written.", "Stored locally on this device.\nA previous version is kept as backup." },
                { "This is a sample unsaved-changes state.\nNo real draft will be saved or discarded.", "Your draft has unsaved changes.\nLeave and discard these changes?" },
                { "UI only · no audio is playing\nValues are not saved.", "Preferences save automatically.\nReduced motion limits accents and shake." },
                { "Sliders and toggles preview visual states only.", "Music, effects and comfort preferences are stored locally." },
                { "PREVIEW SETTINGS", "DEVICE SETTINGS" },
                { "PREVIEW ERROR", "SAVE ERROR" }, { "SAMPLE ERROR STATE", "DRAFT PRESERVED" },
                { "An example of a recoverable error.", "Your draft is still available." },
                { "Example: storage is unavailable.\nKeep editing or return to the save dialog.\nNo save was attempted in this preview.", "Your move could not be saved.\nSee the error message above.\nRename to save a new copy if needed." },
                { "Local 1v1 and Online are future modes.\nThis review shows their place in the UI;\nno battle or connection will start.", "Advanced editing and Online\nare planned for a later version." },
                { "BACK TO MODES", "BACK" },
                { "Two ways to create", "Start with a template" },
                { "Simple starts with a template. Advanced starts with you.", "Simple editing is available. Advanced editing is planned for later." }
            };
            foreach (var screen in screens)
                foreach (var label in screen.GetComponentsInChildren<TextMeshProUGUI>(true))
                    if (replacements.TryGetValue(label.text, out var value)) label.text = value;
            var defeatPreviewBtn = Find(views["Battle"].transform, "Button Preview defeat");
            if (defeatPreviewBtn != null) defeatPreviewBtn.gameObject.SetActive(false);
        }
    }
}
