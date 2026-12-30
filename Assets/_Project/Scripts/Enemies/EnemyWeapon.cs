using System;
using Game.Audio;
using Game.Combat;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Dispara el EnemyWeaponData de un enemigo (sección 14.1): espera inicial, ráfagas y cadencia.
    /// Los estados llaman a Tick con la posición del jugador. Los proyectiles salen de un pool propio.
    /// </summary>
    public class EnemyWeapon : MonoBehaviour
    {
        [SerializeField] EnemyWeaponData data;
        [Tooltip("Boca del arma, mirando a la derecha (se refleja según hacia dónde mira el enemigo).")]
        [SerializeField] Transform muzzle;
        [Tooltip("Si es mayor que 0, el disparo sale del centro a esta distancia en la dirección del tiro (torreta que apunta en 8 direcciones).")]
        [SerializeField] float muzzleRadius;
        [Tooltip("Armas de dos cañones (torreta): separación (u) entre las bocas, perpendicular al disparo. " +
                 "Las balas de una ráfaga salen alternando: la primera por el cañón de arriba, la segunda por el de abajo.")]
        [SerializeField] float muzzleSpread;
        [Tooltip("Boca distinta por dirección de tiro (torreta). Reemplaza a muzzle y muzzleRadius.")]
        [SerializeField] bool useAimMuzzles;
        [SerializeField] AimMuzzles aimMuzzles;

        /// <summary>
        /// Boca del arma para cada dirección, desde el pivote del enemigo (los pies) en unidades:
        /// x = hacia delante (hacia donde dispara), y = hacia arriba. Se ven con Gizmos al seleccionar el enemigo.
        /// </summary>
        [Serializable]
        public struct AimMuzzles
        {
            public Vector2 horizontal, diagonalUp, diagonalDown, up, down;
        }

        Enemy enemy;
        ProjectilePool pool;
        float cooldown;
        float windupTimer;
        float burstTimer;
        int burstLeft;
        int shotInBurst;
        bool armed;

        public EnemyWeaponData Data => data;
        public bool IsFiring => burstLeft > 0;
        /// <summary>Apuntando al jugador (desde que lo ve hasta que lo pierde): pose de disparo.</summary>
        public bool IsArmed => armed;

        /// <summary>
        /// Hacia dónde apunta (se actualiza en cada Tick, también durante la espera): la usa EnemyAnimator para
        /// elegir el clip por dirección (torreta). Por defecto, al frente.
        /// </summary>
        public Vector2 AimDirection { get; private set; } = Vector2.right;

        /// <summary>Cada disparo (para reiniciar el clip Shoot).</summary>
        public event Action Fired;
        /// <summary>Primera bala de cada ráfaga.</summary>
        public event Action BurstStarted;

        void Awake() => enemy = GetComponentInParent<Enemy>();

        /// <summary>Al ver al jugador: la próxima ráfaga espera el windup.</summary>
        public void Arm()
        {
            if (armed) return;
            armed = true;
            windupTimer = data != null ? data.windup : 0f;
        }

        /// <summary>Al perder al jugador.</summary>
        public void Disarm()
        {
            armed = false;
            burstLeft = 0;
        }

        /// <summary>Avanza la cadencia y dispara hacia el objetivo cuando toca.</summary>
        public void Tick(float dt, Vector2 target)
        {
            if (data == null || data.projectilePrefab == null) return;
            if (cooldown > 0f) cooldown -= dt;
            if (!armed) Arm();
            AimDirection = AimAt(target);
            if (windupTimer > 0f)
            {
                windupTimer -= dt;
                return;
            }

            if (burstLeft == 0 && cooldown <= 0f)
            {
                burstLeft = data.burstCount;
                burstTimer = 0f;
                shotInBurst = 0;
            }
            if (burstLeft == 0) return;

            burstTimer -= dt;
            if (burstTimer > 0f) return;
            if (shotInBurst == 0) BurstStarted?.Invoke();
            FireOnce(target);
            shotInBurst++;
            burstLeft--;
            burstTimer = data.burstInterval;
            if (burstLeft == 0) cooldown = data.fireInterval;
        }

        /// <summary>La boca (en el mundo) para una dirección de tiro, con useAimMuzzles.</summary>
        Vector2 AimMuzzleWorld(Vector2 direction)
        {
            Vector2 local;
            if (Mathf.Abs(direction.y) < 0.2f) local = aimMuzzles.horizontal;
            else if (Mathf.Abs(direction.x) < 0.2f) local = direction.y > 0f ? aimMuzzles.up : aimMuzzles.down;
            else local = direction.y > 0f ? aimMuzzles.diagonalUp : aimMuzzles.diagonalDown;
            float side = Mathf.Abs(direction.x) >= 0.2f ? Mathf.Sign(direction.x) : (enemy != null ? enemy.Facing : 1);
            return (Vector2)transform.position + new Vector2(local.x * side, local.y);
        }

        void OnDrawGizmosSelected()
        {
            if (!useAimMuzzles) return;
            Gizmos.color = new Color(1f, 0.4f, 0.1f, 0.9f);
            var e = GetComponentInParent<Enemy>();
            int side = e != null && Application.isPlaying ? e.Facing : -1; // en el editor, hacia la izquierda (el arte)
            Vector3 p = transform.position;
            foreach (var m in new[] { aimMuzzles.horizontal, aimMuzzles.diagonalUp, aimMuzzles.diagonalDown, aimMuzzles.up, aimMuzzles.down })
                Gizmos.DrawWireSphere(p + new Vector3(m.x * side, m.y, 0f), 0.08f);
        }

        /// <summary>La dirección principal del disparo hacia el objetivo, según el modo de apuntado.</summary>
        Vector2 AimAt(Vector2 target)
        {
            int facing = enemy != null ? enemy.Facing : 1;
            Vector2 center = enemy != null ? enemy.Center : (Vector2)transform.position;
            Vector2 toTarget = target - center;
            return data.aimMode switch
            {
                EnemyAimMode.EightWayAtPlayer => SnapTo8(toTarget, facing),
                EnemyAimMode.AtPlayer or EnemyAimMode.Arc =>
                    toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : new Vector2(facing, 0f),
                _ => new Vector2(facing, 0f),
            };
        }

        void FireOnce(Vector2 target)
        {
            pool ??= new ProjectilePool(data.projectilePrefab, "EnemyProjectiles");
            int facing = enemy != null ? enemy.Facing : 1;
            Vector2 center = enemy != null ? enemy.Center : (Vector2)transform.position;
            Vector2 toTarget = target - center;

            switch (data.aimMode)
            {
                case EnemyAimMode.ThreeWay:
                    Shoot(new Vector2(facing, 0f), center);
                    Shoot(new Vector2(facing, 1f).normalized, center);
                    Shoot(Vector2.up, center);
                    break;
                case EnemyAimMode.EightWayAtPlayer:
                    Shoot(SnapTo8(toTarget, facing), center);
                    break;
                case EnemyAimMode.AtPlayer:
                case EnemyAimMode.Arc: // TODO (Hito 10): parábola del escarabajo
                    Shoot(toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : new Vector2(facing, 0f), center);
                    break;
                default:
                    Shoot(new Vector2(facing, 0f), center);
                    break;
            }
            SfxPlayer.Play(data.fireSfx, center, cullOffscreen: true);
            Fired?.Invoke();
        }

        void Shoot(Vector2 direction, Vector2 center)
        {
            Vector2 origin;
            if (useAimMuzzles && enemy != null) origin = AimMuzzleWorld(direction);
            else if (muzzleRadius > 0f) origin = center + direction * muzzleRadius;
            else if (muzzle != null && enemy != null)
            {
                Vector3 local = enemy.transform.InverseTransformPoint(muzzle.position);
                origin = (Vector2)enemy.transform.position + new Vector2(Mathf.Abs(local.x) * enemy.Facing, local.y);
            }
            else origin = center;

            if (muzzleSpread > 0f)
            {
                // Perpendicular "hacia arriba" del dibujo (se refleja con el volteo): cañón 1 arriba, cañón 2 abajo.
                int facing = enemy != null ? enemy.Facing : 1;
                Vector2 up = facing > 0 ? new Vector2(-direction.y, direction.x) : new Vector2(direction.y, -direction.x);
                origin += up * (muzzleSpread * (shotInBurst % 2 == 0 ? 0.5f : -0.5f));
            }

            pool.Get().Launch(origin, direction, data.projectileSpeed, data.damage, enemy != null ? enemy.gameObject : gameObject);
        }

        /// <summary>Redondea la dirección a la más cercana de 8 (pixel art: sin ángulos intermedios).</summary>
        public static Vector2 SnapTo8(Vector2 v, int fallbackFacing)
        {
            if (v.sqrMagnitude < 0.0001f) return new Vector2(fallbackFacing, 0f);
            float angle = Mathf.Atan2(v.y, v.x);
            float snapped = Mathf.Round(angle / (Mathf.PI / 4f)) * (Mathf.PI / 4f);
            return new Vector2(Mathf.Cos(snapped), Mathf.Sin(snapped));
        }
    }
}
