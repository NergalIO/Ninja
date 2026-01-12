using System.Collections.Generic;
using Ninja.Core.EventDriven;
using Ninja.Gameplay.Events;
using UnityEngine;

namespace Ninja.Gameplay.Enemy
{
    /// <summary>
    /// Publishes EnemyChasedPlayerEvent when this enemy collides with the player.
    /// Works with both trigger and non-trigger 2D colliders.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EnemyPlayerCollisionEventPublisher : MonoBehaviour
    {
        [SerializeField] private string playerTag = "Player";
        [Tooltip("If true - event is fired once per collider entering contact, and reset on exit.")]
        [SerializeField] private bool fireOncePerContact = true;

        // Track current colliders in contact to prevent spamming
        private readonly HashSet<int> _contacts = new();

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision == null) return;
            TryPublish(collision.collider);
        }

        private void OnCollisionExit2D(Collision2D collision)
        {
            if (!fireOncePerContact || collision == null) return;
            if (collision.collider == null) return;
            _contacts.Remove(collision.collider.GetInstanceID());
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryPublish(other);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (!fireOncePerContact || other == null) return;
            _contacts.Remove(other.GetInstanceID());
        }

        private void TryPublish(Collider2D other)
        {
            if (other == null) return;
            if (!other.CompareTag(playerTag)) return;

            if (fireOncePerContact)
            {
                int id = other.GetInstanceID();
                if (_contacts.Contains(id)) return;
                _contacts.Add(id);
            }

            if (EventController.HasInstance)
                EventController.Instance.Publish(new EnemyChasedPlayerEvent());
        }
    }
}

