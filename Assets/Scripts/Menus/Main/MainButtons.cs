using UnityEngine;
using Ninja.Core.EventDriven;
using Ninja.Core.UI;

namespace Ninja.Menus.Main
{
    public class MainButtons : MonoBehaviour
    {
        public void OnPlayButton()
        {
            EventController.Instance.Publish(new UIMenuOpenRequest("LevelSelectionMenu"));
        }

        public void OnSettingsButton()
        {
            EventController.Instance.Publish(new UIMenuOpenRequest("SettingsMenu"));
        }

        public void OnQuitButton()
        {
            EventController.Instance.Publish(new UIMenuOpenRequest("QuitMenu"));
        }
    }
}