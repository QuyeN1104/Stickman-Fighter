using System;
using UnityEngine;

namespace StickFighter
{
    public sealed partial class PrototypeFighter
    {
        internal float AttackCooldownProgress
        {
            get
            {
                if (profile == null) return 1f;
                float total = duration + profile.Recovery;
                return Mathf.Clamp01((attack != null ? elapsed : total - recovery) / total);
            }
        }

        public bool Attack(MoveDefinition move) => QueueAttack(move, false);

        public bool AttackAuthored(MoveDefinition move) => QueueAttack(move, true);

        private bool QueueAttack(MoveDefinition move, bool playKeyframes)
        {
            if (move != null && move.kind == MoveKind.Guard) return StartGuard(move, false);
            if (!ControlsEnabled || !Alive || controller.IsHitReacting || controller.IsDashing
                || recovery > 0f || MoveValidator.Validate(move) != null
                || controller.AttackRemaining > .18f || Stamina < AttackProfile.For(move.kind).StaminaCost) return false;
            if (IsGuarding) EndGuard();
            pending = MoveFactory.Clone(move);
            pendingAuthored = playKeyframes || !MoveFactory.IsUnmodifiedTemplate(move);
            // Read current keys/touch intent even when attack precedes this component's Update.
            controller.Drive(axis, jumpHeld, jumpPressed, PlayerInput);
            if (controller.RequestHostedAttack(pending.kind == MoveKind.Kick, AttackProfile.PlaybackDuration(pending, pendingAuthored)))
                return true;
            pending = null;
            pendingAuthored = false;
            return false;
        }

        private void BeginAttack(bool kick)
        {
            if (pending == null) return;
            var nextProfile = AttackProfile.For(pending.kind);
            if (Stamina < nextProfile.StaminaCost)
            {
                pending = null;
                pendingAuthored = false;
                controller.CancelHostedInput();
                return;
            }
            // Spend once when the buffered move actually starts, even if every strike misses.
            Stamina = Mathf.Max(0f, Stamina - nextProfile.StaminaCost);
            attack = pending; pending = null;
            authored = pendingAuthored;
            pendingAuthored = false;
            controller.SetHostedAuthoredAttack(authored);
            duration = AttackProfile.PlaybackDuration(attack, authored);
            profile = nextProfile;
            contacts.Reset(); elapsed = recovery = 0f; swingSent = false;
            // The first authored sample comes from keyframe zero, never the preceding native pose.
            previousStrikeCount = authored ? 0 : controller.GetHostedStrikePoints(kick, false, previousStrikePoints);
            previousStrikeElapsed = 0f;
            for (int i = 0; i < previousStrikeCount; i++)
                previousStrikePoses[i] = transform.InverseTransformPoint(previousStrikePoints[i]);
        }

        private void AdvanceAttack()
        {
            if (!authored) elapsed += Time.deltaTime;
            else if (previousStrikeCount > 0) elapsed = Mathf.Min(duration, elapsed + Time.deltaTime);
        }

        private void LateUpdate()
        {
            if (!Alive || Time.timeScale == 0 || (!ControlsEnabled && !(cinematic && IsPlayingAuthoredAttack))) return;
            if (guardMove != null)
            {
                float entry = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(guardElapsed / .08f));
                for (int i = 0; i < guardAngles.Length; i++)
                    guardAngles[i] = Mathf.LerpAngle(entryAngles[i], MoveEvaluator.Sample(guardMove, (JointId)i,
                        Mathf.Min(guardElapsed, guardMove.duration)), entry);
                controller.ApplyHostedPose(guardAngles, 1f);
            }
            if (attack != null && profile != null && authored)
            {
                for (int i = 0; i < angles.Length; i++) angles[i] = MoveEvaluator.SampleAttack(attack, (JointId)i, elapsed);
                controller.ApplyHostedPose(angles, 1f);
            }
            if (Exchange != null) { Exchange.Sample(this); return; }
            CollectContacts();
            FinishAttackFrame();
        }

        internal void CollectContacts()
        {
            if (attack == null) return;
            if (profile == null) { CancelInput(); return; }
            int count = controller.GetHostedStrikePoints(attack.kind == MoveKind.Kick, authored, strikePoints);
            if (ControlsEnabled && elapsed >= duration * profile.ActiveStart) EmitSwing(attack.kind, strikePoints[0]);
            ResolveHits(count);
        }

        internal void FinishAttackFrame()
        {
            if (attack == null) return;
            if (elapsed >= duration)
            {
                attack = null;
                recovery = profile.Recovery;
                controller.SetHostedAuthoredAttack(false);
                return;
            }
            if (!authored && attack.kind == MoveKind.Kick && Target != null)
                controller.ConstrainHostedKick(Target.capsule, Target.controller);
        }

        private void EmitSwing(MoveKind kind, Vector2 point)
        {
            if (swingSent) return;
            swingSent = true;
            Feedback?.Invoke(kind == MoveKind.Kick ? "kickswing" : "swing", point);
        }

        private void ResolveHits(int count)
        {
            float step = Mathf.Max(.0001f, elapsed - previousStrikeElapsed);
            bool hasPrevious = previousStrikeCount == count;
            for (int i = 0; i < count && attack != null; i++)
            {
                Vector2 point = strikePoints[i];
                Vector2 from = hasPrevious ? previousStrikePoints[i] : point;
                Vector2 localPoint = transform.InverseTransformPoint(point);
                float speed = hasPrevious ? (localPoint - previousStrikePoses[i]).magnitude / step : 0f;
                previousStrikePoses[i] = localPoint;
                ResolveHit(i, from, point, localPoint, speed);
            }
            if (attack == null) return;
            // Cache the same points used for hit detection, before the native kick correction.
            Array.Copy(strikePoints, previousStrikePoints, count);
            previousStrikeCount = count;
            previousStrikeElapsed = elapsed;
        }

        private void ResolveHit(int limb, Vector2 from, Vector2 point, Vector2 localPoint, float speed)
        {
            if (!ControlsEnabled || attack == null || profile == null || Target == null || Target == this
                || !Target.Alive || !Target.ControlsEnabled) return;
            Vector2 contact;
            HurtRegion region = HurtRegion.Body;
            bool touching = Target.controller.HasHurtRig
                ? Target.controller.TryBodyContact(from, point, controller.Proportions.Width * .5f, out contact, out region, out _)
                : controller.TryHostedContact(from, point, Target.capsule, .16f, out _, out contact);
            if (!Alive || !contacts.Resolve(Target.GetInstanceID(), limb, touching, localPoint, elapsed, speed, authored)) return;
            var victim = Target;
            bool protectedHit = victim.IsGuarding && region != HurtRegion.Head;
            int damage = GuardRules.Damage(profile.DamageAt(region, speed), victim.IsGuarding, region, victim.guardSettings);
            var hit = new CombatHit(this, victim,
                damage, profile.MaxImpulse * Mathf.Min(1.45f, damage / (float)profile.Damage),
                ImpactMotion.Direction(point - from, victim.Position - Position), contact, protectedHit, attack.kind == MoveKind.Kick);
            EmitSwing(attack.kind, contact);
            if (Exchange != null) Exchange.Enqueue(hit);
            else if (victim.ApplyHit(hit)) victim.PublishHit(hit, !victim.Alive);
        }
    }
}
