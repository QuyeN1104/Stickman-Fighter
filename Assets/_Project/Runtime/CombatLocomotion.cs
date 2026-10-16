using UnityEngine;

namespace StickCombat
{
    public enum GaitPhase { Airborne, DoubleSupport, SingleSupport, Swing, Landing, Combat, Recovery }

    // Plans foot targets; only the fighter's motors and bounded foot forces move the rig.
    public sealed class CombatLocomotion
    {
        private readonly Vector2[] planted = new Vector2[2];
        private readonly Vector2[] feet = new Vector2[2];
        private readonly Vector2[] footForces = new Vector2[2];
        private readonly float[] upperLength = new float[2];
        private readonly float[] lowerLength = new float[2];
        private readonly bool[] wasOwned = new bool[2];
        private readonly Vector2[] normals = { Vector2.up, Vector2.up };
        private Vector2 stepStart;
        private Vector2 stepEnd;
        private float progress;
        private bool initialized;
        private float landingTime;
        private bool touchdown;
        private bool leftGround;
        private int lastStepLeg = -1;
        private float transferTime;
        public GaitPhase Phase { get; private set; } = GaitPhase.Airborne;
        public int SwingLeg { get; private set; } = -1;
        public int StepsCompleted { get; private set; }
        public Vector2 FootTarget(int leg) { return feet[leg]; }
        public Vector2 FootForce(int leg) { return footForces[leg]; }

        public void Reset(CombatFighter fighter)
        {
            initialized = false;
            SwingLeg = -1;
            StepsCompleted = 0;
            lastStepLeg = -1;
            landingTime = transferTime = 0;
            touchdown = leftGround = false;
            Phase = GaitPhase.Airborne;
            for (int leg = 0; leg < 2; leg++)
            {
                var thigh = fighter.parts[7 + leg * 2];
                var shin = fighter.parts[8 + leg * 2];
                var foot = fighter.parts[11 + leg];
                upperLength[leg] = Vector2.Distance(thigh.joint.anchor, shin.joint.connectedAnchor);
                lowerLength[leg] = Vector2.Distance(shin.joint.anchor, foot.joint.connectedAnchor);
                planted[leg] = feet[leg] = foot.body.position;
                wasOwned[leg] = false;
                normals[leg] = Vector2.up;
                footForces[leg] = Vector2.zero;
            }
        }

