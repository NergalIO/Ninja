using Ninja.Core.EventDriven;
using Ninja.Core.GameManager;
using Ninja.Core.UI;
using Ninja.Utils;


namespace Ninja.Menus
{
    public sealed class PauseMenu : BaseMenu
    {
        #region Initialization Menu
        private SubscriptionToken _onPause;
        private SubscriptionToken _onUnpause;

        public override void Start()    
        {
            id = "PauseMenu";

            if (!EventController.HasInstance)
                EventController.WaitInitialized(Initialize);
            else
                Initialize();

            base.Start();
        }

        private void Initialize()
        {
            _onPause = EventController.Instance.Subscribe<PauseEvent>(OnPauseEvent);
            _onUnpause = EventController.Instance.Subscribe<UnpauseEvent>(OnUnpauseEvent);
        }

        public void OnDestroy()
        {
            if (!EventController.HasInstance)
                return;
            EventController.Instance.Unsubscribe(_onPause);
            EventController.Instance.Unsubscribe(_onUnpause);
        }

        private void OnPauseEvent(PauseEvent ctx)
        {
            if (!UIController.HasInstance)
            {
                GameLogger.Error(this.name, "UIController has not instance, skipping enable PauseMenu!");
            }
            EventController.Instance.Publish(new UIMenuOpenRequest(id));
        }

        private void OnUnpauseEvent(UnpauseEvent ctx)
        {
            OnResumeButton();
        }
        #endregion

        #region Menu Functions

        public void OnQuitButton()
        {
            if (!EventController.HasInstance)
            {
                GameLogger.Error(this.name, "UIController has not instance, skipping disable PauseMenu!");
            }
            EventController.Instance.Publish(new UIMenuOpenRequest("QuitMenu"));
        }

        public void OnSettingButton()
        {
            if (!EventController.HasInstance)
            {
                GameLogger.Error(this.name, "UIController has not instance, skipping disable PauseMenu!");
            }
            EventController.Instance.Publish(new UIMenuOpenRequest("SettingsMenu"));
        }

        public void OnResumeButton()
        {
            if (!EventController.HasInstance)
            {
                GameLogger.Error(this.name, "UIController has not instance, skipping disable PauseMenu!");
            }
            EventController.Instance.Publish(new UIMenuCloseRequest(id));
        }

        #endregion
    }
}