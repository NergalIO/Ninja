using UnityEngine.Localization;
using Ninja.Gameplay.Player;
using UnityEngine;
using Ninja.Core.Audio;
using Ninja.Core.Audio.Models;
using System;


namespace Ninja.Gameplay.InteractionObjects.DefaultObjects
{
    public enum LockerState
    {
        Locked,
        Unlocked,
        Unlocking,
        Locking
    }

    [RequireComponent(typeof(Animator))]
    public sealed class Locker : InteractionObject
    {
        [Header("Locker Settings")]
        [SerializeField] private bool isLocked = true;

        [Header("Localization Keys")]
        [SerializeField] private string isBusyKey = "lockerIsBusy";
        [SerializeField] private string lockKey = "lock";
        [SerializeField] private string unlockKey = "unlock";
        [SerializeField] private string unavailableKey = "unavailable";

        public LockerState CurrentState => (LockerState) _animator.GetInteger("CurrentState");

        private Animator _animator;
        public Action<LockerState> onChangeState;

        protected override void Awake()
        {
            base.Awake();

            UpdateTextPrompt();
            _animator = GetComponent<Animator>();
            if (_animator == null)
            {
                _animator = gameObject.AddComponent<Animator>();
            }
        }

        public override void OnInteract(PlayerInteractionController interactor)
        {
            if (!CanInteract(interactor))
            {
                promptProvider.SetNewEntry(new LocalizedString() { TableReference = "Gameplay", TableEntryReference = unavailableKey }, 0.6f);
                return;
            }

            var currentState = _animator.GetInteger("CurrentState");
            if (!currentState.Equals((int)LockerState.Locked) && 
                !currentState.Equals((int)LockerState.Unlocked))
            {
                promptProvider.SetNewEntry(new LocalizedString() { TableReference = "Gameplay", TableEntryReference = isBusyKey }, 0.6f);
                return;
            }

            isLocked = !isLocked;
            promptProvider.SetNewEntry(new LocalizedString() { TableReference = "Gameplay", TableEntryReference = isLocked ? lockKey : unlockKey }, 0.6f);
            
            _animator.SetInteger("CurrentState", isLocked ? (int)LockerState.Locking : (int)LockerState.Unlocking);

            AudioSpatialSettings spatialSettings = new(is3D: true, position: transform.position);
            AudioFacade.Play(AudioId.Sfx_LockerInteraction, spatial: spatialSettings);

            onChangeState?.Invoke(isLocked ? LockerState.Locked : LockerState.Unlocked);
        }
    }
}