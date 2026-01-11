using UnityEngine;
using Ninja.Utils;
using Ninja.Core.EventDriven;


namespace Ninja.Core.GameManager
{
    enum GameState
    {
        Menu,
        Gameplay
    }
    public class GameManager : PersistentSingletone<GameManager>
    {
        [Header("Preferences")]
        [SerializeField] private GameState gameState = GameState.Menu;
        [SerializeField] private bool isPaused = false;

        [Header("Logging Settings")]
        [SerializeField] private bool enableLogging = false;

        // Variables
        private float _prevTimeScale;

        // Event tokens
        private SubscriptionToken _pauseToken;
        private SubscriptionToken _unpauseToken;

        protected override void OnSingletonInitialize()
        {
            base.OnSingletonAwake();

            if (!EventController.HasInstance)
            {
                GameLogger.Error(this.name, "EventController has not instance, waiting initialization!", enableLogging);
                EventController.WaitInitialized(OnSingletonInitialize);
            }
            else
            {
                _pauseToken = EventController.Instance.Subscribe<PauseEvent>(OnPauseGame);
                _unpauseToken = EventController.Instance.Subscribe<UnpauseEvent>(OnUnpauseGame);
                GameLogger.Log(this.name, "Subscribed to events!", enableLogging);
            }
        }

        protected override void OnSingletonDestroyed()
        {
            if (EventController.HasInstance)
            {
                EventController.Instance.Unsubscribe(_pauseToken);
                EventController.Instance.Unsubscribe(_unpauseToken);
                GameLogger.Log(this.name, "Unsubscribed from events!", enableLogging);
            }
            base.OnSingletonDestroyed();
        }

        private void OnPauseGame(PauseEvent ctx)
        {
            if (!isPaused)
                isPaused = true;

            _prevTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            GameLogger.Log(this.name, "Paused game!", enableLogging);
        }

        private void OnUnpauseGame(UnpauseEvent ctx)
        {
            if (isPaused)
                isPaused = false;

            Time.timeScale = _prevTimeScale;
            GameLogger.Log(this.name, "Unpaused game!", enableLogging);
        }
    }
}