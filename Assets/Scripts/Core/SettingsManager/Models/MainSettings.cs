using System;
using UnityEngine;

namespace Ninja.Core.Settings.Models
{
    /// <summary>
    /// Настройки экрана и разрешения.
    /// </summary>
    [Serializable]
    public sealed class MainSettings
    {
        [SerializeField] public int Width;
        [SerializeField] public int Height;
        [SerializeField] public FullScreenMode FullscreenMode;
        [SerializeField] public int TargetFramerate;
        [SerializeField] public bool VSyncEnabled;
        [SerializeField] public string LanguageCode = string.Empty;

        public MainSettings Clone()
        {
            return new MainSettings
            {
                Width = Width,
                Height = Height,
                FullscreenMode = FullscreenMode,
                TargetFramerate = TargetFramerate,
                VSyncEnabled = VSyncEnabled,
                LanguageCode = LanguageCode
            };
        }
    }
}

