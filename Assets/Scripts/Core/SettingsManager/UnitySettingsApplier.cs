using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Universal = UnityEngine.Rendering.Universal;
using Ninja.Core.Settings.Models;
using Ninja.Core.Localization;
using Ninja.Utils;

namespace Ninja.Core.Settings
{
    /// <summary>
    /// Применяет настройки к Unity (экран, VSync, URP2D).
    /// </summary>
    public sealed class UnitySettingsApplier : ISettingsApplier
    {
        public UniversalRenderPipelineAsset PipelineAsset { get; set; }

        public void Apply(SettingsData data)
        {
            ApplyMainSettings(data.Main);
            ApplyGraphicsSettings(data.Graphics);
        }

        private void ApplyMainSettings(MainSettings main)
        {
            ApplyLanguage(main.LanguageCode);
                
            // Используем новую перегрузку без refresh rate (он устанавливается через Application.targetFrameRate)
            Screen.SetResolution(main.Width, main.Height, main.FullscreenMode);
            
            QualitySettings.vSyncCount = main.VSyncEnabled ? 1 : 0;
            
            if (main.TargetFramerate >= 0)
            {
                Application.targetFrameRate = main.TargetFramerate;
            }
        }

        private void ApplyLanguage(string languageCode)
        {
            UnityLocaleProvider localeProvider = new();

            // Применяем язык, если указан
            if (string.IsNullOrEmpty(languageCode)) return;
            
            GameLogger.Log("SettingsApplier", $"Applying Language: {languageCode}");
            var localId = localeProvider.FindLocaleIndex(languageCode);
            GameLogger.Log("SettingsApplier", $"Found Locale Index: {localId} for Language Code: {languageCode}");

            if (localId >= 0 && UnityEngine.Localization.Settings.LocalizationSettings.HasSettings)
            {
                var availableLocales = UnityEngine.Localization.Settings.LocalizationSettings.AvailableLocales;
                if (availableLocales is { Locales: not null } && localId < availableLocales.Locales.Count)
                {
                    UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocale = availableLocales.Locales[localId];
                }
                else
                {
                    GameLogger.Warning("SettingsApplier", $"Locale index {localId} is out of range or locales not available");
                }
            }
            else
            {
                GameLogger.Warning("SettingsApplier", $"Locale '{languageCode}' not found or LocalizationSettings not available");
            }
        }

        private void ApplyGraphicsSettings(GraphicsSettings graphics)
        {
            if (PipelineAsset == null)
            {
                return;
            }

            // Применение качества теней через рефлексию (m_ShadowType - private поле)
            var shadowTypeField = typeof(UniversalRenderPipelineAsset).GetField("m_ShadowType", BindingFlags.NonPublic | BindingFlags.Instance);
            if (shadowTypeField != null)
            {
                shadowTypeField.SetValue(PipelineAsset, graphics.ShadowQuality);
            }
            
            // Применение качества сглаживания мягких теней (internal свойство)
            var softShadowQualityProperty = typeof(UniversalRenderPipelineAsset).GetProperty("softShadowQuality", BindingFlags.NonPublic | BindingFlags.Instance);
            if (softShadowQualityProperty != null && softShadowQualityProperty.CanWrite)
            {
                softShadowQualityProperty.SetValue(PipelineAsset, graphics.SoftShadowQuality);
            }
            
            // Включаем поддержку мягких теней через рефлексию (internal setter)
            var supportsSoftShadowsProperty = typeof(UniversalRenderPipelineAsset).GetProperty("supportsSoftShadows", BindingFlags.Public | BindingFlags.Instance);
            if (supportsSoftShadowsProperty != null)
            {
                var setter = supportsSoftShadowsProperty.GetSetMethod(true); // true для получения non-public setter
                if (setter != null)
                {
                    bool enableSoftShadows = graphics.ShadowQuality == Universal.ShadowQuality.SoftShadows;
                    setter.Invoke(PipelineAsset, new object[] { enableSoftShadows });
                }
            }
            
            GameLogger.Log("SettingsApplier", $"Applied Graphics Settings: ShadowQuality={graphics.ShadowQuality}, SoftShadowQuality={graphics.SoftShadowQuality}");
        }
    }
}

