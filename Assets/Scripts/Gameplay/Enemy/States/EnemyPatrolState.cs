using UnityEngine;

namespace Ninja.Gameplay.Enemy.States
{
    public sealed class EnemyPatrolState : IEnemyState
    {
        private readonly EnemyNavAgent2D _nav;
        private readonly EnemyPatrolRoute _route;
        private readonly float _speed;

        public EnemyPatrolState(EnemyNavAgent2D nav, EnemyPatrolRoute route, float speed)
        {
            _nav = nav;
            _route = route;
            _speed = speed;
        }

        public void Enter(EnemyContext ctx)
        {
            ctx.StateTime = 0f;
            if (_nav != null)
            {
                _nav.IsStopped = false;
                _nav.SetSpeed(_speed);
            }

            if (_route != null && _route.HasRoute)
            {
                var p = _route.CurrentPoint();
                if (p != null)
                    _nav.SetDestination(p.transform.position);
            }
        }

        public void Tick(EnemyContext ctx, float dt)
        {
            ctx.StateTime += dt;
            if (_nav == null || _route == null) return;
            if (!_route.HasRoute) return;

            if (_nav.Arrived())
            {
                // Brain will switch to LookAround; we just stop steering here.
                _nav.IsStopped = true;
            }
        }

        public void Exit(EnemyContext ctx) { }
    }
}

