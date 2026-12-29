namespace Game.Enemies
{
    /// <summary>
    /// Soldado (14.1): patrulla; al ver al jugador a una altura parecida se detiene, se voltea hacia él y
    /// dispara con su arma. Si lo pierde de vista un rato, vuelve a patrullar. Las variantes de soldado
    /// solo cambian el EnemyWeaponData.
    /// </summary>
    public class SoldierBrain : EnemyBrain
    {
        [UnityEngine.SerializeField] EnemyWeapon weapon;
        [UnityEngine.Tooltip("Segundos mínimos disparando antes de volver a patrullar.")]
        [UnityEngine.SerializeField] float minShootTime = 1f;

        protected override void Build()
        {
            EnemyPatrolState patrol = null;
            EnemyShootState shoot = null;
            var d = enemy.Data;
            patrol = new EnemyPatrolState(enemy, () => SeesPlayer(d.detectionRange, d.verticalTolerance) ? shoot : null);
            shoot = new EnemyShootState(enemy, weapon, faceTarget: true, () =>
                shoot.Elapsed > minShootTime && !SeesPlayer(d.detectionRange * 1.2f, d.verticalTolerance * 1.5f) ? patrol : null);
            DefaultState = patrol;
            AlertState = shoot;
        }
    }
}
