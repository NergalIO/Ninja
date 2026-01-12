using Ninja.Core.Scenes;
using Ninja.Menus;
using UnityEngine.SceneManagement;

namespace Ninja.Menus.Gameplay
{
    /// <summary>
    /// Minimal win menu. Needs a UI prefab/scene object registered in UIController with id = "WinMenu".
    /// </summary>
    public sealed class WinMenu : BaseMenu
    {
        public override void Start()
        {
            id = "WinMenu";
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

