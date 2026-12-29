using System;
using Game.Core;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Vuela de un punto a otro en orden y en bucle (robot volador, sección 14.1), con una pausa en cada
    /// punto. Si tiene arma y puede ver al jugador, le dispara mientras vuela.
    /// </summary>
    public class EnemyFlyToPointsState : EnemyState
    {
        readonly Vector2[] points;
        readonly float pauseAtPoint;
        readonly EnemyWeapon weapon;
        readonly Func<bool> canShoot;
        int index;
        float pause;

        public EnemyFlyToPointsState(Enemy enemy, Vector2[] points, float pauseAtPoint, EnemyWeapon weapon,
            Func<bool> canShoot, Func<IState> transition = null) : base(enemy, transition)
        {
            this.points = points;
            this.pauseAtPoint = pauseAtPoint;
            this.weapon = weapon;
            this.canShoot = canShoot;
        }

        protected override void OnTick(float dt)
        {
            if (pause > 0f) pause -= dt;

            // Mientras se da la vuelta (clip Flip) no dispara.
            bool shooting = weapon != null && !enemy.IsTurning && canShoot != null && canShoot() && Enemy.TryGetPlayer(out _);
            if (shooting && Enemy.TryGetPlayer(out Vector2 target))
            {
                enemy.FaceTowards(target);
                weapon.Tick(dt, target);
            }
            else if (weapon != null)
            {
                weapon.Disarm();
                if (points != null && points.Length > 0) enemy.FaceTowards(points[index]);
            }
        }

        public override void FixedTick(float dt)
        {
            if (points == null || points.Length == 0 || pause > 0f)
            {
                enemy.SetVelocity(Vector2.zero);
                return;
            }
            Vector2 pos = enemy.Body.position;
            Vector2 to = points[index] - pos;
            float step = enemy.Data.moveSpeed * dt;
            if (to.magnitude <= step)
            {
                enemy.SetVelocity(Vector2.zero);
                enemy.Body.position = points[index];
                index = (index + 1) % points.Length;
                pause = pauseAtPoint;
                return;
            }
            enemy.SetVelocity(to.normalized * enemy.Data.moveSpeed);
        }
    }
}
