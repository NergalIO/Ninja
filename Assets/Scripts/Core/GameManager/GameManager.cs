using UnityEngine;
using UnityEngine.SceneManagement;
using Ninja.Utils;
using Ninja.Core.EventDriven;
using Ninja.Core.Scenes.Events;
using Ninja.Core.UI;
using Ninja.Core.Input.Events;


namespace Ninja.Core.GameManager
{
    public class GameManager : PersistentSingletone<GameManager>
    {
        [Header("Scene Names")]
        [SerializeField] private string loadingSceneName = "LoadingScene";
        [SerializeField] private string menuSceneName = "MenuScene";

        [Header("Preferences")]
        [SerializeField] private GameState gameState = GameState.Loading;
        [SerializeField] private bool isPaused = false;

        [Header("Logging Settings")]
        [SerializeField] private bool enableLogging = false;

        // Variables
        private float _prevTimeScale;
        private GameState _stateBeforePause = GameState.Gameplay;

        // Event tokens
        private SubscriptionToken _pauseInputToken;
        private SubscriptionToken _sceneLoadRequestedToken;
        private SubscriptionToken _menuOpenedToken;
        private SubscriptionToken _menuClosedToken;

        public GameState CurrentState => gameState;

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
                SubscribeToEvents();
                // Определяем начальное состояние на основе текущей сцены
                UpdateGameStateFromScene();
            }
        }

        protected override void OnSingletonDestroyed()
        {
            UnsubscribeFromEvents();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            base.OnSingletonDestroyed();
        }

        private void SubscribeToEvents()
        {
            _pauseInputToken = EventController.Instance.Subscribe<PauseInputChanged>(OnPauseInputChanged);
            _sceneLoadRequestedToken = EventController.Instance.Subscribe<SceneLoadRequested>(OnSceneLoadRequested);
            _menuOpenedToken = EventController.Instance.Subscribe<UIMenuOpened>(OnMenuOpened);
            _menuClosedToken = EventController.Instance.Subscribe<UIMenuClosed>(OnMenuClosed);
            
            SceneManager.sceneLoaded += OnSceneLoaded;
            
            GameLogger.Log(this.name, "Subscribed to events!", enableLogging);
        }

        private void UnsubscribeFromEvents()
        {
            if (!EventController.HasInstance)
                return;

            EventController.Instance.Unsubscribe(_pauseInputToken);
            EventController.Instance.Unsubscribe(_sceneLoadRequestedToken);
            EventController.Instance.Unsubscribe(_menuOpenedToken);
            EventController.Instance.Unsubscribe(_menuClosedToken);
            
            GameLogger.Log(this.name, "Unsubscribed from events!", enableLogging);
        }

        private void OnSceneLoadRequested(SceneLoadRequested evt)
        {
            if (evt.Request == null)
                return;

            // Устанавливаем состояние Loading при любой загрузке сцены
            SetGameState(GameState.Loading);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            UpdateGameStateFromScene();
        }

        private void UpdateGameStateFromScene()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene == null)
                return;

            string sceneName = activeScene.name;
            GameState newState = DetermineGameStateFromSceneName(sceneName);

            // Не меняем состояние на Menu из Gameplay, если мы в паузе
            // PauseMenu обработает это через OnMenuOpened
            if (newState == GameState.Menu && isPaused && gameState == GameState.Gameplay)
            {
                // Остаемся в Gameplay, PauseMenu уже установит Menu через OnMenuOpened
                return;
            }

            SetGameState(newState);
        }

        private GameState DetermineGameStateFromSceneName(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
                return gameState;

            // Проверяем на LoadingScene
            if (sceneName.Contains(loadingSceneName) || sceneName == loadingSceneName)
            {
                return GameState.Loading;
            }

            // Проверяем на MenuScene
            if (sceneName.Contains(menuSceneName) || sceneName == menuSceneName)
            {
                return GameState.Menu;
            }

            // Все остальные сцены считаются игровыми (Level1, Level2 и т.д.)
            return GameState.Gameplay;
        }

        private void OnMenuOpened(UIMenuOpened evt)
        {
            // Если открывается PauseMenu, переключаемся в Menu state
            if (evt.MenuId == "PauseMenu" && gameState == GameState.Gameplay)
            {
                _stateBeforePause = gameState;
                SetGameState(GameState.Menu);
            }
        }

        private void OnMenuClosed(UIMenuClosed evt)
        {
            // Если закрывается PauseMenu и мы были в Gameplay, возвращаемся в Gameplay
            if (evt.MenuId == "PauseMenu" && gameState == GameState.Menu && _stateBeforePause == GameState.Gameplay)
            {
                SetGameState(GameState.Gameplay);
            }
        }

        private void SetGameState(GameState newState)
        {
            if (gameState == newState)
                return;

            gameState = newState;

            if (newState == GameState.Loading && isPaused)
            {
                // Если мы в паузе, снимаем паузу при переходе в Loading
                UnpauseGame();
            }
            GameLogger.Log(this.name, $"Game state changed to {gameState}!", enableLogging);
            EventController.Instance.Publish(new GameStateChangeEvent(gameState));
        }

        private void OnPauseInputChanged(PauseInputChanged ctx)
        {
            if (isPaused)
            {
                UnpauseGame();
            }
            else
            {
                PauseGame();
            }
        }

        private void PauseGame()
        {
            isPaused = true;
            _prevTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            EventController.Instance.Publish(new PauseEvent());
            GameLogger.Log(this.name, "Paused game!", enableLogging);
        }

        private void UnpauseGame()
        {
            isPaused = false;
            Time.timeScale = _prevTimeScale;
            EventController.Instance.Publish(new UnpauseEvent());
            GameLogger.Log(this.name, "Unpaused game!", enableLogging);
        }
    }
}