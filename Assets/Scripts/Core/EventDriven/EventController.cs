using System;
using System.Collections.Generic;
using Ninja.Utils;
using UnityEngine;

namespace Ninja.Core.EventDriven
{
    public readonly struct SubscriptionToken
    {
        public readonly Guid Id;
        public readonly Type EventType;

        public SubscriptionToken(Guid id, Type eventType)
        {
            Id = id;
            EventType = eventType;
        }
    }

    public sealed class EventController : PersistentSingletone<EventController>
    {
        [Header("Logging Settings")]
        [SerializeField] private bool enableLogging = true;
        
        private readonly Dictionary<Type, List<object>> _handlers = new();
        private readonly Dictionary<Guid, (Type eventType, object handler)> _tokens = new();

        public void Publish<TEvent>(in TEvent evt) where TEvent : struct, IEvent
        {
            var eventType = typeof(TEvent);
            if (!_handlers.TryGetValue(eventType, out var handlers))
                return;

            foreach (var handler in handlers)
            {
                GameLogger.Log(this.name, $"Publishing event {typeof(TEvent).Name} to handler {handler}", enableLogging);
                ((Action<TEvent>)handler)(evt);
            }
        }

        public SubscriptionToken Subscribe<TEvent>(Action<TEvent> handler) where TEvent : struct, IEvent
        {
            var eventType = typeof(TEvent);
            if (!_handlers.TryGetValue(eventType, out var handlers))
            {
                handlers = new List<object>();
                _handlers[eventType] = handlers;
            }

            var tokenId = Guid.NewGuid();
            handlers.Add(handler);
            _tokens[tokenId] = (eventType, handler);

            GameLogger.Log(this.name, $"Subscribed to event {typeof(TEvent).Name} with token {tokenId}", enableLogging);

            return new SubscriptionToken(tokenId, eventType);
        }

        public void Unsubscribe(SubscriptionToken token)
        {
            if (!_tokens.TryGetValue(token.Id, out var tokenData))
                return;

            if (_handlers.TryGetValue(tokenData.eventType, out var handlers))
            {
                handlers.Remove(tokenData.handler);
                if (handlers.Count == 0)
                {
                    _handlers.Remove(tokenData.eventType);
                }
            }

            GameLogger.Log(this.name, $"Unsubscribed from event {tokenData.eventType.Name} with token {token.Id}", enableLogging);

            _tokens.Remove(token.Id);
        }
    }
}

