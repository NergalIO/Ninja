using System.Collections.Generic;
using UnityEngine;

namespace Ninja.Lighting
{
    /// <summary>
    /// Статический API для проверки "свет/тень" по заранее запечённым объёмам (см. ShadowVolumeBaker2D).
    ///
    /// Использование:
    /// - ShadowRuntimeAPI.IsLit(transform)
    /// - ShadowRuntimeAPI.IsInShadow(transform)
    ///
    /// Важно: в сцене должен быть хотя бы один ShadowVolumeBaker2D с выполненным Bake().
    /// </summary>
    public static class ShadowRuntimeAPI
    {
        private static readonly HashSet<ShadowVolumeBaker2D> Bakers = new HashSet<ShadowVolumeBaker2D>();
        private static bool _attemptedAutoFind;

        /// <summary>
        /// Регистрирует бейкер в API (обычно вызывается автоматически из ShadowVolumeBaker2D.OnEnable).
        /// </summary>
        public static void Register(ShadowVolumeBaker2D baker)
        {
            if (baker == null) return;
            Bakers.Add(baker);
        }

        /// <summary>
        /// Удаляет бейкер из API (обычно вызывается автоматически из ShadowVolumeBaker2D.OnDisable).
        /// </summary>
        public static void Unregister(ShadowVolumeBaker2D baker)
        {
            if (baker == null) return;
            Bakers.Remove(baker);
        }

        /// <summary>
        /// Принудительно пересканировать сцену на наличие ShadowVolumeBaker2D.
        /// Обычно не требуется, если бейкеры живут на активных объектах (они сами регистрируются).
        /// </summary>
        public static void Refresh()
        {
            Bakers.Clear();
            var found = Object.FindObjectsOfType<ShadowVolumeBaker2D>(false);
            for (int i = 0; i < found.Length; i++)
                Register(found[i]);

            _attemptedAutoFind = true;
        }

        /// <summary>
        /// Возвращает true, если точка находится в зоне света (по любому из зарегистрированных bake-объёмов).
        /// </summary>
        public static bool IsLit(Vector3 worldPosition, bool defaultIfNoData = false)
        {
            EnsureBakersOnce();

            bool any = false;
            foreach (var baker in Bakers)
            {
                if (baker == null) continue;
                any = true;
                if (baker.IsLit(worldPosition))
                    return true;
            }

            return any ? false : defaultIfNoData;
        }

        /// <summary>
        /// Возвращает true, если Transform находится в зоне света.
        /// </summary>
        public static bool IsLit(Transform transform, bool defaultIfNoData = false)
        {
            if (transform == null) return defaultIfNoData;
            return IsLit(transform.position, defaultIfNoData);
        }

        /// <summary>
        /// Возвращает true, если точка находится в тени.
        /// </summary>
        public static bool IsInShadow(Vector3 worldPosition, bool defaultIfNoData = false)
        {
            return !IsLit(worldPosition, defaultIfNoData);
        }

        /// <summary>
        /// Возвращает true, если Transform находится в тени.
        /// </summary>
        public static bool IsInShadow(Transform transform, bool defaultIfNoData = false)
        {
            return !IsLit(transform, defaultIfNoData);
        }

        private static void EnsureBakersOnce()
        {
            if (_attemptedAutoFind) return;

            // Ленивая инициализация для случаев, когда к API обращаются раньше, чем сработает OnEnable у бейкеров.
            Refresh();
        }
    }
}

