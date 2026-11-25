using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StickFighter
{
    public sealed partial class SkillBindingsPanel
    {
        private RectTransform moveDetails;
        private RectTransform attackFill, defenseFill, stunFill;
        private TextMeshProUGUI attackValue, defenseValue, stunValue;
        private Button deleteMove;
        private GuardSettings moveGuardProfile;
        private float moveTargetMass;

        private void InitializeMoveDetails(TMP_FontAsset font, Sprite shape, GuardSettings guardProfile, float targetMass)
        {
            moveGuardProfile = guardProfile;
            moveTargetMass = targetMass;
            moveDetails = GameplayUi.Rect(body, "Move details", 0, 0, 588, 0);
            (attackFill, attackValue) = StatBar(font, "Attack", RowTop, GameplayUi.HealthRed);
            (defenseFill, defenseValue) = StatBar(font, "Defense", RowTop + RowStep, GameplayUi.Teal);
            (stunFill, stunValue) = StatBar(font, "Stun", RowTop + 2 * RowStep, GameplayUi.Yellow);
            deleteMove = GameplayUi.Button(moveDetails, "Delete move", "DELETE MOVE", 24, 0, 172, 46, font, Color.white, shape);
            deleteMove.GetComponentInChildren<TextMeshProUGUI>().color = new Color32(167, 31, 49, 255);
        }

        public void OpenMove(MoveDefinition move, Action edit, Action delete)
        {
            bool guard = move.kind == MoveKind.Guard;
            string context = guard ? "Body damage reduction" : "Base values on a clean hit";
            Begin(move.name, $"{move.kind} · {move.duration:0.00} s · {context}");
            moveDetails.gameObject.SetActive(true);

            var profile = AttackProfile.For(move.kind);
            float defense = guard ? 1f - moveGuardProfile.Multiplier(HurtRegion.Body) : 0f;
            float stun = CombatImpact.Evaluate(profile.Damage, profile.MaxImpulse, moveTargetMass).Duration;
            SetStat(attackFill, attackValue, profile.Damage / 30f, $"{profile.Damage} HP");
            SetStat(defenseFill, defenseValue, defense, $"{Mathf.RoundToInt(defense * 100)}%");
            SetStat(stunFill, stunValue, stun / .6f, $"{stun:0.00} s");

            Caption(cancel, "CLOSE");
            ActionButton("EDIT MOVE", () => { Close(); edit(); });
            deleteMove.onClick = new Button.ButtonClickedEvent();
            deleteMove.onClick.AddListener(() => { Close(); delete(); });
            SetPosition(deleteMove, 24, Fit(3));
            GameplayUi.EnsureMenuFocus(blocker.gameObject, cancel);
        }

        private (RectTransform fill, TextMeshProUGUI value) StatBar(TMP_FontAsset font, string label, float y, Color color)
        {
            var name = GameplayUi.Text(moveDetails, label + " label", label, 24, y, 130, 40, font, 24);
            name.alignment = TextAlignmentOptions.MidlineLeft;
            var track = GameplayUi.Panel(moveDetails, label + " bar", 160, y + 13, 304, 14, new Color32(197, 224, 230, 255));
            var fill = GameplayUi.Panel(track, "Fill", 0, 0, 0, 14, color);
            var value = GameplayUi.Text(moveDetails, label + " value", "", 476, y, 88, 40, font, 23);
            value.alignment = TextAlignmentOptions.MidlineRight;
            return (fill, value);
        }

        private static void SetStat(RectTransform fill, TextMeshProUGUI value, float fraction, string text)
        {
            fill.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
            value.text = text;
        }
    }
}
