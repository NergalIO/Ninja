namespace Core.Input.Models
{
    /// <summary>
    /// Целевой объект для перепривязки клавиш.
    /// </summary>
    public readonly struct RebindTarget
    {
        public readonly string ActionMap;
        public readonly string ActionName;
        public readonly int BindingIndex;

        public RebindTarget(string actionMap, string actionName, int bindingIndex)
        {
            ActionMap = actionMap;
            ActionName = actionName;
            BindingIndex = bindingIndex;
        }

        public override string ToString()
        {
            return $"{ActionMap}/{ActionName}[{BindingIndex}]";
        }
    }
}
