using UnityEngine;

namespace StickCombat
{
    [CreateAssetMenu(menuName = "Stick Combat/Tuning")]
    public sealed class CombatTuning : ScriptableObject
    {
        public float moveSpeed = 1.6f;
        public float moveForce = 700f;
        public float supportSpring = 1800f;
        public float supportDamping = 600f;
        public float maxSupportForce = 1150f;
        public float balanceSpring = 180f;
        public float balanceDamping = 18f;
        public float maxBalanceTorque = 110f;
        public float jointKp = 24f;
        public float jointKd = 0.6f;
        public float motorTorque = 90f;
        public float legMotorTorque = 220f;
        public float legJointKp = 18f;
        public float legJointKd = 0.3f;
        public float legMotorSpeed = 480f;
        public float stepDuration = 0.18f;
        public float stepHeight = 0.18f;
        public float damageScale = 1.3f;
        public float damageExponent = 0.75f;
        public float maxDamage = 25f;
        public float minHitSpeed = 1.5f;
        public float workCost = 0.12f;
        public float holdCost = 0.015f;
        public float staminaRegen = 12f;
        public float regenDelay = 0.6f;
        public float knockdownAngle = 68f;
        public float knockdownDelay = 0.18f;
    }

}
