using System;
using TMPro;
using UnityEngine.UI;
using UnityEngine;

namespace StickFighter
{
    public sealed partial class OfflineGameController
    {
        private void InitializeMoveDialogs()
        {
            var bindingTemplate = Find(views["Battle"].transform, "Button A  /  JAB").GetComponentInChildren<TextMeshProUGUI>();
            bindingPanel = gameObject.AddComponent<SkillBindingsPanel>();
            var modalRoot = views["Battle"].transform.parent;
            bindingPanel.Initialize(modalRoot, bindingTemplate.font,
                Find(views["Battle"].transform, "Button A  /  JAB").GetComponent<Image>().sprite,
                index => gestureMoves[index].name, direction => guardLoadouts[direction].name, SaveBinding);
            savePanel = gameObject.AddComponent<MoveSavePanel>();
            savePanel.Initialize(modalRoot, views["SaveDialog"].GetComponentInChildren<TMP_InputField>(true),
                Find(views["Battle"].transform, "Button A  /  JAB").GetComponent<Image>().sprite, SaveDraft);
            managementPanel = gameObject.AddComponent<MoveManagementPanel>();
            managementPanel.Initialize(modalRoot, views["SaveDialog"].GetComponentInChildren<TMP_InputField>(true),
                Find(views["Battle"].transform, "Button A  /  JAB").GetComponent<Image>().sprite, ApplyMoveAction);
            var loadoutPanel = views["Library"].transform.Find("TrainingLoadout");
            foreach (string oldSlot in new[] { "SlotA", "SlotB", "Text A  ·  Quick jab", "Text B  ·  Front kick" })
                loadoutPanel.Find(oldSlot).gameObject.SetActive(false);
            var bindingButton = GameplayUi.Button(loadoutPanel, "Button GESTURE BINDINGS",
                "SET A-C / D GUARD", 264, 20, 724, 70, bindingTemplate.font, GameplayUi.Yellow);
            bindingButton.onClick.AddListener(OpenBindings);
        }

        private void InitializeMoveViews()
        {
            editor = gameObject.AddComponent<MoveEditorController>();
            proportions = prototypePrefab.GetComponent<StickmanController>().Proportions.Copy();
            proportions.Validate();
            editor.SetProportions(proportions);
            var guardProfile = prototypePrefab.GetComponent<PrototypeFighter>().GuardProfileSettings;
            editor.SetGuardSettings(guardProfile);
            editor.Initialize(views["SimpleEditor"].transform);
            LoadEditorMove(slotA);
            editor.TestRequested += TestDraft;
            editor.SaveRequested += OpenSave;
            editor.BackRequested += LeaveEditor;
            editor.Feedback += cue => feedback.Cue(cue);
            libraryView = gameObject.AddComponent<MoveLibraryController>();
            libraryView.SetProportions(proportions);
            libraryView.SetGuardSettings(guardProfile);
            libraryView.Initialize(views["Library"].transform);
            libraryView.EditRequested += NewDraft;
            libraryView.AssignRequested += move => OpenMoveAction(MoveManagementAction.Assign, move);
            libraryView.CopyRequested += move => OpenMoveAction(MoveManagementAction.Copy, move);
            libraryView.DeleteRequested += move => OpenMoveAction(MoveManagementAction.Delete, move);
            libraryView.Feedback += cue => feedback.Cue(cue);
        }

        private void ReloadLibrary()
        {
            library.Clear(); library.AddRange(store.LoadAll(out var warning));
            if (warning != null) Notify(warning, true);
            bindingIds = store.LoadGestureBindings(out warning, out guardIds);
            if (warning != null) Notify(warning, true);
            for (int i = 0; i < gestureMoves.Length; i++)
            {
                if (store.TryResolveBinding(bindingIds[i], out var move, out _)) gestureMoves[i] = move;
                else { bindingIds[i] = SkillLoadout.DefaultId(i); gestureMoves[i] = SkillLoadout.Builtin(bindingIds[i]); }
            }
            for (int i = 0; i < guardLoadouts.Length; i++)
            {
                if (store.TryResolveBinding(guardIds[i], out var guard, out _) && guard.kind == MoveKind.Guard) guardLoadouts[i] = guard;
                else { guardIds[i] = SkillLoadout.DefaultGuardId(i); guardLoadouts[i] = SkillLoadout.Builtin(guardIds[i]); }
            }
            slotA = gestureMoves[0]; slotB = gestureMoves[5];
            foreach (var controls in combatControls) controls.Refresh();
        }

        private void BindTemplates()
        {
            var screen = views["Templates"];
            var source = Find(views["Battle"].transform, "Button A  /  JAB").GetComponent<Button>();
            var creation = screen.AddComponent<MoveCreationView>();
            creation.Initialize(screen.transform, source.GetComponentInChildren<TextMeshProUGUI>(true).font,
                source.GetComponent<Image>().sprite, proportions,
                kind => NewDraft(MoveFactory.CreateDefault(kind)), () => Navigate("Back"));
        }

        private void NewDraft(MoveDefinition move)
        {
            if (editor.IsDirty)
            {
                pendingDraft = move;
                Show("UnsavedDialog");
                return;
            }
            OpenDraft(move);
        }

        private void OpenDraft(MoveDefinition move)
        {
            try
            {
                LoadEditorMove(move);
                testMove = null;
                Navigate("SimpleEditor");
            }
            catch (ArgumentException exception) { Notify(exception.Message, true); }
            catch (InvalidOperationException exception) { Notify(exception.Message, true); }
        }

