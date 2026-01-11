using System;
using UnityEngine;
using Universal = UnityEngine.Rendering.Universal;

namespace Ninja.Core.Settings.Models
{
    /// <summary>
    /// Настройки графики для URP2D (качество теней и сглаживание).
    /// </summary>
    [Serializable]
    public sealed class GraphicsSettings
    {
        [SerializeField] public Universal.ShadowQuality ShadowQuality = Universal.ShadowQuality.SoftShadows;
        [SerializeField] public Universal.SoftShadowQuality SoftShadowQuality = Universal.SoftShadowQuality.Medium;

        public GraphicsSettings Clone()
        {
            return new GraphicsSettings
            {
                ShadowQuality = ShadowQuality,
                SoftShadowQuality = SoftShadowQuality
            };
        }
    }
}

