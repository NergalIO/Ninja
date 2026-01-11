using Core.Input.Models;
using Ninja.Core.EventDriven;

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
}