        private void LoadEditorMove(MoveDefinition move)
        {
            editor.Open(move);
            editorSavedVersion = store.TryLoad(move.id, out _, out _) ? MoveFactory.Clone(move) : null;
        }

        private void OpenSave()
        {
            if (!TrySnapshot(out var move)) return;
            Show("SimpleEditor");
            savePanel.Open(move, editorSavedVersion != null);
        }

        private bool TrySnapshot(out MoveDefinition move)
        {
            try { move = editor.Snapshot(); return true; }
            catch (InvalidOperationException exception) { Notify(exception.Message, true); }
            catch (ArgumentException exception) { Notify(exception.Message, true); }
            move = null; return false;
        }

        private void SaveDraft()
        {
            if (!TrySnapshot(out var move)) return;
            move.name = savePanel.IsOpen ? savePanel.MoveName : views["SaveDialog"].GetComponentInChildren<TMP_InputField>(true).text.Trim();
            var selection = savePanel.IsOpen ? savePanel.Selection : new bool[SkillLoadout.TotalCount];
            if (!SkillLoadout.ApplySelection(move.id, move.kind, selection, bindingIds, guardIds, out var nextSkills, out var nextGuards))
            { savePanel.Error("Choose Guard moves only for guard directions."); return; }
            if (move.kind != MoveKind.Guard && Array.Exists(nextGuards, id => id == move.id))
            { savePanel.Error("This move is assigned to D. Reassign those guard slots before changing its type."); return; }
            string error;
            bool saved = editorSavedVersion == null ? store.Create(move, out error) : store.Update(editorSavedVersion, move, out error);
            if (!saved)
            {
                if (savePanel.IsOpen) savePanel.Error(error);
                else { Show("SaveError"); Notify(error, true); }
                return;
            }
            editor.Open(move);
            editorSavedVersion = MoveFactory.Clone(move);
            bool hasSelection = Array.Exists(selection, value => value);
            bool assigned = !hasSelection || store.SaveGestureBindings(nextSkills, nextGuards, out error);
            ReloadLibrary(); RefreshLibrary(move.id); RefreshCombatLabels();
            achievementManager?.OnMoveSaved(library.Count);
            if (!assigned) { savePanel.Error("Move saved; controls unchanged. " + error); return; }
            savePanel.Close(); feedback.Cue("save");
            Show("Library");
            Notify("Saved " + move.name + (hasSelection ? " and selected combinations." : "."));
        }

        private void LeaveEditor()
        {
            pendingDraft = null;
            if (editor.IsDirty) Show("UnsavedDialog");
            else Navigate("Templates");
        }

        private void TestDraft()
        {
            if (!TrySnapshot(out testMove)) return;
            StartMatch(true);
        }

        private void OpenMoveAction(MoveManagementAction action, MoveDefinition move)
        {
            ReloadLibrary(); RefreshLibrary(move.id);
            if (!store.TryLoad(move.id, out var current, out var error)
                || JsonUtility.ToJson(current) != JsonUtility.ToJson(move))
            { Notify(error ?? "This move changed. Select it again.", true); return; }
            managementSkills = (string[])bindingIds.Clone();
            managementGuards = (string[])guardIds.Clone();
            managementPanel.Open(action, current, library, managementSkills, managementGuards);
        }

        private bool ApplyMoveAction(MoveManagementAction action, MoveDefinition move, string name, bool[] selection)
        {
            string error; string focus = move.id; bool success;
            if (action == MoveManagementAction.Assign)
                success = store.Assign(move, selection, managementSkills, managementGuards, out error);
            else if (action == MoveManagementAction.Copy)
            {
                success = store.Copy(move, name, out var copy, out error);
                if (success) focus = copy.id;
            }
            else if (action == MoveManagementAction.Delete)
            {
                success = store.Delete(move, out error, managementSkills, managementGuards);
                focus = null;
                if (success && testMove != null && testMove.id == move.id) testMove = null;
            }
            else { managementPanel.Error("Unknown move action."); return false; }
            if (!success) { managementPanel.Error(error); return false; }
            ReloadLibrary(); RefreshLibrary(focus); RefreshCombatLabels();
            if (player != null) player.SetGuardHeld(false);
            feedback.Cue(action == MoveManagementAction.Assign ? "equip" : "save");
            Notify(error ?? (action == MoveManagementAction.Assign ? "Assignments updated."
                : action == MoveManagementAction.Copy ? "Independent copy created; controls unchanged."
                : "Move deleted; its controls returned to their defaults."));
            return true;
        }

        private void OpenBindings()
        {
            if (matchActive && !ended) Pause();
            bindingPanel.Open(library);
        }

        private bool SaveBinding(int index, string id)
        {
            var next = (string[])bindingIds.Clone();
            var guards = (string[])guardIds.Clone();
            if (index >= SkillLoadout.Count && index < SkillLoadout.TotalCount) guards[index - SkillLoadout.Count] = id;
            else if (index >= 0 && index < SkillLoadout.Count) next[index] = id;
            else return false;
            if (!store.SaveGestureBindings(next, guards, out var error)) { Notify(error, true); return false; }
            ReloadLibrary(); RefreshLibrary();
            if (player != null) player.SetGuardHeld(false);
            RefreshCombatLabels();
            return true;
        }

        private void RefreshLibrary(string focusId = null)
        {
            libraryView.Refresh(library, bindingIds, guardIds, focusId);
        }
    }
}
