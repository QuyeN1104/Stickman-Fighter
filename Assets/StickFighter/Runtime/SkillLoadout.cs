using System;

namespace StickFighter
{
    public enum SkillGesture { Tap, Up, Right, Down, Left }

    public static class SkillLoadout
    {
        // Keep the original twenty stored skill slots so older loadouts remain readable.
        public const int Buttons = 4, Gestures = 5, Count = Buttons * Gestures;
        public const int AttackButtons = 3, AttackCount = AttackButtons * Gestures;
        public const string Punch = "builtin:punch", Kick = "builtin:kick", Guard = "builtin:guard";
        public const string GuardUp = "builtin:guard-up", GuardRight = "builtin:guard-right", GuardDown = "builtin:guard-down", GuardLeft = "builtin:guard-left";
        public const int GuardCount = 5, TotalCount = Count + GuardCount;
        public static bool IsBuiltin(string id) => id == Punch || id == Kick || id == Guard
            || id == GuardUp || id == GuardRight || id == GuardDown || id == GuardLeft;
        public static bool ValidId(string id) => IsBuiltin(id) || MoveValidator.IsValidId(id);
        public static int Index(int button, SkillGesture gesture)
        {
            if (button < 0 || button >= Buttons || !Enum.IsDefined(typeof(SkillGesture), gesture))
                throw new ArgumentOutOfRangeException(nameof(button));
            return button * Gestures + (int)gesture;
        }
        public static string DefaultId(int index) => index / Gestures == 1 ? Kick : index / Gestures == 3 ? Guard : Punch;
        public static string DefaultGuardId(int direction)
        {
            switch (direction)
            {
                case 0: return Guard; case 1: return GuardUp; case 2: return GuardRight;
                case 3: return GuardDown; case 4: return GuardLeft;
                default: throw new ArgumentOutOfRangeException(nameof(direction));
            }
        }
        public static MoveDefinition Builtin(string id)
        {
            for (int i = 0; i < GuardCount; i++) if (id == DefaultGuardId(i)) return MoveFactory.Guard((SkillGesture)i);
            return id == Kick ? MoveFactory.Kick() : MoveFactory.Punch();
        }
        public static string GuardLabel(SkillGesture gesture) => gesture == SkillGesture.Tap ? "CENTER / HOLD" : gesture.ToString().ToUpperInvariant();

        public static bool ApplySelection(string moveId, MoveKind kind, bool[] selected, string[] skills, string[] guards,
            out string[] nextSkills, out string[] nextGuards)
        {
            nextSkills = skills == null ? null : (string[])skills.Clone();
            nextGuards = guards == null ? null : (string[])guards.Clone();
            if (!MoveValidator.IsValidId(moveId) || selected == null || selected.Length != TotalCount
                || skills == null || skills.Length != Count || guards == null || guards.Length != GuardCount) return false;
            for (int i = 0; i < GuardCount; i++) if (selected[Count + i] && kind != MoveKind.Guard) return false;
            for (int i = 0; i < Count; i++) if (selected[i]) nextSkills[i] = moveId;
            for (int i = 0; i < GuardCount; i++) if (selected[Count + i]) nextGuards[i] = moveId;
            return true;
        }

        public static bool[] SelectionFor(string moveId, string[] skills, string[] guards)
        {
            var selected = new bool[TotalCount];
            if (skills == null || skills.Length != Count || guards == null || guards.Length != GuardCount) return selected;
            for (int i = 0; i < AttackCount; i++) selected[i] = skills[i] == moveId;
            for (int i = 0; i < GuardCount; i++) selected[Count + i] = guards[i] == moveId;
            return selected;
        }

        public static bool ApplyAssignment(string moveId, MoveKind kind, bool[] selected, string[] skills, string[] guards,
            out string[] nextSkills, out string[] nextGuards)
        {
            if (!ApplySelection(moveId, kind, selected, skills, guards, out nextSkills, out nextGuards)) return false;
            // The five legacy D attack entries remain stored, but cannot be edited through the new four-button UI.
            for (int i = AttackCount; i < Count; i++) if (selected[i]) return false;
            for (int i = 0; i < AttackCount; i++)
                if (!selected[i] && skills[i] == moveId) nextSkills[i] = DefaultId(i);
            for (int i = 0; i < GuardCount; i++)
                if (!selected[Count + i] && guards[i] == moveId) nextGuards[i] = DefaultGuardId(i);
            return true;
        }

