using Ninja.Core.EventDriven;
using Ninja.Core.GameManager;
using Ninja.Core.Scenes;
using Ninja.Core.UI;
using UnityEngine;

namespace Ninja.Menus.Pause
{
    public class GameplayQuitMenu : BaseMenu
    {
        public override void Start()
        {
            id = "GameplayQuitMenu";

            base.Start();
        }

        public void OnYesButton()
        {
            SceneLoaderFacade.LoadLevel("MenuScene");
        }

        public void OnNoButton()
        {
            EventController.Instance.Publish(new UIMenuCloseRequest(Id));
        }
    }
}