using System.Collections.Generic;
using UnityEngine;

namespace StickCombat
{
    public sealed class CombatFighter : MonoBehaviour
    {
        public CombatLab lab;
        public CombatTuning tuning;
        public CombatBodyPart[] parts;
        public CombatSkill[] skills;
        public int initialFacing = 1;
        public FighterState State { get; private set; }
        public float Health { get; private set; } = 100;
        public float Stamina { get; private set; } = 100;
        public int Facing { get; private set; }
        public float Move { get; set; }
        public bool Crouch { get; set; }
        public bool Grounded { get; private set; }
        public bool HasLegSupport { get { return supportGrace > 0 && jumpLock <= 0; } }
        public float StanceHeight { get; private set; } = 1;
        public float SkillTime { get; private set; }
        public CombatSkill CurrentSkill { get; private set; }
        public int Instance { get; private set; }
        public float LastReaction { get; private set; }
        public string LastOutcome { get; private set; } = "READY";
        public float TotalEffort { get; private set; }
        public bool GuardActive { get { return CurrentSkill != null && CurrentSkill.kind == SkillKind.Guard && SkillTime >= CurrentSkill.activeStart && State == FighterState.UsingSkill; } }
        public bool DamageActive { get { return CurrentSkill != null && CurrentSkill.kind != SkillKind.Guard && CombatRules.Active(SkillTime + Time.fixedDeltaTime * 0.5f, CurrentSkill.activeStart, CurrentSkill.activeEnd) && State == FighterState.UsingSkill; } }
        public Rigidbody2D Root { get { return parts[2].body; } }
        public Vector2 Position { get { return Root.position; } }
        public readonly HashSet<int> hitDefenders = new HashSet<int>();
        private readonly float[] targets = new float[13];
        private readonly float[] drivenTargets = new float[13];
        private readonly bool[] combatOwned = new bool[13];
        private static readonly int[] PoseOrder = { 2, 1, 0, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12 };
        private float stateTime;
        private float fatigueTime;
        private float imbalanceTime;
        private float jumpLock;
        public CombatBalance BalanceState { get; } = new CombatBalance();
        public CombatLocomotion Locomotion { get; } = new CombatLocomotion();
        private float stunDuration;
        private float bufferExpiry;
        private SkillKind? pending;
        private bool jumpPending;
        private float jumpExpiry;
        private int groundTicks;
        private float idleAnchor;
        private bool wasMoving;
        private float recoilTime;
        private float supportGrace;
        private bool crouchPose;
        private bool heightTransition;

        public void ResetFighter()
        {
            Facing = initialFacing;
            Health = Stamina = 100;
            TotalEffort = 0;
            State = FighterState.Normal;
            CurrentSkill = null;
            SkillTime = stateTime = fatigueTime = imbalanceTime = jumpLock = 0;
            pending = null;
            jumpPending = false;
            Crouch = false;
            Move = 0;
            Grounded = false;
            groundTicks = 0;
            idleAnchor = transform.position.x;
            wasMoving = false;
            recoilTime = supportGrace = 0;
            crouchPose = heightTransition = false;
            StanceHeight = 1;
            System.Array.Clear(drivenTargets, 0, drivenTargets.Length);
            hitDefenders.Clear();
            System.Array.Clear(combatOwned, 0, combatOwned.Length);
            Instance++;
            LastOutcome = "READY";
            foreach (var part in parts) part.body.simulated = false;
            foreach (var part in parts)
            {
                // SyncTransforms must see the same reset pose as the interpolated physics body.
                part.transform.SetPositionAndRotation((Vector2)transform.position + part.spawnLocal, Quaternion.Euler(0, 0, part.spawnAngle));
                part.body.position = (Vector2)transform.position + part.spawnLocal;
                part.body.rotation = part.spawnAngle;
                part.body.linearVelocity = Vector2.zero;
                part.body.angularVelocity = 0;
                part.hitFlash = 0;
                part.grounded = false;
                if (part.joint != null) part.joint.useMotor = true;
                part.Sample();
            }
            foreach (var part in parts) part.body.simulated = true;
            BalanceState.Reset();
            UpdateKneeLimits(0, true);
            Locomotion.Reset(this);
        }

        public void RequestSkill(SkillKind kind)
        {
            if (State == FighterState.KO || State == FighterState.Downed || State == FighterState.GettingUp || State == FighterState.Staggered) return;
            if (kind == SkillKind.Guard && CurrentSkill != null && CurrentSkill.kind == SkillKind.Guard) { StopSkill(); return; }
            if (Stamina <= 0) return;
            pending = kind;
            bufferExpiry = lab.SimulationTime + 0.10f;
        }
        public void RequestJump() { jumpPending = true; jumpExpiry = lab.SimulationTime + 0.08f; }
        public void ClearInput() { Move = 0; Crouch = false; pending = null; jumpPending = false; }

