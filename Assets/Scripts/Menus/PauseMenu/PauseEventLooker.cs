using Ninja.Core.EventDriven;
using Ninja.Core.GameManager;
using Ninja.Core.UI;
using UnityEngine;

namespace Ninja.Menus.Pause
{
    public sealed class PauseEventLooker : MonoBehaviour
    {
        private SubscriptionToken _pauseToken;
        private SubscriptionToken _unpauseToken;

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
        }

        private void OnDestroy()
        {
            if (!EventController.HasInstance)
                return;

            EventController.Instance.Unsubscribe(_pauseToken);
            EventController.Instance.Unsubscribe(_unpauseToken);
        }

        private void OnPauseEvent(PauseEvent ctx)
        {
            EventController.Instance.Publish(new UIMenuOpenRequest("PauseMenu"));
        }

        private void OnUnpauseEvent(UnpauseEvent ctx)
        {
            EventController.Instance.Publish(new UIMenuCloseAllRequest());
        }
    }
}