using UnityEngine.InputSystem;

namespace Ninja.Menus.Settings.Helpers
{
    /// <summary>
    /// Вспомогательные методы для работы с InputBinding.
    /// </summary>
    public static class BindingHelper
    {
        /// <summary>
        /// Проверяет, является ли бинд клавиатурным.
        /// </summary>
        public static bool IsKeyboardBinding(InputBinding binding)
        {
            var path = GetBindingPath(binding);
            if (string.IsNullOrEmpty(path))
                return false;

            return path.Contains("<Keyboard>") || path.Contains("Keyboard");
        }

        /// <summary>
        /// Проверяет, содержит ли бинд реальную клавишу клавиатуры (не абстрактный путь).
        /// </summary>
        public static bool HasRealKeyboardKey(InputBinding binding)
        {
            var path = GetBindingPath(binding);
            if (string.IsNullOrEmpty(path) || !path.Contains("<Keyboard>/"))
                return false;

            var keyboardPart = ExtractKeyboardPart(path);
            if (string.IsNullOrEmpty(keyboardPart))
                return false;

            var lowerPart = keyboardPart.ToLowerInvariant();
            return lowerPart != "up" && lowerPart != "down" && 
                   lowerPart != "left" && lowerPart != "right";
        }

        private static string GetBindingPath(InputBinding binding)
        {
            var path = binding.isPartOfComposite ? binding.path : binding.effectivePath;
            return string.IsNullOrEmpty(path) ? binding.path : path;
        }

        private static string ExtractKeyboardPart(string path)
        {
            const string keyboardPrefix = "<Keyboard>/";
            int index = path.IndexOf(keyboardPrefix);
            if (index < 0)
                return null;

            return path.Substring(index + keyboardPrefix.Length);
        }
    }
}
