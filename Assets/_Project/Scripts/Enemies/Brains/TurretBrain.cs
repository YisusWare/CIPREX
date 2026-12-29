namespace Game.Enemies
{
    /// <summary>
    /// Torreta (14.1): quieta; al ver al jugador le dispara en la más cercana de 8 direcciones
    /// (EnemyWeaponData con EightWayAtPlayer).
    /// </summary>
    public class TurretBrain : EnemyBrain
    {
        [UnityEngine.SerializeField] EnemyWeapon weapon;

        protected override void Build()
        {
            EnemyIdleState idle = null;
            EnemyShootState shoot = null;
            float range = enemy.Data.detectionRange;
            idle = new EnemyIdleState(enemy, () => SeesPlayer(range) ? shoot : null);
            shoot = new EnemyShootState(enemy, weapon, faceTarget: true, () => !SeesPlayer(range * 1.2f) ? idle : null);
            DefaultState = idle;
            AlertState = idle;
        }
    }
}
