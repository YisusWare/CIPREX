using Game.Core;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Arma la FSM de un tipo de enemigo con los estados de la biblioteca (sección 14.1). Cada enemigo
    /// tiene su cerebro pequeño (soldado, torreta, robot volador…) que solo crea estados y decide
    /// transiciones; el comportamiento está en los estados, que se reutilizan.
    /// </summary>
    [RequireComponent(typeof(Enemy))]
    public abstract class EnemyBrain : MonoBehaviour
    {
        protected Enemy enemy;

        /// <summary>Estado al aparecer.</summary>
        public IState DefaultState { get; protected set; }
        /// <summary>Estado al terminar un aturdimiento o un congelamiento ("Alert" en el documento).</summary>
        public IState AlertState { get; protected set; }

        public void Setup(Enemy owner)
        {
            enemy = owner;
            Build();
            AlertState ??= DefaultState;
        }

        protected abstract void Build();

        /// <summary>
        /// ¿Ve al jugador? Dentro del rango, con línea de visión y, si maxDy > 0, a una altura parecida.
        /// </summary>
        protected bool SeesPlayer(float range, float maxDy, out Vector2 target)
        {
            if (!Enemy.TryGetPlayer(out target)) return false;
            Vector2 d = target - enemy.Center;
            if (d.sqrMagnitude > range * range) return false;
            if (maxDy > 0f && Mathf.Abs(d.y) > maxDy) return false;
            return enemy.HasLineOfSight(target);
        }

        protected bool SeesPlayer(float range, float maxDy = 0f) => SeesPlayer(range, maxDy, out _);
    }
}
