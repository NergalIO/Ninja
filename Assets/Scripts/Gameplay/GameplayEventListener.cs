using Ninja.Core.EventDriven;
using Ninja.Gameplay.Events;
using UnityEngine;


namespace Ninja.Gameplay
{
    public class GameplayEventListener : MonoBehaviour
    {
        private SubscriptionToken _enemyChasedPlayerToken;
        private SubscriptionToken _playerEnteredWinZoneToken;

        public void Start()
        {
            Initialize();
        }

        private void Initialize()
        {
            if (!EventController.HasInstance)
            {
                EventController.WaitInitialized(Initialize);
                return;
            }
            _enemyChasedPlayerToken = EventController.Instance.Subscribe<EnemyChasedPlayerEvent>(OnEnemyChasedPlayer);
            _playerEnteredWinZoneToken = EventController.Instance.Subscribe<PlayerEnteredWinZoneEvent>(OnPlayerEnteredWinZone);
        }

        public void OnDestroy()
        {
            if (!EventController.HasInstance)
                return;
            EventController.Instance.Unsubscribe(_enemyChasedPlayerToken);
            EventController.Instance.Unsubscribe(_playerEnteredWinZoneToken);
        }

        public void OnEnemyChasedPlayer(EnemyChasedPlayerEvent evt)
        {
            // Lose: do NOT publish PauseEvent (it would open PauseMenu). We handle pause + UI via GameplayUIEventLooker.
            EventController.Instance.Publish(new PlayerLostEvent());
        }

        public void OnPlayerEnteredWinZone(PlayerEnteredWinZoneEvent evt)
        {
            // Win: do NOT publish PauseEvent (it would open PauseMenu). We handle pause + UI via GameplayUIEventLooker.
            EventController.Instance.Publish(new PlayerWonEvent());
        }
    }
}