using Ninja.Core.Audio;
using Ninja.Core.EventDriven;
using Ninja.Core.GameManager;
using Ninja.Core.UI;
using UnityEngine;

namespace Ninja.Menus
{
    public class QuitMenu : BaseMenu
    {
        public override void Start()
        {
            id = "QuitMenu";

            base.Start();
        }


        public void OnYesButton()
        {
            AudioFacade.StopAll(0.1f);
            Application.Quit();
        }

        public void OnNoButton()
        {
            EventController.Instance.Publish(new UIMenuCloseRequest(Id));
        }
    }
}