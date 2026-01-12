namespace Ninja.Gameplay.Enemy
{
    public interface IEnemyState
    {
        void Enter(EnemyContext ctx);
        void Tick(EnemyContext ctx, float dt);
        void Exit(EnemyContext ctx);
    }
}