        public void PhysicsTick(float dt)
        {
            BalanceState.Sense(this);
            bool footContact = BalanceState.Supported;
            groundTicks = footContact ? groundTicks + 1 : 0;
            Grounded = groundTicks >= 2 && jumpLock <= 0;
            supportGrace = footContact ? 0.08f : Mathf.Max(0, supportGrace - dt);
            stateTime += dt;
            fatigueTime += dt;
            jumpLock = Mathf.Max(0, jumpLock - dt);
            recoilTime = Mathf.Max(0, recoilTime - dt);
            for (int i = 0; i < parts.Length; i++)
            {
                if (combatOwned[i] && parts[i].joint != null)
                {
                    float effort = CombatRules.Effort(parts[i].joint.GetMotorTorque(dt), parts[i].joint.jointSpeed, dt, tuning);
                    Stamina = Mathf.Max(0, Stamina - effort);
                    TotalEffort += effort;
                }
                combatOwned[i] = false;
            }
            if (State == FighterState.KO) { DisableMotors(); SampleBodies(); return; }
            if (CurrentSkill != null)
            {
                SkillTime += dt;
                fatigueTime = 0;
                if (Stamina <= 0) { StopSkill(); LastOutcome = "EXHAUSTED"; }
                else if (CurrentSkill.kind != SkillKind.Guard && SkillTime >= CurrentSkill.duration) StopSkill();
            }
            if (State == FighterState.Staggered && stateTime >= stunDuration) State = FighterState.Normal;
            bool floorContact = false;
            foreach (var part in parts) floorContact |= part.grounded;
            if (State == FighterState.Downed)
            {
                DisableMotors();
                if (stateTime >= 1 && floorContact) { State = FighterState.GettingUp; stateTime = 0; }
                else { SampleBodies(); return; }
            }
            float torsoLean = Mathf.Abs(Mathf.DeltaAngle(0, parts[1].body.rotation));
            if (State == FighterState.GettingUp && stateTime > 0.6f && Grounded && torsoLean < 25 && Root.position.y > 0.75f)
            { State = FighterState.Normal; stateTime = 0; imbalanceTime = 0; }
            if (State != FighterState.GettingUp)
            {
                bool unstable = torsoLean > tuning.knockdownAngle || (Root.position.y < 0.48f && floorContact);
                imbalanceTime = unstable ? imbalanceTime + dt : Mathf.Max(0, imbalanceTime - dt * 2);
                if (imbalanceTime >= tuning.knockdownDelay)
                { StopSkill(); State = FighterState.Downed; stateTime = 0; ClearInput(); DisableMotors(); SampleBodies(); return; }
            }
            if (State == FighterState.Normal && Grounded && lab.Other(this) != null)
            {
                float dx = lab.Other(this).Position.x - Position.x;
                if (Mathf.Abs(dx) > 0.25f) Facing = dx > 0 ? 1 : -1;
            }
            UpdateKneeLimits(dt, false);
            ConsumePending();
            bool canMove = State == FighterState.Normal || State == FighterState.UsingSkill;
            if (jumpPending && Grounded && canMove && (CurrentSkill == null || CurrentSkill.kind == SkillKind.Guard) && Stamina >= 8)
            {
                StopSkill();
                foreach (var part in parts) part.body.AddForce(Vector2.up * part.body.mass * 3.8f, ForceMode2D.Impulse);
                Stamina -= 8;
                fatigueTime = 0;
                Grounded = false;
                jumpLock = 0.16f;
                jumpPending = false;
            }
            if (lab.SimulationTime >= jumpExpiry) jumpPending = false;
            float movement = CurrentSkill == null ? 1 : CurrentSkill.movement;
            if (CurrentSkill != null && (CurrentSkill.kind == SkillKind.Heavy || CurrentSkill.kind == SkillKind.LowKick) && DamageActive) movement = 0;
            float speed = canMove ? Move * tuning.moveSpeed * movement * (Crouch ? 0.4f : 1) : 0;
            bool moving = Mathf.Abs(Move) > 0.05f;
            if (moving || wasMoving || recoilTime > 0) idleAnchor = Root.position.x;
            wasMoving = moving;
            if (!moving && canMove && Grounded && recoilTime <= 0) speed = Mathf.Clamp((idleAnchor - Root.position.x) * 5, -1, 1);
            if (canMove) Root.AddForce(Vector2.right * Mathf.Clamp((speed - Root.linearVelocity.x) * 180, -tuning.moveForce, tuning.moveForce) * (Grounded ? 1 : 0.25f));
            bool recovering = State == FighterState.GettingUp;
            float assist = State == FighterState.Staggered ? 0.55f : 1;
            float legAssist = State == FighterState.Staggered ? 0.85f : 1;
            crouchPose = Crouch && (Grounded || crouchPose) && jumpLock <= 0 && State == FighterState.Normal;
            bool crouching = crouchPose;
            float stanceHeight = crouching ? 0.72f : Mathf.Abs(speed) > 0.1f ? 0.90f : 1;
            StanceHeight = Mathf.MoveTowards(StanceHeight, stanceHeight, 0.8f * dt);
            // Let the height controller change leg length instead of fighting a stiff current-height IK pose.
            if (crouching) heightTransition = true;
            else if (Mathf.Abs(StanceHeight - stanceHeight) < 0.01f && Position.y - BalanceState.GroundHeight >= stanceHeight - 0.08f) heightTransition = false;
            float heightDrive = heightTransition && State == FighterState.Normal && HasLegSupport
                ? Mathf.Clamp(1 - Mathf.Abs(BalanceState.GroundHeight + StanceHeight - Position.y) * 8, 0.1f, 1) : 1;
            // Brief contact chatter must not repeatedly switch off weight support; jumping still requires Grounded.
            if ((supportGrace > 0 || recovering) && jumpLock <= 0)
            {
                float height = BalanceState.GroundHeight + (recovering && torsoLean > 35 ? 1.18f : StanceHeight);
                float support = BalanceState.Mass * Mathf.Abs(Physics2D.gravity.y) * (recovering ? 1 : 0.55f) + (height - Root.position.y) * tuning.supportSpring - Root.linearVelocity.y * tuning.supportDamping;
                Root.AddForce(Vector2.up * Mathf.Clamp(support, -tuning.maxSupportForce * 0.35f, tuning.maxSupportForce) * legAssist);
            }
            if (recovering && Mathf.Abs(Root.position.x) > 5.5f) Root.AddForce(Vector2.right * -Mathf.Sign(Root.position.x) * 240);
            float lean = BalanceState.Supported ? Mathf.Clamp((BalanceState.CenterOfMass.x - Mathf.Clamp(BalanceState.CaptureX, BalanceState.SupportMin, BalanceState.SupportMax)) * 18, -8, 8) : 0;
            float contactAssist = HasLegSupport || recovering ? 1 : 0.25f;
            Balance(parts[1].body, (crouching ? -8 * Facing : 0) + lean, (recovering ? 1.8f : assist) * contactAssist);
            Balance(Root, 0, (recovering ? 1.8f : legAssist) * contactAssist);
            for (int i = 0; i < parts.Length; i++) targets[i] = 0;
            if (crouching)
            {
                targets[7] += 30; targets[8] -= 65;
                targets[9] += 30; targets[10] -= 65;
            }
            if (CurrentSkill != null)
                foreach (var track in CurrentSkill.tracks)
                {
                    targets[track.part] = track.Evaluate(SkillTime);
                    combatOwned[track.part] = true;
                }
            foreach (int i in PoseOrder)
            {
                int parent = parts[i].parentIndex;
                targets[i] = parent < 0 ? parts[i].restAngle * Facing : targets[parent] + (Mathf.DeltaAngle(parts[parent].restAngle, parts[i].restAngle) + targets[i]) * Facing;
            }
            Locomotion.Apply(this, targets, combatOwned, speed, crouching, dt);
            for (int leg = 0; leg < 2; leg++) parts[11 + leg].body.AddForce(Locomotion.FootForce(leg) * legAssist);
            foreach (var part in parts)
            {
                if (part.joint == null) continue;
                var parent = parts[part.parentIndex];
                float desiredRelative = Mathf.DeltaAngle(targets[part.index], targets[parent.index]);
                float target = Mathf.DeltaAngle(part.joint.referenceAngle, desiredRelative);
                if (part.index == 8 || part.index == 10)
                {
                    float center = (part.joint.limits.min + part.joint.limits.max) * 0.5f;
                    target = center + Mathf.DeltaAngle(center, desiredRelative - part.joint.referenceAngle);
                }
                target = Mathf.Clamp(target, part.joint.limits.min, part.joint.limits.max);
                bool stanceLimb = part.index >= 3 && !combatOwned[part.index];
                bool stanceLeg = part.index >= 7 && part.index <= 10 && stanceLimb;
                bool stanceArm = part.index >= 3 && part.index <= 6 && stanceLimb;
                // Slew stance targets so posture changes and skill recovery do not snap the limb motor.
                float stanceSpeed = part.index >= 11 ? 360 : stanceLeg ? tuning.legMotorSpeed : 600;
                drivenTargets[part.index] = stanceLimb ? Mathf.MoveTowards(drivenTargets[part.index], target, stanceSpeed * dt) : target;
                float error = drivenTargets[part.index] - part.joint.jointAngle;
                var motor = part.joint.motor;
                float kp = stanceLeg ? tuning.legJointKp * heightDrive : tuning.jointKp * (stanceArm ? 0.75f : 1);
                float kd = stanceLeg ? tuning.legJointKd : tuning.jointKd * (stanceArm ? 0.5f : 1);
                float maxSpeed = stanceLimb ? stanceSpeed : 850;
                motor.motorSpeed = Mathf.Clamp(kp * error - kd * part.joint.jointSpeed, -maxSpeed, maxSpeed);
                float torque = part.index >= 11 ? 35 : stanceLeg ? tuning.legMotorTorque * heightDrive : tuning.motorTorque * (part.index == 0 ? 0.25f : part.index >= 7 ? 1.5f : stanceArm ? 0.7f : 1);
                float strength = part.index >= 7 ? legAssist : State == FighterState.Staggered ? 0.35f : 1;
                float staminaFactor = combatOwned[part.index] ? Mathf.Lerp(0.5f, 1, Mathf.Clamp01(Stamina / 20)) : 1;
                motor.maxMotorTorque = torque * strength * staminaFactor;
                part.joint.motor = motor;
                part.joint.useMotor = true;
            }
            if (CurrentSkill == null && fatigueTime >= tuning.regenDelay) Stamina = Mathf.Min(100, Stamina + tuning.staminaRegen * dt);
            SampleBodies();
        }

