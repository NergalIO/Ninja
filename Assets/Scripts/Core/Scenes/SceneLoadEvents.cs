using Ninja.Core.EventDriven;


namespace Ninja.Core.Scenes.Events
{
    /// <summary>
    /// Событие запроса загрузки сцены.
    /// </summary>
    public readonly struct SceneLoadRequested : IEvent
    {
        public readonly SceneLoadRequest Request;

        public SceneLoadRequested(SceneLoadRequest request)
        {
            Request = request;
        }
    }
}
