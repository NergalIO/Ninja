namespace Ninja.Gameplay.VFX
{
    /// <summary>
    /// Реализуйте на Enemy (или другом объекте), чтобы получать событие попадания "звуковой частицы".
    /// </summary>
    public interface ISoundWaveReceiver
    {
        void OnSoundWaveHit(in SoundWaveHitInfo hit);
    }
}

