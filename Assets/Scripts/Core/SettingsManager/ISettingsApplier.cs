using Ninja.Core.Settings.Models;
using UnityEngine.Rendering.Universal;

namespace Ninja.Core.Settings
{
    /// <summary>
    /// Интерфейс для применения настроек к Unity.
    /// </summary>
    public interface ISettingsApplier
    {
        public UniversalRenderPipelineAsset PipelineAsset { get; set; }
        void Apply(SettingsData data);
    }
}