        public static string[] AssignedLabels(string moveId, string[] skills, string[] guards)
        {
            var labels = new System.Collections.Generic.List<string>();
            if (skills == null || skills.Length != Count || guards == null || guards.Length != GuardCount) return labels.ToArray();
            for (int i = 0; i < AttackCount; i++)
                if (skills[i] == moveId) labels.Add((char)('A' + i / Gestures) + " / " + ((SkillGesture)(i % Gestures)).ToString().ToUpperInvariant());
            for (int i = 0; i < GuardCount; i++)
                if (guards[i] == moveId) labels.Add("D / " + GuardLabel((SkillGesture)i));
            return labels.ToArray();
        }
    }

    public static class GestureClassifier
    {
        public const float HoldSeconds = .18f, DeadZone = 32f;
        public const float GuardDeadZone = 12f, GuardReturnZone = 8f, GuardDragRadius = 24f;
        public static bool Resolve(float x, float y, float seconds, out SkillGesture gesture)
        {
            gesture = SkillGesture.Tap;
            if (!Finite(x) || !Finite(y) || !Finite(seconds) || seconds < 0) return false;
            if ((double)x * x + (double)y * y <= DeadZone * DeadZone) return true;
            if (seconds < HoldSeconds) return false;
            gesture = Math.Abs(x) > Math.Abs(y) ? x > 0 ? SkillGesture.Right : SkillGesture.Left
                : y > 0 ? SkillGesture.Up : SkillGesture.Down;
            return true;
        }
        public static SkillGesture GuardDirection(float x, float y) => GuardDirection(x, y, SkillGesture.Tap);

        public static SkillGesture GuardDirection(float x, float y, SkillGesture previous)
        {
            if (!Finite(x) || !Finite(y)) return previous;
            if ((double)x * x + (double)y * y <= GuardDeadZone * GuardDeadZone) return SkillGesture.Tap;
            float horizontal = Math.Abs(x), vertical = Math.Abs(y);
            // Keep a small angular margin around diagonals to avoid repeated stamina charges from jitter.
            if ((previous == SkillGesture.Left || previous == SkillGesture.Right) && vertical <= horizontal * 1.1f)
                return x > 0 ? SkillGesture.Right : SkillGesture.Left;
            if ((previous == SkillGesture.Up || previous == SkillGesture.Down) && horizontal <= vertical * 1.1f)
                return y > 0 ? SkillGesture.Up : SkillGesture.Down;
            return horizontal > vertical ? x > 0 ? SkillGesture.Right : SkillGesture.Left
                : y > 0 ? SkillGesture.Up : SkillGesture.Down;
        }
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
    /// <summary>Continuous guard steering with a bounded drag origin, independent of frame rate and time scale.</summary>
    public sealed class GuardDragState
    {
        private double centerX, centerY, anchorX, anchorY;
        public bool Active { get; private set; }
        public SkillGesture Selected { get; private set; }

        public bool Begin(float x, float y)
        {
            if (!Finite(x) || !Finite(y)) return false;
            centerX = anchorX = x; centerY = anchorY = y;
            Active = true; Selected = SkillGesture.Tap;
            return true;
        }

        public bool Move(float x, float y, out SkillGesture choice)
        {
            choice = Selected;
            if (!Active || !Finite(x) || !Finite(y)) return false;
            double centerDx = x - centerX, centerDy = y - centerY;
            SkillGesture next;
            if (centerDx * centerDx + centerDy * centerDy <= GestureClassifier.GuardReturnZone * GestureClassifier.GuardReturnZone)
            {
                anchorX = centerX; anchorY = centerY; next = SkillGesture.Tap;
            }
            else
            {
                double dx = x - anchorX, dy = y - anchorY;
                double distance = Math.Sqrt(dx * dx + dy * dy);
                if (distance > GestureClassifier.GuardDragRadius)
                {
                    double scale = GestureClassifier.GuardDragRadius / distance;
                    dx *= scale; dy *= scale;
                    // Let the origin follow long drags, so reversing or turning never needs a large circle.
                    anchorX = x - dx; anchorY = y - dy;
                }
                next = GestureClassifier.GuardDirection((float)dx, (float)dy, Selected);
                if (next == SkillGesture.Tap && Selected != SkillGesture.Tap) next = Selected;
            }
            if (next == Selected) return false;
            Selected = choice = next;
            return true;
        }

        public void End() { Active = false; Selected = SkillGesture.Tap; }
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }

}
