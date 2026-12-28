using System;
using UnityEngine;

namespace RollerDerby
{
    public enum DerbyTeam
    {
        Blue,
        Red
    }

    /// <summary>
    /// Pivot is a designated blocker. It skates as a normal blocker and only becomes
    /// mechanically special when the team transfers the jammer role to her.
    /// </summary>
    public enum SkaterRole
    {
        Blocker,
        Pivot,
        Jammer
    }

    [Serializable]
    public class SkaterStats
    {
        [Header("Profile")]
        [Tooltip("Human-readable archetype name used to identify this skater in the scene.")]
        public string profileName = "Equilibrada";

        [Header("Movement")]
        [Min(0.1f)] public float maxForwardSpeed = 6.4f;
        [Min(0.1f)] public float cruiseForwardSpeed = 3.7f;
        [Tooltip("For AI jammers: fraction from cruise speed toward maximum speed while actively pursuing the pack.")]
        [Range(0f, 1f)] public float aiPursuitSpeedRatio = 0.45f;
        [Min(0.1f)] public float minForwardSpeed = 0.55f;
        [Min(0.1f)] public float depthSpeed = 4.4f;
        [Min(0.1f)] public float acceleration = 8.5f;
        [Min(0.1f)] public float braking = 12f;
        [Min(0.1f)] public float steeringAcceleration = 14f;

        [Header("Contact")]
        [Min(0.1f)] public float strength = 4.5f;
        [Min(0.1f)] public float balance = 4f;
        [Min(0.1f)] public float mass = 1f;
        [Min(0f)] public float knockbackResistance = 0.35f;

        [Header("Stamina")]
        [Min(1f)] public float maxStamina = 100f;
        [Min(0.1f)] public float staminaRecoveryPerSecond = 2.8f;
        [Min(0f)] public float movingRecoveryBonus = 2.2f;
        [Min(0f)] public float exhaustionStunDuration = 2.1f;
        [Range(1f, 40f)] public float exhaustionRestartThreshold = 14f;
        [Min(0f)] public float commonCollisionStaminaCost = 3.2f;
        [Min(0f)] public float hardHitStaminaCost = 38f;

        [Header("Special Gesture")]
        [Range(0f, 10f)] public float gestureSkill = 5f;

        public SkaterStats Clone()
        {
            return (SkaterStats)MemberwiseClone();
        }
    }
}
