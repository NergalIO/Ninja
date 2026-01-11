using System.Collections.Generic;
using Ninja.Core.Audio;
using Ninja.Core.Scenes;
using Ninja.Menus.Main.Models;
using Ninja.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace Ninja.Menus.Main
{
    /// <summary>
    /// Меню выбора уровня.
    /// </summary>
    public class LevelSelectMenu : BaseMenu
    {
        [Header("References")]
        [SerializeField] private LevelCatalog levelCatalog;
        [SerializeField] private Transform levelButtonsContainer;
        [SerializeField] private GameObject levelButtonPrefab;

        [Header("Settings")]
        [SerializeField] private bool enableLogging = false;

        private readonly List<GameObject> _instantiatedButtons = new();

        public override void Start()
        {
            id = "LevelSelectionMenu";
            base.Start();
        }

        public override void Open()
        {
            base.Open();
            PopulateLevelButtons();
        }

        public override void Close()
        {
            ClearLevelButtons();
            base.Close();
        }

        private void PopulateLevelButtons()
        {
            ClearLevelButtons();

            if (levelCatalog == null)
            {
                GameLogger.Warning(this.name, "LevelCatalog is not assigned", enableLogging);
                return;
            }

            if (levelButtonsContainer == null)
            {
                GameLogger.Warning(this.name, "Level buttons container is not assigned", enableLogging);
                return;
            }

            if (levelButtonPrefab == null)
            {
                GameLogger.Warning(this.name, "Level button prefab is not assigned", enableLogging);
                return;
            }

            foreach (var level in levelCatalog.Levels)
            {
                if (level == null)
                    continue;

                GameObject buttonObj = Instantiate(levelButtonPrefab, levelButtonsContainer);

                LevelView levelView = buttonObj.GetComponent<LevelView>();
                if (levelView == null)
                {
                    Destroy(buttonObj);
                    continue;
                }
                _instantiatedButtons.Add(buttonObj);

                levelView.Inject(level, OnLevelButtonClicked);
            }
        }

        private void ClearLevelButtons()
        {
            foreach (var button in _instantiatedButtons)
            {
                if (button != null)
                {
                    Destroy(button);
                }
            }
            _instantiatedButtons.Clear();
        }

        private void OnLevelButtonClicked(LevelDefinition level)
        {
            if (level == null || level.Locked)
                return;

            if (string.IsNullOrEmpty(level.SceneName))
            {
                GameLogger.Warning(this.name, $"Level {level.LevelId} has no scene name", enableLogging);
                return;
            }

            GameLogger.Log(this.name, $"Loading level: {level.DisplayName} ({level.SceneName})", enableLogging);
            AudioFacade.StopAll(0.1f);
            SceneLoaderFacade.LoadLevel(level);
        }
    }
}
