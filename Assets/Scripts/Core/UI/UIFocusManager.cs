using System.Collections.Generic;
using System.Linq;
using Ninja.Core.UI.Models;

namespace Ninja.Core.UI
{
    public sealed class UIFocusManager
    {
        public string DetermineFocus(IEnumerable<IBaseMenu> menus)
        {
            var focusableMenus = menus
                .Where(m => m.State == MenuState.Opened && m.IsFocusable)
                .OrderByDescending(m => m.Priority)
                .ToList();

            if (focusableMenus.Count == 0)
            {
                return null;
            }

            return focusableMenus[0].Id;
        }

        public void ApplyFocus(string newFocus, IEnumerable<IBaseMenu> menus)
        {
            foreach (var menu in menus)
            {
                bool shouldHaveFocus = menu.Id == newFocus && menu.IsFocusable && menu.State == MenuState.Opened;
                menu.SetFocus(shouldHaveFocus);
            }
        }
    }
}