using Ninja.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;


namespace Ninja.UI
{
    [RequireComponent(typeof(Button))]
    [RequireComponent(typeof(TMP_Text))]
    public class ButtonColorController : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [Header("Components")]
        [SerializeField] private TMP_Text text;
        [SerializeField] private Button button;

        [Header("Logging Settings")]
        [SerializeField] private bool enableLogging = false;

        public void Awake()
        {
            if (button == null && !TryFindButton())
            {
                GameLogger.Warning(this.name, "Not found button component!", enableLogging);
            }

            if (text == null && !TryFindTmpText())
            {
                GameLogger.Warning(this.name, "Not found TMP_Text component!", enableLogging);
            }

            if (!button.interactable)
            {
                text.color = button.colors.disabledColor;
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (text != null && button != null && button.interactable)
            {
                text.color = button.colors.highlightedColor;
            }
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (text != null && button != null)
            {
                text.color = button.colors.normalColor;
            }
        }

        private bool TryFindButton()
        {
            if (button == null)
            {
                button = GetComponent<Button>();
            }
            return button != null;
        }

        private bool TryFindTmpText()
        {
            if (text == null)
            {
                text = GetComponent<TMP_Text>();
            }
            return text != null;
        }
    }
}