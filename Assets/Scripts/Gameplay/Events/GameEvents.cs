using Ninja.Core.EventDriven;

namespace Ninja.Gameplay.Events
{
    public readonly struct EnemyChasedPlayerEvent : IEvent {}
    public readonly struct PlayerEnteredWinZoneEvent : IEvent {}

    /// <summary>Победа игрока (например, достиг win-zone).</summary>
    public readonly struct PlayerWonEvent : IEvent {}

    /// <summary>Поражение игрока (например, враг догнал/столкнулся).</summary>
    public readonly struct PlayerLostEvent : IEvent {}
}