        private void ConsumePending()
        {
            if (!pending.HasValue) return;
            if (lab.SimulationTime > bufferExpiry || Stamina <= 0) { pending = null; return; }
            bool allowed = State == FighterState.Normal || GuardActive || (CurrentSkill != null && CurrentSkill.kind == SkillKind.Jab && SkillTime >= CurrentSkill.cancelStart && pending != SkillKind.LowKick && pending != SkillKind.Guard);
            if (!allowed) return;
            CombatSkill next = null;
            foreach (var skill in skills) if (skill.kind == pending.Value) next = skill;
            pending = null;
            if (next == null) return;
            StopSkill();
            CurrentSkill = next;
            SkillTime = 0;
            Instance++;
            hitDefenders.Clear();
            State = FighterState.UsingSkill;
            LastOutcome = next.kind.ToString().ToUpperInvariant();
        }
        private void StopSkill()
        {
            CurrentSkill = null;
            SkillTime = 0;
            hitDefenders.Clear();
            if (State == FighterState.UsingSkill) State = FighterState.Normal;
        }
        private void UpdateKneeLimits(float dt, bool snap)
        {
            for (int index = 8; index <= 10; index += 2)
            {
                var joint = parts[index].joint;
                var desired = CombatLocomotion.KneeLimits(joint.referenceAngle, Facing);
                var current = joint.limits;
                float rate = 240 * dt;
                joint.limits = snap ? desired : new JointAngleLimits2D
                {
                    min = Mathf.MoveTowards(current.min, desired.min, rate),
                    max = Mathf.MoveTowards(current.max, desired.max, rate)
                };
            }
        }

