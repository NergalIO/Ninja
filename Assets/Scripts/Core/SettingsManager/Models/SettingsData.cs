using System;
using UnityEngine;

namespace Ninja.Core.Settings.Models
{
    /// <summary>
    /// Полный набор настроек игры.
    /// </summary>
    [Serializable]
    public sealed class SettingsData
    {
        [SerializeField] public MainSettings Main = new();
        [SerializeField] public GraphicsSettings Graphics = new();
        [SerializeField] public AudioSettings Audio = new();
        [SerializeField] public InputBindsSettings InputBinds = new();

        public SettingsData Clone()
        {
            return new SettingsData
            {
                Main = Main?.Clone() ?? new MainSettings(),
                Graphics = Graphics?.Clone() ?? new GraphicsSettings(),
                Audio = Audio?.Clone() ?? new AudioSettings(),
                InputBinds = InputBinds?.Clone() ?? new InputBindsSettings()
            };
        }

        public static SettingsData CreateDefault()
        {
            var screen = UnityEngine.Screen.currentResolution;
            return new SettingsData
            {
                Main = new MainSettings
                {
                    Width = screen.width,
                    Height = screen.height,
                    FullscreenMode = FullScreenMode.FullScreenWindow,
                    TargetFramerate = -1,
                    VSyncEnabled = true,
                    LanguageCode = "en"
                },
                Graphics = new GraphicsSettings(),
                Audio = new AudioSettings(),
                InputBinds = new InputBindsSettings()
            };
        }
    }
}

