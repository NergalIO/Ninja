using System.Linq;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace Ninja.Core.Localization
{
    /// <summary>
    /// Реализация провайдера локалей на основе Unity Localization.
    /// </summary>
    public sealed class UnityLocaleProvider : ILocaleProvider
    {
        public (string displayName, string code)[] GetAvailableLocales()
        {
            if (!LocalizationSettings.HasSettings)
                return new (string, string)[0];

            var availableLocales = LocalizationSettings.AvailableLocales;
            if (availableLocales == null || availableLocales.Locales == null)
                return new (string, string)[0];

            return availableLocales.Locales
                .Select(locale => (locale.LocaleName, locale.Identifier.Code))
                .ToArray();
        }

        public int FindLocaleIndex(string code)
        {
            if (string.IsNullOrEmpty(code))
                return -1;

            var locales = GetAvailableLocales();
            for (int i = 0; i < locales.Length; i++)
            {
                if (locales[i].code == code)
                    return i;
            }

            return -1;
        }

        public string GetCurrentLocaleCode()
        {
            if (!LocalizationSettings.HasSettings)
                return null;

            var selectedLocale = LocalizationSettings.SelectedLocale;
            return selectedLocale?.Identifier.Code;
        }
    }
}
