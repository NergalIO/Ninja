using Ninja.Core.EventDriven;


namespace Ninja.Core.GameManager
{
    public readonly struct PauseEvent : IEvent
    {
    }

    public readonly struct UnpauseEvent : IEvent
    {
    }

    public readonly struct GameStateChangeRequestEvent : IEvent
    {
        public readonly GameState RequestedState;

        public GameStateChangeRequestEvent(GameState requestedState)
        {
            RequestedState = requestedState;
        }
    }

    public readonly struct GameStateChangeEvent : IEvent
    {
        public readonly GameState GameState;

        public GameStateChangeEvent(GameState state)
        {
            GameState = state;
        }
    }
}