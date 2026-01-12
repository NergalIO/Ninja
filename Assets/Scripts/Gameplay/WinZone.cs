using Ninja.Core.EventDriven;
using Ninja.Gameplay.Events;
using UnityEngine;


namespace Ninja.Gameplay
{
    public sealed class WinZone : MonoBehaviour
    {
        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.CompareTag("Player"))
            {
                EventController.Instance.Publish(new PlayerWonEvent());
            }
        }
    }
}