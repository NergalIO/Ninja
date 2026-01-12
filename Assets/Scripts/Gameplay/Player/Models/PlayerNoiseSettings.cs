using System;
using UnityEngine;

namespace Ninja.Gameplay.Player.Models
{
    /// <summary>
    /// Serializable settings for player noise logic (used by PlayerNoiseController).
    /// </summary>
    [Serializable]
    public struct PlayerNoiseSettings
    {
        [Header("Noise Levels")]
        [Min(0f)] public float BaseNoiseLevel;
        [Min(0f)] public float WalkingNoiseLevel;
        [Min(0f)] public float RunningNoiseLevel;
        [Min(0f)] public float CrouchingNoiseLevel;
        [Min(0.0001f)] public float MaxNoiseLevel;

        [Header("Decay")]
        [Min(0f)] public float NoiseDecayRate;
        [Min(0f)] public float NoiseDecayDelay;

        [Header("Tuning")]
        [Min(0f)] public float MovingThreshold;
        [Min(0f)] public float ChangeSpeedWhileMoving;

        public static PlayerNoiseSettings Default => new PlayerNoiseSettings
        {
            BaseNoiseLevel = 0f,
            WalkingNoiseLevel = 0.3f,
            RunningNoiseLevel = 0.8f,
            CrouchingNoiseLevel = 0.1f,
            MaxNoiseLevel = 1f,
            NoiseDecayRate = 1f,
            NoiseDecayDelay = 0.5f,
            MovingThreshold = 0.1f,
            ChangeSpeedWhileMoving = 5f
        };
    }
}

