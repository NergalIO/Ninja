using System.Collections.Generic;
using Ninja.Utils;
using UnityEngine;

namespace Ninja.Core.UI
{
    public sealed class UIMenuRegistry
    {
        private readonly Dictionary<string, IBaseMenu> _menus = new();

        public IEnumerable<IBaseMenu> All => _menus.Values;

        public void BuildFromRoot(Transform root)
        {
            _menus.Clear();
            var menus = root.GetComponentsInChildren<IBaseMenu>(true);

            foreach (var menu in menus)
            {
                if (_menus.ContainsKey(menu.Id))
                {
                    GameLogger.Error("MenuRegistry", $"Duplicate MenuId {menu.Id} found. Menu registry may be inconsistent.");
                    continue;
                }
                _menus[menu.Id] = menu;
            }
        }
        public bool TryGet(string id, out IBaseMenu menu)
        {
            return _menus.TryGetValue(id, out menu);
        }
    }
}