        private void Balance(Rigidbody2D body, float target, float scale)
        {
            float torque = tuning.balanceSpring * Mathf.DeltaAngle(body.rotation, target) * Mathf.Deg2Rad - tuning.balanceDamping * body.angularVelocity * Mathf.Deg2Rad;
            body.AddTorque(Mathf.Clamp(torque, -tuning.maxBalanceTorque, tuning.maxBalanceTorque) * scale);
        }
        private void DisableMotors() { foreach (var part in parts) if (part.joint != null) part.joint.useMotor = false; }
        private void SampleBodies() { foreach (var part in parts) part.Sample(); }

        public void ReceiveHit(float damage, float reaction, float guardDrain, bool guardBreak, CombatBodyPart zone)
        {
            if (State == FighterState.KO || State == FighterState.Downed || State == FighterState.GettingUp) return;
            Health = Mathf.Max(0, Health - damage);
            Stamina = Mathf.Max(0, Stamina - guardDrain);
            fatigueTime = 0;
            recoilTime = 0.25f;
            LastReaction = reaction;
            zone.hitFlash = 0.09f;
            LastOutcome = guardBreak ? "GUARD BREAK" : guardDrain > 0 ? "BLOCK" : "HIT";
            if (Health <= 0) { StopSkill(); State = FighterState.KO; ClearInput(); DisableMotors(); return; }
            float threshold = GuardActive ? 6 : CurrentSkill != null && DamageActive ? (CurrentSkill.kind == SkillKind.Heavy ? 8 : 5) : 4;
            if (guardBreak || reaction >= threshold)
            {
                float remainingStun = State == FighterState.Staggered ? Mathf.Max(0, stunDuration - stateTime) : 0;
                StopSkill();
                State = FighterState.Staggered;
                stateTime = 0;
                stunDuration = Mathf.Max(remainingStun, guardBreak ? 0.6f : reaction >= 10 ? 0.5f : 0.25f);
                pending = null;
            }
        }
    }
}
