using Ninja.Core.EventDriven;
using Ninja.Core.Loader;
using Ninja.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


namespace Ninja.Core.Scenes
{
    /// <summary>
    /// UI контроллер сцены загрузки для загрузки уровней.
    /// Отвечает только за отображение прогресса загрузки.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SceneLoadingController : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private Slider progressBar;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text percentText;

        [Header("Settings")]
        [SerializeField] private bool enableLogging = false;

        private SubscriptionToken? _stepStartedToken;
        private SubscriptionToken? _progressUpdatedToken;
        private SubscriptionToken? _completedToken;
        private SubscriptionToken? _failedToken;

        private string _currentStepName = string.Empty;

        private void OnEnable()
        {
            SubscribeToEvents();
        }

        private void OnDisable()
        {
            UnsubscribeFromEvents();
        }

        private void Start()
        {
            if (progressBar != null)
            {
                progressBar.value = 0f;
            }

            UpdateStatusText("Preparing...");
            UpdatePercentText(0f);
        }

        private void SubscribeToEvents()
        {
            if (!EventController.HasInstance)
            {
                EventController.WaitInitialized(SubscribeToEvents);
                return;
            }

            _stepStartedToken = EventController.Instance.Subscribe<LoaderStepStarted>(OnStepStarted);
            _progressUpdatedToken = EventController.Instance.Subscribe<LoaderProgressUpdated>(OnProgressUpdated);
            _completedToken = EventController.Instance.Subscribe<LoaderCompleted>(OnCompleted);
            _failedToken = EventController.Instance.Subscribe<LoaderFailed>(OnFailed);
        }

        private void UnsubscribeFromEvents()
        {
            if (!EventController.HasInstance)
                return;

            if (_stepStartedToken.HasValue)
            {
                EventController.Instance.Unsubscribe(_stepStartedToken.Value);
                _stepStartedToken = null;
            }

            if (_progressUpdatedToken.HasValue)
            {
                EventController.Instance.Unsubscribe(_progressUpdatedToken.Value);
                _progressUpdatedToken = null;
            }

            if (_completedToken.HasValue)
            {
                EventController.Instance.Unsubscribe(_completedToken.Value);
                _completedToken = null;
            }

            if (_failedToken.HasValue)
            {
                EventController.Instance.Unsubscribe(_failedToken.Value);
                _failedToken = null;
            }
        }

        private void OnStepStarted(LoaderStepStarted evt)
        {
            // Обрабатываем только события с requestId (это события SceneLoader)
            if (!evt.RequestId.HasValue)
                return;

            _currentStepName = evt.StepName;
            UpdateStatusText(evt.StepName);
            GameLogger.Log(this.name, $"Step started: {evt.StepName}", enableLogging);
        }

        private void OnProgressUpdated(LoaderProgressUpdated evt)
        {
            // Обрабатываем только события с requestId (это события SceneLoader)
            if (!evt.RequestId.HasValue)
                return;

            if (progressBar != null)
            {
                progressBar.value = evt.TotalProgress;
            }

            UpdatePercentText(evt.TotalProgress);

            if (!string.IsNullOrEmpty(evt.CurrentStepName) && evt.CurrentStepName != _currentStepName)
            {
                _currentStepName = evt.CurrentStepName;
                UpdateStatusText(evt.CurrentStepName);
            }
        }

        private void OnCompleted(LoaderCompleted evt)
        {
            // Обрабатываем только события с requestId (это события SceneLoader)
            if (!evt.RequestId.HasValue)
                return;

            UpdateStatusText("Loading completed!");
            UpdatePercentText(1f);
            if (progressBar != null)
            {
                progressBar.value = 1f;
            }
            GameLogger.Log(this.name, "Scene loading completed", enableLogging);
        }

        private void OnFailed(LoaderFailed evt)
        {
            // Обрабатываем только события с requestId (это события SceneLoader)
            if (!evt.RequestId.HasValue)
                return;

            string errorMessage = $"Failed to load scene: {evt.ErrorMessage}";
            UpdateStatusText(errorMessage);
            GameLogger.Error(this.name, errorMessage, enableLogging);
        }

        private void UpdateStatusText(string text)
        {
            if (statusText != null)
            {
                statusText.text = text ?? string.Empty;
            }
        }

        private void UpdatePercentText(float progress)
        {
            if (percentText != null)
            {
                percentText.text = $"{Mathf.RoundToInt(progress * 100)}%";
            }
        }
    }
}
