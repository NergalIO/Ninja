using Ninja.Core.EventDriven;
using Ninja.Core.GameManager;
using Ninja.Core.Input.Events;
using Ninja.Core.UI;
using Ninja.Gameplay.Events;
using UnityEngine;

namespace Ninja.Menus.Gameplay
{
    public sealed class GameplayUIEventLooker : MonoBehaviour
    {
        private SubscriptionToken _pauseToken;
        private SubscriptionToken _unpauseToken;
        private SubscriptionToken _winToken;
        private SubscriptionToken _loseToken;

        private bool _outcomeActive;

        private void Start()
        {
            if (!EventController.HasInstance)
            {
                EventController.WaitInitialized(Initialize);
                return;
            }

            Initialize();
        }

        private void Initialize()
        {
            _pauseToken = EventController.Instance.Subscribe<PauseEvent>(OnPauseEvent);
            _unpauseToken = EventController.Instance.Subscribe<UnpauseEvent>(OnUnpauseEvent);
            _winToken = EventController.Instance.Subscribe<PlayerWonEvent>(OnPlayerWon);
            _loseToken = EventController.Instance.Subscribe<PlayerLostEvent>(OnPlayerLost);
        }

        private void OnDestroy()
        {
            if (!EventController.HasInstance)
                return;

            EventController.Instance.Unsubscribe(_pauseToken);
            EventController.Instance.Unsubscribe(_unpauseToken);
            EventController.Instance.Unsubscribe(_winToken);
            EventController.Instance.Unsubscribe(_loseToken);
        }

        private void OnPauseEvent(PauseEvent ctx)
        {
            // Если уже показано Win/Lose — не открываем PauseMenu даже если где-то публикуется PauseEvent.
            if (_outcomeActive)
                return;

            EventController.Instance.Publish(new UIMenuOpenRequest("PauseMenu"));
        }

        private void OnUnpauseEvent(UnpauseEvent ctx)
        {
            // Win/Lose не должны закрываться обычным unpause.
            if (_outcomeActive)
                return;

            EventController.Instance.Publish(new UIMenuCloseAllRequest());
        }

        private void OnPlayerWon(PlayerWonEvent evt)
        {
            ShowOutcomeMenu(menuId: "WinMenu");
        }

        private void OnPlayerLost(PlayerLostEvent evt)
        {
            ShowOutcomeMenu(menuId: "LoseMenu");
        }

        private void ShowOutcomeMenu(string menuId)
        {
            _outcomeActive = true;

            // Пауза должна управляться GameManager'ом через PauseInputChanged.
            // GameManager опубликует PauseEvent, но мы его игнорируем когда outcomeActive=true,
            // чтобы не открылось PauseMenu.
            EventController.Instance.Publish(new PauseInputChanged(true));

            // Закрываем всё (например, если был открыт PauseMenu) и открываем нужное меню.
            EventController.Instance.Publish(new UIMenuCloseAllRequest());
            EventController.Instance.Publish(new UIMenuOpenRequest(menuId));
        }
    }
}