        public void Apply(CombatFighter fighter, float[] worldTargets, bool[] owned, float speed, bool crouching, float dt)
        {
            footForces[0] = footForces[1] = Vector2.zero;
            transferTime = Mathf.Max(0, transferTime - dt);
            bool supported = fighter.HasLegSupport && fighter.State != FighterState.GettingUp;
            if (!supported || fighter.State == FighterState.GettingUp)
            {
                initialized = false;
                lastStepLeg = -1;
                SwingLeg = -1;
                landingTime = 0;
                touchdown = leftGround = false;
                Phase = fighter.State == FighterState.GettingUp ? GaitPhase.Recovery : GaitPhase.Airborne;
            }
            if (supported && !initialized)
            {
                for (int leg = 0; leg < 2; leg++)
                {
                    var foot = fighter.parts[11 + leg];
                    planted[leg] = feet[leg] = foot.body.position;
                    if (Ground(fighter, feet[leg].x, out var ground, out normals[leg])) planted[leg] = feet[leg] = ground;
                }
                initialized = true;
            }
            bool anyCombatLeg = owned[7] || owned[8] || owned[9] || owned[10];
            if (anyCombatLeg)
            {
                lastStepLeg = -1;
                if (SwingLeg >= 0 && !wasOwned[0] && !wasOwned[1])
                {
                    // Plant the other leg before the skill lifts its attacking leg.
                    var stanceFoot = fighter.parts[11 + SwingLeg];
                    if (Ground(fighter, stanceFoot.body.position.x, out var plant, out var normal))
                    {
                        planted[SwingLeg] = feet[SwingLeg] = plant;
                        normals[SwingLeg] = normal;
                    }
                    SwingLeg = -1;
                    landingTime = 0;
                }
            }
            for (int leg = 0; leg < 2; leg++)
            {
                int thighIndex = 7 + leg * 2;
                int shinIndex = thighIndex + 1;
                var foot = fighter.parts[11 + leg];
                bool combatLeg = owned[thighIndex] || owned[shinIndex];
                if (combatLeg || wasOwned[leg])
                {
                    planted[leg] = feet[leg] = foot.body.position;
                    if (!combatLeg && Ground(fighter, feet[leg].x, out var landing, out normals[leg])) planted[leg] = feet[leg] = landing;
                    if (SwingLeg == leg) SwingLeg = -1;
                }
                wasOwned[leg] = combatLeg;
                if (combatLeg || !initialized)
                {
                    worldTargets[11 + leg] = worldTargets[shinIndex] + Mathf.DeltaAngle(fighter.parts[shinIndex].spawnAngle, foot.spawnAngle);
                    owned[11 + leg] = combatLeg;
                }
            }
            if (!initialized) return;
            Vector2 swingVelocity = Vector2.zero;
            GaitPhase stancePhase = fighter.parts[11].grounded && fighter.parts[12].grounded ? GaitPhase.DoubleSupport : GaitPhase.SingleSupport;
            Phase = anyCombatLeg ? GaitPhase.Combat : stancePhase;
            if (SwingLeg >= 0)
            {
                float duration = Mathf.Max(0.08f, fighter.tuning.stepDuration * (crouching ? 1.2f : 1));
                progress = Mathf.Min(1, progress + dt / duration);
                var foot = fighter.parts[11 + SwingLeg];
                leftGround |= !foot.grounded && foot.body.position.y > stepEnd.y + 0.08f * (crouching ? 0.6f : 1);
                if (!touchdown && (progress >= 1 || (leftGround && progress >= 0.55f)) && foot.grounded && foot.body.position.y < stepEnd.y + 0.10f)
                {
                    touchdown = true;
                    stepEnd = foot.body.position;
                    normals[SwingLeg] = foot.groundNormal;
                    if (Ground(fighter, stepEnd.x, out var contactTarget, out var contactNormal))
                    {
                        stepEnd = contactTarget;
                        normals[SwingLeg] = contactNormal;
                    }
                }
                if (touchdown) feet[SwingLeg] = stepEnd;
                else
                {
                    float lift = Mathf.Max(0, fighter.tuning.stepHeight * (crouching ? 0.6f : 1) - Mathf.Max(0, stepStart.y - stepEnd.y));
                    SwingTrajectory(stepStart, stepEnd, progress, lift, duration, out feet[SwingLeg], out swingVelocity);
                }
                Phase = touchdown || progress >= 1 ? GaitPhase.Landing : GaitPhase.Swing;
                bool settled = touchdown && foot.grounded && Mathf.Abs(foot.body.linearVelocity.y) < 1.0f;
                landingTime = settled ? landingTime + dt : 0;
                if (landingTime >= 0.033f)
                {
                    // Accept the actual contact position; do not drag a landed foot toward a stale endpoint.
                    Vector2 plant = foot.body.position;
                    if (Ground(fighter, plant.x, out var ground, out var normal)) { plant = ground; normals[SwingLeg] = normal; }
                    planted[SwingLeg] = feet[SwingLeg] = plant;
                    lastStepLeg = SwingLeg;
                    SwingLeg = -1;
                    StepsCompleted++;
                    transferTime = 0.033f;
                    landingTime = 0;
                    Phase = stancePhase;
                }
            }
            else if (!anyCombatLeg && transferTime <= 0 && fighter.BalanceState.Supported)
            {
                float velocity = fighter.BalanceState.Velocity.x;
                float direction = Mathf.Abs(speed) > 0.1f ? Mathf.Sign(speed) : Mathf.Abs(velocity) > 0.4f ? Mathf.Sign(velocity) : 0;
                float capture = fighter.BalanceState.CaptureX;
                if (direction == 0 && (capture < fighter.BalanceState.SupportMin - 0.12f || capture > fighter.BalanceState.SupportMax + 0.12f))
                    direction = Mathf.Sign(capture - fighter.BalanceState.CenterOfMass.x);
                if (direction != 0)
                {
                    int trailing = lastStepLeg >= 0 ? 1 - lastStepLeg : planted[0].x * direction < planted[1].x * direction ? 0 : 1;
                    if ((capture - planted[trailing].x) * direction > 0.20f && fighter.parts[12 - trailing].grounded)
                    {
                        float landingX = fighter.Position.x + Mathf.Clamp(capture - fighter.Position.x + direction * 0.10f, -0.42f, 0.42f);
                        if (Ground(fighter, landingX, out var landing, out var normal))
                        {
                            SwingLeg = trailing;
                            stepStart = fighter.parts[11 + trailing].body.position;
                            stepEnd = landing;
                            normals[trailing] = normal;
                            progress = landingTime = 0;
                            touchdown = leftGround = false;
                            Phase = GaitPhase.Swing;
                        }
                    }
                }
            }
            for (int leg = 0; leg < 2; leg++)
            {
                int thighIndex = 7 + leg * 2;
                int shinIndex = thighIndex + 1;
                if (owned[thighIndex] || owned[shinIndex]) continue;
                var foot = fighter.parts[11 + leg];
                Vector2 hip = fighter.Root.GetRelativePoint(fighter.parts[thighIndex].joint.connectedAnchor);
                if (SwingLeg != leg && foot.grounded) normals[leg] = foot.groundNormal;
                float soleAngle = -90 + Vector2.SignedAngle(Vector2.up, normals[leg]);
                Vector2 ankleOffset = Quaternion.Euler(0, 0, soleAngle) * foot.joint.anchor;
                Vector2 ankle = ReachableAnkle(hip, feet[leg] + ankleOffset, upperLength[leg], lowerLength[leg]);
                Vector2 knee = SolveKnee(hip, ankle, upperLength[leg], lowerLength[leg], fighter.Facing);
                worldTargets[thighIndex] = Vector2.SignedAngle(Vector2.up, knee - hip);
                worldTargets[shinIndex] = Vector2.SignedAngle(Vector2.up, ankle - knee);
                worldTargets[11 + leg] = soleAngle;
                Vector2 error = ankle - ankleOffset - foot.body.position;
                Vector2 targetVelocity = SwingLeg == leg ? swingVelocity : Vector2.zero;
                Vector2 force = Vector2.right * (error.x * 600 + (targetVelocity.x - foot.body.linearVelocity.x) * 40);
                if (SwingLeg == leg) force.y = Mathf.Clamp(error.y * 400 + (targetVelocity.y - foot.body.linearVelocity.y) * 18 + foot.body.mass * Mathf.Abs(Physics2D.gravity.y), -60, 60);
                footForces[leg] = Vector2.ClampMagnitude(force, SwingLeg == leg ? 80 : 140);
            }
        }

