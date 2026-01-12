using UnityEngine;

namespace Ninja.Gameplay.Enemy.States
{
    public sealed class EnemyAlertInvestigateState : IEnemyState
    {
        private readonly EnemyNavAgent2D _nav;
        private readonly float _speed;

        public EnemyAlertInvestigateState(EnemyNavAgent2D nav, float speed)
        {
            _nav = nav;
            _speed = speed;
        }

        public void Enter(EnemyContext ctx)
        {
            ctx.StateTime = 0f;
            if (_nav == null) return;

            _nav.IsStopped = false;
            _nav.SetSpeed(_speed);
            _nav.SetDestination(ctx.InvestigateTarget);
        }

        public void Tick(EnemyContext ctx, float dt)
        {
            ctx.StateTime += dt;
        }

        public void Exit(EnemyContext ctx) { }
    }
}

