using UnityEngine;
using Ninja.Utils;
using Ninja.Core.Audio.Catalog;
using UnityEngine.Audio;

namespace Ninja.Core.Audio
{
    /// <summary>
    /// Компонент для установки AudioManager в сцене (опциональный, для удобства настройки).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AudioInstaller : MonoBehaviour
    {
        [Header("Audio Catalog")]
        [SerializeField] private AudioCatalog audioCatalog;

        [Header("Audio Mixer")]
        [SerializeField] private AudioMixer audioMixer;

        private void Awake()
        {
            // Убеждаемся, что AudioManager существует
            if (!AudioManager.HasInstance)
            {
                // Создаем AudioManager если его нет
                var managerGo = new GameObject("AudioManager");
                var manager = managerGo.AddComponent<AudioManager>();
                
                // Назначаем каталог и микшер через рефлексию или публичные свойства
                // (в реальности лучше сделать публичные свойства в AudioManager)
                GameLogger.Warning(this.name, "AudioManager should be created manually in scene. Creating temporary instance.", false);
            }
        }
    }
}