        private static bool Ground(CombatFighter fighter, float x, out Vector2 point, out Vector2 normal)
        {
            var hit = Physics2D.Raycast(new Vector2(x, fighter.Position.y + 0.3f), Vector2.down, 2, Physics2D.DefaultRaycastLayers);
            normal = hit.normal;
            point = hit.point + normal * 0.06f;
            return hit.collider != null && hit.fraction > 0 && !hit.collider.isTrigger && hit.normal.y > 0.6f;
        }

        public static void SwingTrajectory(Vector2 start, Vector2 end, float u, float height, float duration, out Vector2 position, out Vector2 velocity)
        {
            u = Mathf.Clamp01(u);
            duration = Mathf.Max(0.08f, duration);
            height = Mathf.Max(0, height);
            float eased = u * u * (3 - 2 * u);
            float arc = 16 * height * u * u * (1 - u) * (1 - u);
            position = Vector2.Lerp(start, end, eased) + Vector2.up * arc;
            velocity = ((end - start) * (6 * u * (1 - u)) + Vector2.up * (32 * height * u * (1 - u) * (1 - 2 * u))) / duration;
        }

        public static JointAngleLimits2D KneeLimits(float referenceAngle, int facing)
        {
            referenceAngle = Mathf.DeltaAngle(0, referenceAngle);
            float a = -referenceAngle;
            float b = 150 * facing - referenceAngle;
            return new JointAngleLimits2D { min = Mathf.Min(a, b), max = Mathf.Max(a, b) };
        }

        public static Vector2 ReachableAnkle(Vector2 hip, Vector2 ankle, float upper, float lower)
        {
            Vector2 delta = ankle - hip;
            float minDistance = Mathf.Sqrt(upper * upper + lower * lower + 2 * upper * lower * Mathf.Cos(150 * Mathf.Deg2Rad));
            float distance = Mathf.Clamp(delta.magnitude, Mathf.Max(minDistance, Mathf.Abs(upper - lower) + 0.001f), (upper + lower) * 0.985f);
            return hip + (delta.sqrMagnitude > 0.000001f ? delta.normalized : Vector2.down) * distance;
        }

        public static Vector2 SolveKnee(Vector2 hip, Vector2 ankle, float upper, float lower, int facing)
        {
            Vector2 delta = ReachableAnkle(hip, ankle, upper, lower) - hip;
            float distance = delta.magnitude;
            Vector2 direction = delta.normalized;
            float along = (upper * upper - lower * lower + distance * distance) / (2 * distance);
            float height = Mathf.Sqrt(Mathf.Max(0, upper * upper - along * along));
            return hip + direction * along + new Vector2(-direction.y, direction.x) * (height * facing);
        }
    }
}
