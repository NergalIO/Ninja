using System.Collections.Generic;
using UnityEngine;
using Ninja.Utils;

namespace Ninja.Core.Audio.Runtime
{
    /// <summary>
    /// Пул AudioSource для переиспользования источников звука.
    /// </summary>
    public sealed class AudioSourcePool
    {
        private readonly Transform _parent;
        private readonly Queue<AudioSource> _available;
        private readonly List<AudioSource> _all;
        private readonly int _maxSize;
        private readonly bool _enableLogging;

        public AudioSourcePool(Transform parent, int prewarmCount = 16, int maxSize = 32, bool enableLogging = false)
        {
            _parent = parent;
            _available = new Queue<AudioSource>();
            _all = new List<AudioSource>();
            _maxSize = maxSize;
            _enableLogging = enableLogging;

            Prewarm(prewarmCount);
        }

        private void Prewarm(int count)
        {
            for (int i = 0; i < count && i < _maxSize; i++)
            {
                var source = CreateNewSource();
                _available.Enqueue(source);
            }
        }

        private AudioSource CreateNewSource()
        {
            var go = new GameObject($"AudioSource_{_all.Count}");
            go.transform.SetParent(_parent);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            _all.Add(source);
            return source;
        }

        /// <summary>
        /// Получить доступный AudioSource из пула.
        /// </summary>
        public AudioSource Get()
        {
            // Пытаемся взять из доступных
            while (_available.Count > 0)
            {
                var source = _available.Dequeue();
                if (source != null && !source.isPlaying)
                {
                    ResetSource(source);
                    return source;
                }
            }

            // Если нет доступных, создаем новый (если не превышен лимит)
            if (_all.Count < _maxSize)
            {
                var source = CreateNewSource();
                ResetSource(source);
                return source;
            }

            // Если достигнут лимит, переиспользуем самый старый oneshot
            var oldest = FindOldestOneshot();
            if (oldest != null)
            {
                GameLogger.Warning("AudioSourcePool", $"Pool exhausted ({_maxSize}), reusing oldest oneshot source", _enableLogging);
                ResetSource(oldest);
                return oldest;
            }

            GameLogger.Warning("AudioSourcePool", $"Pool exhausted and no oneshot found, ignoring request", _enableLogging);
            return null;
        }

        private AudioSource FindOldestOneshot()
        {
            AudioSource oldest = null;
            float oldestTime = float.MaxValue;

            foreach (var source in _all)
            {
                if (source != null && source.isPlaying && source.time < oldestTime)
                {
                    oldestTime = source.time;
                    oldest = source;
                }
            }

            return oldest;
        }

        /// <summary>
        /// Вернуть AudioSource в пул.
        /// </summary>
        public void Return(AudioSource source)
        {
            if (source == null)
                return;

            ResetSource(source);
            
            if (!_available.Contains(source))
            {
                _available.Enqueue(source);
            }
        }

        private void ResetSource(AudioSource source)
        {
            if (source == null)
                return;

            source.Stop();
            source.clip = null;
            source.outputAudioMixerGroup = null;
            source.volume = 1f;
            source.pitch = 1f;
            source.loop = false;
            source.spatialBlend = 0f;
            source.minDistance = 1f;
            source.maxDistance = 500f;
            source.transform.position = Vector3.zero;
        }

        /// <summary>
        /// Очистить пул (вызывать при уничтожении).
        /// </summary>
        public void Clear()
        {
            foreach (var source in _all)
            {
                if (source != null && source.gameObject != null)
                {
                    Object.Destroy(source.gameObject);
                }
            }

            _all.Clear();
            _available.Clear();
        }
    }
}
