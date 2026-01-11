using System;
using Ninja.Menus.Main.Models;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ninja.Menus.Main
{
    [RequireComponent(typeof(Button))]
    public sealed class LevelView : MonoBehaviour
    {
        [Header("Properties")]
        [SerializeField] private LevelDefinition levelDefinition;
        [SerializeField] private Sprite defaultPreview;

        [Header("UI References")]
        [SerializeField] private TMP_Text displayName;
        [SerializeField] private Image preview;
        [SerializeField] private GameObject locked;

        private Action<LevelDefinition> _callback;
        
        public void Inject(LevelDefinition level, Action<LevelDefinition> callback)
        {
            levelDefinition = level;
            _callback = callback;

            UpdateUI();
        }

        private void UpdateUI()
        {
            displayName.text = levelDefinition.DisplayName ?? "Unknown level";
            preview.sprite = levelDefinition.Preview ?? defaultPreview;
            locked.SetActive(levelDefinition.Locked);
            GetComponent<Button>().interactable = !levelDefinition.Locked;
        }

        public void OnLevelClicked()
        {
            _callback(levelDefinition);
        }
    }
}