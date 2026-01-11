using Ninja.Core.Audio;
using Ninja.Core.Audio.Models;
using Ninja.Core.EventDriven;
using Ninja.Core.UI;
using Ninja.Core.UI.Models;
using Ninja.Utils;
using UnityEngine;

namespace Ninja.Menus
{
    public abstract class BaseMenu : MonoBehaviour, IBaseMenu
    {
        // Inspector fields
        [Header("Menu Settings")]
        [SerializeField] protected string id;
        [SerializeField] protected MenuState state = MenuState.Closed;
        [SerializeField] protected bool isFocusable = true;
        [SerializeField] protected bool handlesBack = true;
        [SerializeField] protected int priority = 1;

        // Protected fields
        protected bool isFocused;

        // Public fields
        public string Id => id;
        public MenuState State => state;
        public bool IsFocusable => isFocusable;
        public int Priority => priority;
        public bool HandlesBack => handlesBack;

        public virtual void Start()
        {
            if (state == MenuState.Closed)
                Close();
            else
                Open();
        }

        public virtual void SetFocus(bool focused)
        {
            isFocused = focused;
        }

        public virtual void Open()
        {
            AudioFacade.Play(AudioId.Ui_Click);
            state = MenuState.Opened;
            gameObject.SetActive(true);
        }
        public virtual void Close()
        {
            AudioFacade.Play(AudioId.Ui_Back);
            state = MenuState.Closed;
            gameObject.SetActive(false);
        }
        public virtual void OnBack()
        {
            if (!isFocused)
                return;
            Close();
        }
    }
}