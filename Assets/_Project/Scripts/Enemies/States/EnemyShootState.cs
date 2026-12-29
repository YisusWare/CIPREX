using System;
using Game.Core;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Se queda quieto mirando al jugador y le dispara con su arma (soldado, torreta). Si el arma
    /// apunta solo hacia adelante, se voltea hacia el jugador.
    /// </summary>
    public class EnemyShootState : EnemyState
    {
        readonly EnemyWeapon weapon;
        readonly bool faceTarget;

        public EnemyShootState(Enemy enemy, EnemyWeapon weapon, bool faceTarget, Func<IState> transition)
            : base(enemy, transition)
        {
            this.weapon = weapon;
            this.faceTarget = faceTarget;
        }

        public override void Enter()
        {
            base.Enter();
            if (weapon != null) weapon.Arm();
        }

        public override void Exit()
        {
            if (weapon != null) weapon.Disarm();
        }

        protected override void OnTick(float dt)
        {
            if (!Enemy.TryGetPlayer(out Vector2 target)) return;
            if (faceTarget && (weapon == null || !weapon.IsFiring)) enemy.FaceTowards(target);
            if (enemy.IsTurning) return; // no dispara mientras se da la vuelta
            if (weapon != null) weapon.Tick(dt, target);
        }

        public override void FixedTick(float dt) => enemy.Stop();
    }
}
