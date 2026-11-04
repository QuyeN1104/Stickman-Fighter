using System;
using UnityEngine;

namespace StickFighter
{
    [Serializable]
    public sealed class FighterProportions
    {
        public const float HandCenterOffset = .06f;
        public const float HandDiameter = .16f;
        public const float HandLength = HandCenterOffset + HandDiameter * .5f;
        private const float DefaultHeight = (.83f + .52f + .02f) / (1f - .491f);
        private const float DefaultLegSegment = DefaultHeight * .491f * .5f;
        private const float DefaultForearm = (DefaultHeight * .44f - HandLength) / 2.27f;
        private const float DefaultUpperArm = DefaultForearm * 1.27f;
        [SerializeField, Range(.35f, .95f)] private float thighLength = DefaultLegSegment;
        [SerializeField, Range(.35f, .95f)] private float shinLength = DefaultLegSegment;
        [SerializeField, Range(.55f, 1.2f)] private float torsoLength = .83f;
        [SerializeField, Range(.25f, .7f)] private float upperArmLength = DefaultUpperArm;
        [SerializeField, Range(.25f, .7f)] private float forearmLength = DefaultForearm;
        [SerializeField, Range(.35f, .75f)] private float headDiameter = .52f;
        [SerializeField, Range(.1f, .28f)] private float limbWidth = .18f;
        [SerializeField, Range(.25f, .75f)] private float stanceWidth = .46f;
        [SerializeField, Range(90f, FighterKinematics.HipLimit)] private float hipRotationLimit = 178f;
        public float Thigh => thighLength;
        public float Shin => shinLength;
        public float Torso => torsoLength;
        public float UpperArm => upperArmLength;
        public float Forearm => forearmLength;
        public float FingertipReach => UpperArm + Forearm + HandLength;
        public float StraightHeight => Thigh + Shin + Torso + Head + .02f;
        public float HipRotationLimit => hipRotationLimit;
        public float Head => headDiameter;
        public float Width => limbWidth;
        public float Stance => stanceWidth;
        public float StandingHeight => Mathf.Sqrt(Mathf.Max(.01f,
            Mathf.Pow(FighterKinematics.LegReach(Thigh, Shin), 2) - Stance * Stance * .25f)) * .96f;

        public FighterProportions Copy() => (FighterProportions)MemberwiseClone();

        public void Validate()
        {
            thighLength = Bound(thighLength, .35f, .95f, DefaultLegSegment);
            shinLength = Bound(shinLength, .35f, .95f, DefaultLegSegment);
            torsoLength = Bound(torsoLength, .55f, 1.2f, .83f);
            upperArmLength = Bound(upperArmLength, .25f, .7f, DefaultUpperArm);
            forearmLength = Bound(forearmLength, .25f, .7f, DefaultForearm);
            headDiameter = Bound(headDiameter, .35f, .75f, .52f);
            limbWidth = Bound(limbWidth, .1f, .28f, .18f);
            stanceWidth = Bound(stanceWidth, .25f, .75f, .46f);
            hipRotationLimit = Bound(hipRotationLimit, 90f, FighterKinematics.HipLimit, 178f);
        }
        private static float Bound(float value, float min, float max, float fallback) =>
            float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp(value, min, max);
    }
}
