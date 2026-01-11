using Ninja.Core.EventDriven;
using Ninja.Core.Input.Events;
using Ninja.Utils;
using UnityEngine;


namespace Ninja.Core.UI
{
    class InputUIBridge
    {
        private SubscriptionToken _backToken;
        public bool Initialized { get; private set; } = false;

        public void Initialize()
        {
            if (!EventController.HasInstance)
            {
                GameLogger.Log(this.GetType().Name, "EventController not initialized, waiting for initialization");
                EventController.WaitInitialized(Initialize);
                return;
            }
            _backToken = EventController.Instance.Subscribe<BackPressed>(OnBackPressed);
        }

        public void Dispose()
        {
            if (!EventController.HasInstance)
            {
                return;
            }
            EventController.Instance.Unsubscribe(_backToken);
        }

        private void OnBackPressed(BackPressed ctx)
        {
            GameLogger.Log(this.GetType().Name, "OnBackPressed");
            if (!EventController.HasInstance)
            {
                GameLogger.Log(this.GetType().Name, "EventController not initialized, skipping back request");
                return;
            }
            GameLogger.Log(this.GetType().Name, "Publishing back request");
            EventController.Instance.Publish(new UIMenuBackRequest());
        }
    }
}