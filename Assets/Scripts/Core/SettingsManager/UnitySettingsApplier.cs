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

            // Получаем Renderer2DData для применения настроек 2D теней
            Renderer2DData renderer2DData = GetRenderer2DData();
            if (renderer2DData == null)
            {
                GameLogger.Warning("SettingsApplier", "Renderer2DData not found. Cannot apply 2D shadow settings.");
                return;
            }

            // Применяем настройки для 2D теней
            Apply2DShadowSettings(renderer2DData, graphics);
            
            GameLogger.Log("SettingsApplier", $"Applied 2D Graphics Settings: ShadowQuality={graphics.ShadowQuality}, SoftShadowQuality={graphics.SoftShadowQuality}");
        }

        private Renderer2DData GetRenderer2DData()
        {
            // Получаем Renderer2DData из PipelineAsset
            var rendererDataListField = typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", BindingFlags.NonPublic | BindingFlags.Instance);
            if (rendererDataListField == null)
                return null;

            var rendererDataList = rendererDataListField.GetValue(PipelineAsset) as ScriptableRendererData[];
            if (rendererDataList == null || rendererDataList.Length == 0)
                return null;

            // Ищем Renderer2DData среди всех рендереров
            foreach (var rendererData in rendererDataList)
            {
                if (rendererData is Renderer2DData renderer2DData)
                {
                    return renderer2DData;
                }
            }

            return null;
        }

        private void Apply2DShadowSettings(Renderer2DData renderer2DData, GraphicsSettings graphics)
        {
            // Маппим ShadowQuality на MaxShadowRenderTextureCount для 2D
            // HardShadows = 1-2 текстуры (низкое/среднее), SoftShadows = 4 текстуры (высокое)
            uint maxShadowTextures = graphics.ShadowQuality switch
            {
                Universal.ShadowQuality.HardShadows => 1,   // Low - 1 текстура
                Universal.ShadowQuality.SoftShadows => 4,   // High - 4 текстуры
                _ => 2 // Medium - 2 текстуры по умолчанию
            };

            // Применяем MaxShadowRenderTextureCount через рефлексию
            var maxShadowTexturesField = typeof(Renderer2DData).GetField("m_MaxShadowRenderTextureCount", BindingFlags.NonPublic | BindingFlags.Instance);
            if (maxShadowTexturesField != null)
            {
                maxShadowTexturesField.SetValue(renderer2DData, maxShadowTextures);
                GameLogger.Log("SettingsApplier", $"Set MaxShadowRenderTextureCount to {maxShadowTextures}");
            }

            // Маппим SoftShadowQuality на LightRenderTextureScale для качества теней
            // Чем выше качество, тем больше масштаб (меньше даунсэмплинг = лучше качество)
            float lightTextureScale = graphics.SoftShadowQuality switch
            {
                SoftShadowQuality.Low => 0.25f,
                SoftShadowQuality.Medium => 0.5f,
                SoftShadowQuality.High => 1.0f,
                _ => 0.5f
            };

            // Применяем LightRenderTextureScale через рефлексию
            var lightTextureScaleField = typeof(Renderer2DData).GetField("m_LightRenderTextureScale", BindingFlags.NonPublic | BindingFlags.Instance);
            if (lightTextureScaleField != null)
            {
                lightTextureScaleField.SetValue(renderer2DData, lightTextureScale);
                GameLogger.Log("SettingsApplier", $"Set LightRenderTextureScale to {lightTextureScale}");
            }
        }
    }
}

