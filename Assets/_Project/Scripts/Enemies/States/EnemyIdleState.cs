using System;
using Game.Core;

namespace Game.Enemies
{
    /// <summary>Quieto, esperando (por ejemplo, la torreta sin jugador a la vista).</summary>
    public class EnemyIdleState : EnemyState
    {
        public EnemyIdleState(Enemy enemy, Func<IState> transition) : base(enemy, transition) { }

        public override void FixedTick(float dt) => enemy.Stop();
    }
}
