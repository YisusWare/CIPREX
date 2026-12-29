using System;
using Game.Core;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Camina hacia donde mira y se da la vuelta al llegar a una pared o a una orilla (sección 14.1).
    /// </summary>
    public class EnemyPatrolState : EnemyState
    {
        const float WallCheck = 0.6f;    // distancia al frente para buscar pared (u)
        const float LedgeAhead = 0.5f;   // cuánto adelante se busca el suelo (u)
        const float LedgeDepth = 0.6f;   // cuánto hacia abajo (u)
        float turnCooldown;

        public EnemyPatrolState(Enemy enemy, Func<IState> transition) : base(enemy, transition) { }

        public override void Enter()
        {
            base.Enter();
            turnCooldown = 0f;
        }

        protected override void OnTick(float dt)
        {
            if (turnCooldown > 0f) turnCooldown -= dt;
            if (enemy.IsTurning) return;
            if (turnCooldown <= 0f && (WallAhead() || LedgeAhead_()))
            {
                enemy.TurnTo(-enemy.Facing);
                turnCooldown = 0.25f;
            }
        }

        public override void FixedTick(float dt) =>
            enemy.SetVelocityX(enemy.IsTurning ? 0f : enemy.Facing * enemy.Data.moveSpeed);

        bool WallAhead()
        {
            Vector2 origin = enemy.Center;
            return Physics2D.Raycast(origin, new Vector2(enemy.Facing, 0f), WallCheck, enemy.SolidMask).collider != null;
        }

        bool LedgeAhead_()
        {
            Vector2 feet = enemy.transform.position;
            Vector2 probe = feet + new Vector2(enemy.Facing * LedgeAhead, 0.1f);
            return Physics2D.Raycast(probe, Vector2.down, LedgeDepth, enemy.SolidMask).collider == null;
        }
    }
}
