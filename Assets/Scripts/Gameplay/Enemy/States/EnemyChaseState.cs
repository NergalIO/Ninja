using UnityEngine;

namespace Ninja.Gameplay.Enemy.States
{
    public sealed class EnemyChaseState : IEnemyState
    {
        private readonly EnemyNavAgent2D _nav;
        private readonly float _speed;
        private readonly float _forgetAfterSeconds;

        public EnemyChaseState(EnemyNavAgent2D nav, float speed, float forgetAfterSeconds)
        {
            _nav = nav;
            _speed = speed;
            _forgetAfterSeconds = forgetAfterSeconds;
        }

        public void Enter(EnemyContext ctx)
        {
            ctx.StateTime = 0f;
            ctx.LostTimer = 0f;
            if (_nav == null) return;
            _nav.IsStopped = false;
            _nav.SetSpeed(_speed);
        }

        public void Tick(EnemyContext ctx, float dt)
        {
            ctx.StateTime += dt;
            if (_nav == null) return;

            if (ctx.SeesPlayer)
            {
                ctx.LostTimer = 0f;
                _nav.SetDestination(ctx.CurrentPlayerPos);
                return;
            }

            if (ctx.HearsPlayer)
            {
                ctx.LostTimer = 0f;
                _nav.SetDestination(ctx.LastHeardPos);
                return;
            }

            ctx.LostTimer += dt;
            if (ctx.LostTimer >= _forgetAfterSeconds)
            {
                // Brain will transition to investigate/lookaround; we just stop pushing destinations.
                return;
            }

            // Still "remembers": go to last seen.
            _nav.SetDestination(ctx.LastSeenPlayerPos);
        }

        public void Exit(EnemyContext ctx) { }
    }
}

