using UnityEngine;

namespace Ninja.Gameplay.VFX
{
    /// <summary>
    /// Снимок данных о столкновении луча/частицы SoundWave с объектом (например, Enemy).
    /// </summary>
    public readonly struct SoundWaveHitInfo
    {
        public readonly Vector2 WaveOrigin;
        public readonly Vector2 RayDirection;
        public readonly Vector2 HitPoint;

        /// <summary>Интенсивность в диапазоне 0..1 в момент столкновения (как используется для alpha у частиц).</summary>
        public readonly float Intensity01;

        public readonly float RemainingLife;
        public readonly float InitialLife;
        public readonly float Age;
        public readonly float Lifetime;

        public SoundWaveHitInfo(
            Vector2 waveOrigin,
            Vector2 rayDirection,
            Vector2 hitPoint,
            float intensity01,
            float remainingLife,
            float initialLife,
            float age,
            float lifetime)
        {
            WaveOrigin = waveOrigin;
            RayDirection = rayDirection;
            HitPoint = hitPoint;
            Intensity01 = intensity01;
            RemainingLife = remainingLife;
            InitialLife = initialLife;
            Age = age;
            Lifetime = lifetime;
        }
    }
}

