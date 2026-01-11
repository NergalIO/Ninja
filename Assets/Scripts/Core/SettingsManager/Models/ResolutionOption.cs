using System;

namespace Ninja.Core.Settings.Models
{
    /// <summary>
    /// Опция разрешения экрана.
    /// </summary>
    public readonly struct ResolutionOption : IEquatable<ResolutionOption>
    {
        public readonly int Width;
        public readonly int Height;
        public readonly int RefreshRate;

        public ResolutionOption(int width, int height, int refreshRate = 60)
        {
            Width = width;
            Height = height;
            RefreshRate = refreshRate;
        }

        public bool Equals(ResolutionOption other)
        {
            return Width == other.Width && Height == other.Height && RefreshRate == other.RefreshRate;
        }

        public override bool Equals(object obj)
        {
            return obj is ResolutionOption other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(Width, Height, RefreshRate);
        }
    }
}

