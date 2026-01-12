using UnityEngine;

namespace Ninja.Gameplay.Enemy
{
    /// <summary>
    /// Owns detection value and thresholds. Brain feeds it signals (see/hear).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyDetectionMeter : MonoBehaviour
    {
        [Range(0f, 1f)]
        [SerializeField] private float alertThreshold01 = 0.5f;
        [Range(0f, 1f)]
        [SerializeField] private float chaseThreshold01 = 1.0f;

        [Tooltip("Скорость роста обнаружения при прямой видимости (0..1 в сек).")]
        [SerializeField] private float gainPerSecond = 0.45f;

        [Tooltip("Скорость спадания обнаружения, когда цели не видно и не слышно (0..1 в сек).")]
        [SerializeField] private float losePerSecond = 0.25f;

        [Tooltip("Насколько поднимаем обнаружение от одного попадания звуковой частицы.")]
        [SerializeField] private float boostOnSoundHit = 0.2f;

        public float AlertThreshold01 => alertThreshold01;
        public float ChaseThreshold01 => chaseThreshold01;
        public float BoostOnSoundHit => boostOnSoundHit;

        public bool IsAlert(float detection01) => detection01 >= alertThreshold01;
        public bool IsChase(float detection01) => detection01 >= chaseThreshold01;

        public float Tick(float detection01, bool seesPlayer, bool hearsPlayer, float dt, float visibilityMultiplier)
        {
            if (seesPlayer)
            {
                detection01 = Mathf.Clamp01(detection01 + gainPerSecond * visibilityMultiplier * dt);
            }
            else if (!hearsPlayer)
            {
                detection01 = Mathf.Clamp01(detection01 - losePerSecond * dt);
            }

            return detection01;
        }

        /// <summary>
        /// Реакция на звук: по ТЗ звук НЕ должен сразу разгонять до погони.
        /// Поднимаем обнаружение до alertThreshold и ограничиваем максимумом alertThreshold,
        /// чтобы "агр" происходил только через зрение (или другую явную механику).
        /// </summary>
        public float ApplySoundAlertClamp(float detection01)
        {
            return Mathf.Min(Mathf.Max(detection01, alertThreshold01), alertThreshold01);
        }
    }
}

