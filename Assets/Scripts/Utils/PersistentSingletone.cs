using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ninja.Utils
{
    public abstract class PersistentSingletone<T> : MonoBehaviour where T : MonoBehaviour
    {
        private static T _instance;
        private static bool _isQuitting;

        // NEW
        private static bool _isInitialized;
        private static readonly List<Action> _initWaiters = new();

        public static T Instance
        {
            get
            {
                if (_isQuitting) return null;
                return _instance;
            }
            private set => _instance = value;
        }

        public static bool HasInstance => _instance != null && !_isQuitting;

        // NEW: готов ли singleton к работе (после Initialize)
        public static bool IsInitialized => HasInstance && _isInitialized;

        /// <summary>
        /// Вызовет callback когда singleton будет СОЗДАН и ПРОИНИЦИАЛИЗИРОВАН.
        /// </summary>
        public static void WaitInitialized(Action callback)
        {
            if (_isQuitting || callback == null) return;

            if (IsInitialized)
            {
                callback.Invoke();
                return;
            }

            _initWaiters.Add(callback);
        }

        protected virtual void Awake()
        {
            if (_isQuitting) return;

            if (_instance == null)
            {
                _instance = this as T;

                // сброс на случай domain reload / playmode
                _isInitialized = false;

                OnSingletonAwake();
            }
            else if (_instance != this)
            {
                OnDuplicateDestroyed();
                Destroy(gameObject);
            }
        }

        // NEW: запускаем инициализацию после Awake (так безопаснее для ссылок/сцен)
        protected virtual void Start()
        {
            if (_instance == this as T)
            {
                InitializeSingleton();
            }
        }

        // NEW
        private void InitializeSingleton()
        {
            if (_isInitialized || _isQuitting) return;

            try
            {
                OnSingletonInitialize(); // точка расширения
                _isInitialized = true;
            }
            finally
            {
                // Выполняем всех ожидающих
                for (int i = 0; i < _initWaiters.Count; i++)
                    _initWaiters[i]?.Invoke();

                _initWaiters.Clear();
            }
        }

        protected virtual void OnDestroy()
        {
            if (_instance == this)
            {
                OnSingletonDestroyed();
                _instance = null;

                // NEW: если тебя уничтожили — больше не “инициализирован”
                _isInitialized = false;
                _initWaiters.Clear();
            }
        }

        private void OnApplicationQuit()
        {
            _isQuitting = true;
        }

        /// <summary>Вызывается при первом создании singleton-экземпляра.</summary>
        protected virtual void OnSingletonAwake()
        {
            DontDestroyOnLoad(gameObject);
        }

        /// <summary>
        /// NEW: Здесь делай всё, что нужно до “готов к использованию”.
        /// (подписки, загрузки, кеши, получение ссылок на другие сервисы и т.д.)
        /// </summary>
        protected virtual void OnSingletonInitialize() { }

        protected virtual void OnSingletonDestroyed() { }

        protected virtual void OnDuplicateDestroyed()
        {
            GameLogger.Warning(this.name, $"Duplicate {typeof(T).Name} on {gameObject.name} destroyed. Keeping existing instance.");
        }
    }
}
