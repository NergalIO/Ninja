using Ninja.Core.EventDriven;


namespace Ninja.Core.UI
{
    public readonly struct UIMenuOpenRequest: IEvent
    {
        public readonly string MenuId;
        public UIMenuOpenRequest(string menuId) => MenuId = menuId;
    }

    public readonly struct UIMenuOpened: IEvent
    {
        public readonly string MenuId;
        public UIMenuOpened(string menuId) => MenuId = menuId;
    }

    public readonly struct UIMenuCloseRequest : IEvent
    {
        public readonly string MenuId;
        public UIMenuCloseRequest(string menuId) => MenuId = menuId; 
    }

    public readonly struct UIMenuCloseAllRequest : IEvent
    {
    }

    public readonly struct UIMenuClosed : IEvent
    {
        public readonly string MenuId;
        public UIMenuClosed(string menuId) => MenuId = menuId; 
    }

    public readonly struct UIMenuToggleRequest : IEvent
    {
        public readonly string MenuId;
        public UIMenuToggleRequest(string menuId) => MenuId = menuId; 
    }

    public readonly struct UIMenuBackRequest : IEvent
    {
    }

    public readonly struct UIFocusChanged : IEvent
    {
        public readonly string Previous;
        public readonly string Current;
        public UIFocusChanged(string previous, string current)
        {
            Previous = previous;
            Current = current;
        }
    }
}