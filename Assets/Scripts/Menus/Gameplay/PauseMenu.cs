using Ninja.Core.EventDriven;
using Ninja.Core.GameManager;
using Ninja.Core.Input.Events;
using Ninja.Core.UI;
using Ninja.Utils;


namespace Ninja.Menus.Gameplay
{
    public sealed class PauseMenu : BaseMenu
    {

        public override void Start()    
        {
            id = "PauseMenu";

            base.Start();
        }

        public override void Close()
        {
            base.Close();

            EventController.Instance.Publish(new PauseInputChanged(false));
        }

        #region Menu Functions

        public void OnQuitButton()
        {
            if (!EventController.HasInstance)
            {
                GameLogger.Error(this.name, "UIController has not instance, skipping disable PauseMenu!");
            }
            EventController.Instance.Publish(new UIMenuOpenRequest("GameplayQuitMenu"));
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