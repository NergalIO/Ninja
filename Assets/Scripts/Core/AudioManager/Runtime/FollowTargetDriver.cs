using UnityEngine;

namespace Ninja.Core.Audio.Runtime
{
    /// <summary>
    /// Компонент для обновления позиции AudioSource вслед за Transform целью.
    /// </summary>
    public sealed class FollowTargetDriver : MonoBehaviour
    {
        private Transform _target;
        private AudioSource _source;
        private bool _isActive;

        public void Initialize(Transform target, AudioSource source)
        {
            _target = target;
            _source = source;
            _isActive = target != null && source != null;

            if (_isActive && _target != null)
            {
                UpdatePosition();
            }
        }

        private void Update()
        {
            if (_isActive && _target != null && _source != null)
            {
                UpdatePosition();
            }
        }

        private void UpdatePosition()
        {
            _source.transform.position = _target.position;
        }

        public void Stop()
        {
            _isActive = false;
            _target = null;
            _source = null;
        }
    }
}
