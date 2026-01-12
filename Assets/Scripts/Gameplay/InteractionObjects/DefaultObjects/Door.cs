using Ninja.Core.Audio;
using Ninja.Core.Audio.Models;
using Ninja.Gameplay.Player;
using UnityEngine;

namespace Ninja.Gameplay.InteractionObjects.DefaultObjects
{
    [RequireComponent(typeof(Animator))]
    public sealed class Door : InteractionObject
    {
        [Header("Door Settings")]
        [SerializeField] private bool isLocked = false;

        private bool _isOpen = false;
        private Animator _animator;

        protected override void Awake()
        {
            base.Awake();

            _animator = GetComponent<Animator>();
            if (_animator == null)
            {
                Debug.LogError("Door requires an Animator component.");
            }
        }

        public override void OnInteract(PlayerInteractionController interactor)
        {
            if (!CanInteract(interactor)) return;

            if (isLocked)
            {
                Debug.Log("The door is locked.");
                return;
            }

            AudioId audioId = _isOpen ? AudioId.Sfx_DoorClose : AudioId.Sfx_DoorOpen;
            AudioSpatialSettings spatialSettings = new(is3D: true, position: transform.position);

            _isOpen = !_isOpen;
            if (_animator != null)
                _animator.SetBool("isOpen", _isOpen);
            AudioFacade.Play(audioId, spatial: spatialSettings);
            Debug.Log($"The door is now {(_isOpen ? "open" : "closed")}.");
        }

    }
}