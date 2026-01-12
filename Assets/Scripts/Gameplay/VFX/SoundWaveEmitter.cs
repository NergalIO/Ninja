using UnityEngine;

namespace Ninja.Gameplay.VFX
{
    public class SoundWave2DEmitter : MonoBehaviour
    {
        [Header("Effect Prefab")]
        [SerializeField] private float lifetime = 0f;
        [SerializeField] private SoundWave2D effectPrefab;

        public void Ping(float lifetimeParam)
        {
            var fx = Instantiate(effectPrefab);
            fx.lifetime = lifetime == 0 ? lifetimeParam : lifetime;
            fx.StartPing(transform.position);
        }
    }
}
