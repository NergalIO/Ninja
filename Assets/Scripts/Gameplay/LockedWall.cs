using Ninja.Gameplay.InteractionObjects.DefaultObjects;
using UnityEngine;

namespace Ninja.Gameplay
{
    public sealed class LockedWall : MonoBehaviour
    {
        [Header("Locker Reference")]
        [SerializeField] private Locker locker;
        [SerializeField] private Collider2D collider2D;
        [SerializeField] private SpriteRenderer spriteRenderer;

        public void Start()
        {
            if (locker != null)
            {
                locker.onChangeState += OnLockerChangeState;
                OnLockerChangeState(locker.CurrentState);
            }
        }

        public void OnDestroy()
        {
            if (locker != null)
                locker.onChangeState -= OnLockerChangeState;
        }

        public void OnLockerChangeState(LockerState newState)
        {
            if (collider2D != null)
                collider2D.enabled = newState.Equals(LockerState.Locked);
            
            if (spriteRenderer != null)
                spriteRenderer.enabled = newState.Equals(LockerState.Locked);
        }
    }
}