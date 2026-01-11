using Ninja.Core.UI.Models;
using UnityEngine;


namespace Ninja.Core.UI
{
    public interface IBaseMenu
    {
        string Id { get; }
        MenuState State { get; }
        bool IsFocusable { get; }
        int Priority { get; }
        bool HandlesBack { get; }

        void SetFocus(bool focused);
        void Open();
        void Close();
        void OnBack();
    }
}