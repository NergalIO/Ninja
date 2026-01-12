using Ninja.Core.Scenes;
using Ninja.Menus;
using UnityEngine.SceneManagement;

namespace Ninja.Menus.Gameplay
{
    /// <summary>
    /// Minimal lose menu. Needs a UI prefab/scene object registered in UIController with id = "LoseMenu".
    /// </summary>
    public sealed class LoseMenu : BaseMenu
    {
        public override void Start()
        {
            id = "LoseMenu";
            base.Start();
        }

        public void OnPlayAgainButton()
        {
            SceneLoaderFacade.LoadLevel(SceneManager.GetActiveScene().name);
        }

        public void OnQuitButton()
        {
            SceneLoaderFacade.LoadLevel("MenuScene");
        }
    }
}

