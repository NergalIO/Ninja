using System;
using UnityEngine;

namespace Ninja.Core.Settings.Models
{
    /// <summary>
    /// Настройки аудио (каркас на будущее).
    /// </summary>
    [Serializable]
    public sealed class AudioSettings
    {
        [SerializeField] public float Master01 = 1.0f;
        [SerializeField] public float Music01 = 1.0f;
        [SerializeField] public float Sfx01 = 1.0f;
        [SerializeField] public float Ui01 = 1.0f;

        public AudioSettings Clone()
        {
            return new AudioSettings
            {
                Master01 = Master01,
                Music01 = Music01,
                Sfx01 = Sfx01,
                Ui01 = Ui01
            };
        }
    }
}

