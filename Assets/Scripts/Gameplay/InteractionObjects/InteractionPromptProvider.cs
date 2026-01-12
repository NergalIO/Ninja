using System;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.SocialPlatforms;

namespace Ninja.Gameplay.InteractionObjects
{
    /// <summary>
    /// Single responsibility: provide localized interaction prompt string.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class InteractionPromptProvider : MonoBehaviour
    {
        [SerializeField] private LocalizedString interactionPrompt = new() { TableReference = "UI", TableEntryReference = "interaction" };
        [SerializeField] private string fallbackPrompt = "Взаимодействовать";

        private LocalizedString _defaultPrompt;
        public Action onPromptUpdate;

        public void Awake()
        {
            _defaultPrompt = interactionPrompt;
        }

        public string GetPrompt()
        {
            if (interactionPrompt.IsEmpty)
                return fallbackPrompt;

            return interactionPrompt.GetLocalizedString();
        }

        public void SetNewEntry(LocalizedString localizedString)
        {
            interactionPrompt = localizedString;
            onPromptUpdate?.Invoke();
        }

        public void SetNewEntry(LocalizedString localizedString, float duration)
        {
            SetNewEntry(localizedString);
            CancelInvoke(nameof(ResetToDefault));
            Invoke(nameof(ResetToDefault), duration);
        }

        public void ResetToDefault()
        {
            SetNewEntry(_defaultPrompt);
        }
    }
}

