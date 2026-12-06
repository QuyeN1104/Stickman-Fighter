using UnityEngine;

namespace StickFighter
{
    public static class MovePoseMath
    {
        public static Vector2 Rotate(Vector2 point, float degrees)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return new Vector2(point.x * Mathf.Cos(radians) - point.y * Mathf.Sin(radians),
                point.x * Mathf.Sin(radians) + point.y * Mathf.Cos(radians));
        }

        // Points match the eleven handles in the approved Simple editor.
        public static void Evaluate(float[] angles, Vector2[] points)
        {
            float spine = angles[(int)JointId.Spine];
            points[6] = Vector2.zero;
            points[1] = Rotate(new Vector2(0, 1.1f), spine);
            points[0] = Rotate(new Vector2(0, 1.22f), spine)
                + Rotate(new Vector2(0, .33f), spine + angles[(int)JointId.Neck]);
            Arm(angles, points, 2, JointId.LeftShoulder, JointId.LeftElbow, -1, spine);
            Arm(angles, points, 4, JointId.RightShoulder, JointId.RightElbow, 1, spine);
            Leg(angles, points, 7, JointId.LeftHip, JointId.LeftKnee, -1);
            Leg(angles, points, 9, JointId.RightHip, JointId.RightKnee, 1);
        }

        public static void Evaluate(float[] angles, Vector2[] points, FighterProportions proportions)
        {
            if (proportions == null) { Evaluate(angles, points); return; }
            float spine = angles[(int)JointId.Spine];
            points[6] = Vector2.zero;
            points[1] = Rotate(new Vector2(0f, proportions.Torso * .82f), spine);
            points[0] = Rotate(new Vector2(0f, proportions.Torso + .02f), spine)
                + Rotate(new Vector2(0f, proportions.Head * .5f), spine + angles[(int)JointId.Neck]);
            for (int side = -1; side <= 1; side += 2)
            {
                bool left = side < 0;
                int arm = left ? 2 : 4, leg = left ? 7 : 9;
                float shoulder = spine + angles[(int)(left ? JointId.LeftShoulder : JointId.RightShoulder)];
                points[arm] = points[1] + Rotate(new Vector2(side * .06f, 0), spine)
                    + Rotate(Vector2.down * proportions.UpperArm, shoulder);
                points[arm + 1] = points[arm] + Rotate(Vector2.down * (proportions.Forearm + FighterProportions.HandLength),
                    shoulder + angles[(int)(left ? JointId.LeftElbow : JointId.RightElbow)]);
                float hip = Mathf.Clamp(angles[(int)(left ? JointId.LeftHip : JointId.RightHip)],
                    -proportions.HipRotationLimit, proportions.HipRotationLimit);
                points[leg] = new Vector2(side * .07f, 0) + Rotate(Vector2.down * proportions.Thigh, hip);
                points[leg + 1] = points[leg] + Rotate(Vector2.down * proportions.Shin,
                    hip + angles[(int)(left ? JointId.LeftKnee : JointId.RightKnee)]);
            }
        }

        private static void Arm(float[] angles, Vector2[] points, int index, JointId upper, JointId lower, int side, float spine)
        {
            float rotation = spine + angles[(int)upper];
            points[index] = points[1] + Rotate(new Vector2(side * .22f, -.55f), rotation);
            points[index + 1] = points[index] + Rotate(new Vector2(side * .12f, -.5f), rotation + angles[(int)lower]);
        }

        private static void Leg(float[] angles, Vector2[] points, int index, JointId upper, JointId lower, int side)
        {
            float rotation = angles[(int)upper];
            points[index] = Rotate(new Vector2(side * .15f, -.65f), rotation);
            points[index + 1] = points[index] + Rotate(new Vector2(side * .05f, -.65f), rotation + angles[(int)lower]);
        }

        public static void SolveTwoBone(Vector2 root, Vector2 target, Vector2 restUpper, Vector2 restLower,
            float parentAngle, JointId upperJoint, JointId lowerJoint, float[] angles, FighterProportions proportions = null)
        {
            float a = restUpper.magnitude, b = restLower.magnitude;
            if (a < .000001f || b < .000001f) return;
            Vector2 delta = target - root;
            float distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(a - b) + .0001f, a + b - .0001f);
            Vector2 dir = delta.sqrMagnitude < .000001f ? Vector2.down : delta.normalized;
            float direction = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            float spread = Mathf.Acos(Mathf.Clamp((a * a + distance * distance - b * b) / (2 * a * distance), -1, 1)) * Mathf.Rad2Deg;
            Vector2 upperLimits = JointLimits.Get(upperJoint, proportions), lowerLimits = JointLimits.Get(lowerJoint, proportions);
            float bestScore = float.PositiveInfinity, bestUpper = 0, bestLower = 0;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                float absoluteUpper = direction + sign * spread;
                float upper = Mathf.DeltaAngle(Mathf.Atan2(restUpper.y, restUpper.x) * Mathf.Rad2Deg + parentAngle, absoluteUpper);
                Vector2 middle = root + Rotate(restUpper, parentAngle + upper);
                Vector2 endDirection = root + dir * distance - middle;
                float lower = Mathf.DeltaAngle(Mathf.Atan2(restLower.y, restLower.x) * Mathf.Rad2Deg + parentAngle + upper,
                    Mathf.Atan2(endDirection.y, endDirection.x) * Mathf.Rad2Deg);
                upper = Mathf.Clamp(upper, upperLimits.x, upperLimits.y);
                lower = Mathf.Clamp(lower, lowerLimits.x, lowerLimits.y);
                Vector2 end = root + Rotate(restUpper, parentAngle + upper) + Rotate(restLower, parentAngle + upper + lower);
                float score = (end - target).sqrMagnitude * 1000 + Mathf.Abs(upper - angles[(int)upperJoint]) + Mathf.Abs(lower - angles[(int)lowerJoint]);
                if (score >= bestScore) continue;
                bestScore = score;
                bestUpper = upper;
                bestLower = lower;
            }
            angles[(int)upperJoint] = bestUpper;
            angles[(int)lowerJoint] = bestLower;
        }
    }
}
