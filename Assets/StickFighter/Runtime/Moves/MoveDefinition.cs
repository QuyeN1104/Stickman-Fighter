using System;
using System.Collections.Generic;
using UnityEngine;

namespace StickFighter
{
    public enum JointId
    {
        Spine, Neck, LeftShoulder, LeftElbow, RightShoulder, RightElbow,
        LeftHip, LeftKnee, LeftAnkle, RightHip, RightKnee, RightAnkle
    }

    public enum MoveKind { Punch, Kick, Guard }
    public enum PoseInterpolation { Hold, Linear, Smooth }

    [Serializable]
    public sealed class PoseKey
    {
        public float time;
        public float angle;
        public PoseInterpolation interpolation = PoseInterpolation.Smooth;
    }

    [Serializable]
    public sealed class JointTrack
    {
        public JointId joint;
        public List<PoseKey> keys = new List<PoseKey>();
    }

    [Serializable]
    public sealed class MoveDefinition
    {
        public int schemaVersion = 1;
        public string id;
        public string name;
        public string rigId = "fighter-v1";
        public float duration;
        public MoveKind kind;
        public List<JointTrack> tracks = new List<JointTrack>();
    }

    public static class JointLimits
    {
        public static Vector2 Get(JointId joint, FighterProportions proportions = null)
        {
            switch (joint)
            {
                case JointId.Spine: return new Vector2(-35f, 35f);
                case JointId.Neck: return new Vector2(-45f, 45f);
                case JointId.LeftShoulder:
                case JointId.RightShoulder: return new Vector2(-160f, 160f);
                case JointId.LeftElbow:
                case JointId.RightElbow: return new Vector2(-145f, 145f);
                case JointId.LeftHip:
                case JointId.RightHip:
                    float hip = proportions?.HipRotationLimit ?? FighterKinematics.HipLimit;
                    return new Vector2(-hip, hip);
                case JointId.LeftKnee:
                case JointId.RightKnee: return new Vector2(-FighterKinematics.MaximumKneeBend, 0f);
                case JointId.LeftAnkle:
                case JointId.RightAnkle: return new Vector2(-45f, 45f);
                default: throw new ArgumentOutOfRangeException(nameof(joint));
            }
        }
    }
}
