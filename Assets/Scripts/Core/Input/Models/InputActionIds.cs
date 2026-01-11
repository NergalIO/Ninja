namespace Core.Input.Models
{
    /// <summary>
    /// Константы для идентификаторов действий и карт действий ввода.
    /// </summary>
    public static class InputActionIds
    {
        // Action Maps
        public const string ActionMap_Gameplay = "Gameplay";
        public const string ActionMap_UI = "UI";

        // Gameplay Actions
        public const string Move = "Move";
        public const string Look = "Look";
        public const string Interact = "Interact";
        public const string Crouch = "Crouch";
        public const string Run = "Run";
        public const string Pause = "Pause";

        // UI Actions
        public const string Navigate = "Navigate";
        public const string Submit = "Submit";
        public const string Cancel = "Cancel";
        public const string Point = "Point";
        public const string Click = "Click";
        public const string RightClick = "RightClick";
        public const string MiddleClick = "MiddleClick";
        public const string ScrollWheel = "ScrollWheel";
        public const string TrackedDevicePosition = "TrackedDevicePosition";
        public const string TrackedDeviceOrientation = "TrackedDeviceOrientation";
        public const string Back = "Back";
    }
}
