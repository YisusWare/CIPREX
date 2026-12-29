using System;
using Game.Core;

namespace Game.Enemies
{
    /// <summary>
    /// Base de la biblioteca de estados de enemigo (sección 14.1). Cada estado recibe del cerebro
    /// (EnemyBrain) una función de transición que se evalúa en cada frame: si devuelve un estado,
    /// se cambia a él. Así el mismo estado sirve para enemigos distintos.
    /// </summary>
    public abstract class EnemyState : IState
    {
        protected readonly Enemy enemy;
        readonly Func<IState> transition;

        /// <summary>Segundos desde que se entró al estado.</summary>
        public float Elapsed { get; private set; }

        protected EnemyState(Enemy enemy, Func<IState> transition = null)
        {
            this.enemy = enemy;
            this.transition = transition;
        }

        public virtual void Enter() => Elapsed = 0f;
        public virtual void Exit() { }
        public virtual void FixedTick(float dt) { }

        public void Tick(float dt)
        {
            Elapsed += dt;
            var next = transition?.Invoke();
            if (next != null && next != this)
            {
                enemy.ChangeState(next);
                return;
            }
            OnTick(dt);
        }

        protected virtual void OnTick(float dt) { }
    }
}
