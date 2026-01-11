using Ninja.Core.EventDriven;


namespace Ninja.Core.GameManager
{
    public readonly struct PauseEvent : IEvent
    {
    }

    public readonly struct UnpauseEvent : IEvent
    {
    }
}