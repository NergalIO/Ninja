using Ninja.Utils;

namespace Ninja.Core.Settings.Providers
{
    /// <summary>
    /// Реализация провайдера разрешений на основе утилиты Resolutions.
    /// </summary>
    public sealed class UnityResolutionProvider : IResolutionProvider
    {
        private Resolutions.ResolutionInfo[] _cachedResolutions;

        public (string displayName, string payload)[] GetResolutionItems()
        {
            if (_cachedResolutions == null)
            {
                _cachedResolutions = Resolutions.GetAvailableResolutions(prefer16x9: true);
            }

            var items = new (string, string)[_cachedResolutions.Length];
            for (int i = 0; i < _cachedResolutions.Length; i++)
            {
                var res = _cachedResolutions[i];
                string payload = res.RefreshRate > 0
                    ? $"{res.Width}x{res.Height}@{res.RefreshRate:F0}"
                    : $"{res.Width}x{res.Height}";
                items[i] = (res.DisplayName, payload);
            }

            return items;
        }

        public int FindResolutionIndex(int width, int height)
        {
            if (_cachedResolutions == null)
            {
                _cachedResolutions = Resolutions.GetAvailableResolutions(prefer16x9: true);
            }

            return Resolutions.FindResolutionIndex(_cachedResolutions, width, height);
        }

        public (int width, int height)? GetResolution(int index)
        {
            if (_cachedResolutions == null)
            {
                _cachedResolutions = Resolutions.GetAvailableResolutions(prefer16x9: true);
            }

            var resolution = Resolutions.GetResolution(_cachedResolutions, index);
            if (!resolution.HasValue)
                return null;

            return (resolution.Value.Width, resolution.Value.Height);
        }
    }
}
