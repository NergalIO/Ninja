using Core.Input.Models;
using Ninja.Core.EventDriven;
using UnityEngine;

namespace Ninja.Core.Input.Events
{
    /// <summary>
    /// Событие запроса на перепривязку клавиши.
    /// </summary>
    public readonly struct RebindRequested : IEvent
    {
        public readonly RebindTarget Target;

        public RebindRequested(RebindTarget target)
        {
            Target = target;
        }
    }

    /// <summary>
    /// Событие успешного завершения перепривязки клавиши.
    /// </summary>
    public readonly struct RebindCompleted : IEvent
    {
        public readonly RebindTarget Target;
        public readonly string OverridesJson;

        public RebindCompleted(RebindTarget target, string overridesJson)
        {
            Target = target;
            OverridesJson = overridesJson;
        }
    }

    /// <summary>
    /// Событие отмены перепривязки клавиши.
    /// </summary>
    public readonly struct RebindCancelled : IEvent
    {
        public readonly RebindTarget Target;

        public RebindCancelled(RebindTarget target)
        {
            Target = target;
        }
    }

    /// <summary>
    /// Событие нажатия кнопки "Назад".
    /// </summary>
    public readonly struct BackPressed : IEvent
    {
    }

    /// <summary>
    /// Событие изменения ввода движения.
    /// </summary>
    public readonly struct MoveInputChanged : IEvent
    {
        public readonly Vector2 Value;

        public MoveInputChanged(Vector2 value)
        {
            Value = value;
        }
    }

    /// <summary>
    /// Событие изменения ввода взгляда.
    /// </summary>
    public readonly struct LookInputChanged : IEvent
    {
        public readonly Vector2 Value;

        public LookInputChanged(Vector2 value)
        {
            Value = value;
        }
    }

    /// <summary>
    /// Событие нажатия кнопки взаимодействия.
    /// </summary>
    public readonly struct InteractInputChanged : IEvent
    {
        public readonly bool IsPressed;

        public InteractInputChanged(bool isPressed)
        {
            IsPressed = isPressed;
        }
    }

    /// <summary>
    /// Событие изменения состояния приседания.
    /// </summary>
    public readonly struct CrouchInputChanged : IEvent
    {
        public readonly bool IsPressed;

        public CrouchInputChanged(bool isPressed)
        {
            IsPressed = isPressed;
        }
    }

    /// <summary>
    /// Событие изменения состояния бега.
    /// </summary>
    public readonly struct RunInputChanged : IEvent
    {
        public readonly bool IsPressed;

        public RunInputChanged(bool isPressed)
        {
            IsPressed = isPressed;
        }
    }

    /// <summary>
    /// Событие нажатия кнопки паузы.
    /// </summary>
    public readonly struct PauseInputChanged : IEvent
    {
        public readonly bool IsPressed;

        public PauseInputChanged(bool isPressed)
        {
            IsPressed = isPressed;
        }
    }
}
