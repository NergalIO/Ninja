using UnityEngine;
using Ninja.Gameplay.Utils;

namespace Ninja.Gameplay.Enemy.States
{
    public sealed class EnemyLookAroundState : IEnemyState
    {
        private readonly EnemyNavAgent2D _nav;
        private readonly EnemyLookController _look;
        private readonly float _defaultDurationSeconds;
        private readonly float _defaultSweepAngleDeg;

        private Vector2 _baseDir;

        public EnemyLookAroundState(EnemyNavAgent2D nav, EnemyLookController look, float defaultDurationSeconds, float defaultSweepAngleDeg)
        {
            _nav = nav;
            _look = look;
            _defaultDurationSeconds = defaultDurationSeconds;
            _defaultSweepAngleDeg = defaultSweepAngleDeg;
        }

        public void Enter(EnemyContext ctx)
        {
            ctx.StateTime = 0f;
            if (_nav != null) _nav.IsStopped = true;

            // Важно: фиксируем базовое направление на входе в состояние.
            // Иначе если брать baseDir из ctx.LookDir каждый тик, будет "накопление" поворота и быстрое вращение.
            _baseDir = Fov2D.SafeDirection(ctx.LookDir, _look != null ? _look.DefaultLookDir : Vector2.right);
        }

        public void Tick(EnemyContext ctx, float dt)
        {
            ctx.StateTime += dt;
            if (_look == null) return;

            // Sweep direction around current look dir
            float duration = ctx.LookAroundSeconds > 0f ? ctx.LookAroundSeconds : _defaultDurationSeconds;
            float sweep = ctx.LookSweepAngleDeg > 0f ? ctx.LookSweepAngleDeg : _defaultSweepAngleDeg;

            float t = Mathf.Clamp01(ctx.StateTime / Mathf.Max(0.0001f, duration));
            float phase = (t * 2f - 1f); // -1..1
            float angle = phase * (sweep * 0.5f);

            Vector2 sweepDir = (Vector2)(Quaternion.Euler(0f, 0f, angle) * _baseDir);
            ctx.LookDir = sweepDir;
            _look.ApplyLookRotation(ctx.LookDir);
        }

        public void Exit(EnemyContext ctx) { }
    }
}

