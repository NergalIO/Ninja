namespace Ninja.Core.Audio.Models
{
    public readonly struct AudioFade
    {
        public readonly float FadeInSeconds;
        public readonly float FadeOutSeconds;

        public AudioFade(float fadeInSeconds = 0f, float fadeOutSeconds = 0f)
        {
            FadeInSeconds = fadeInSeconds;
            FadeOutSeconds = fadeOutSeconds;
        }
    }
}
