using System;
using UnityEngine;
using Ninja.Gameplay.VFX;

namespace Ninja.Gameplay.Enemy
{
    /// <summary>
    /// Receives SoundWave hits and exposes them as an event for the brain.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyHearingReceiver : MonoBehaviour, ISoundWaveReceiver
    {
        [Tooltip("На сколько секунд враг 'помнит' последний звук.")]
        [SerializeField] private float hearingMemorySeconds = 2.0f;

        public float HearingMemorySeconds => hearingMemorySeconds;

        public event Action<SoundWaveHitInfo> Heard;

        public void OnSoundWaveHit(in SoundWaveHitInfo hit)
        {
            Heard?.Invoke(hit);
        }

        public bool IsSoundFresh(float lastHeardTime) => (Time.time - lastHeardTime) <= hearingMemorySeconds;
    }
}

