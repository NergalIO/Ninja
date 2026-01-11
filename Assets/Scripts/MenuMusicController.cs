using Ninja.Core.Audio;
using Ninja.Core.Audio.Models;
using Ninja.Core.EventDriven;
using Ninja.Utils;
using UnityEngine;


namespace Ninja
{
  public sealed class MenuMusicController : MonoBehaviour
  {
    [SerializeField] private AudioId musicId = AudioId.Music_Menu;
    [SerializeField] private bool enableLogging = false;

    private void Start()
    {

      StartCoroutine(WaitAndPlayMusic());
    }

    private System.Collections.IEnumerator WaitAndPlayMusic()
    {
      // Ждем инициализации AudioManager
      while (!AudioManager.HasInstance || !AudioManager.IsInitialized)
      {
        yield return null;
      }

      // Дополнительная задержка на один кадр, чтобы убедиться, что подписки выполнены
      yield return null;

      if (musicId == AudioId.None)
      {
        GameLogger.Warning(this.name, "MusicId is None, cannot play music", enableLogging);
        yield break;
      }

      GameLogger.Log(this.name, $"Playing music: {musicId}", enableLogging);
      AudioFacade.Play(musicId, AudioPlayMode.Loop);
    }

    private void OnDestroy()
    {
      if (AudioManager.HasInstance && AudioManager.IsInitialized)
      {
        GameLogger.Log(this.name, $"Stopping music: {musicId}", enableLogging);
        AudioFacade.Stop(musicId);
      }
    }
  }

}
