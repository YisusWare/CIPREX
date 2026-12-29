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

        Enemy enemy;
        ProjectilePool pool;
        float cooldown;
        float windupTimer;
        float burstTimer;
        int burstLeft;
        bool armed;

        public EnemyWeaponData Data => data;
        public bool IsFiring => burstLeft > 0;
        /// <summary>Apuntando al jugador (desde que lo ve hasta que lo pierde): pose de disparo.</summary>
        public bool IsArmed => armed;

        /// <summary>Cada disparo (para reiniciar el clip Shoot).</summary>
        public event Action Fired;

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
            if (windupTimer > 0f)
            {
                windupTimer -= dt;
                return;
            }

            if (burstLeft == 0 && cooldown <= 0f)
            {
                burstLeft = data.burstCount;
                burstTimer = 0f;
            }
            if (burstLeft == 0) return;

            burstTimer -= dt;
            if (burstTimer > 0f) return;
            FireOnce(target);
            burstLeft--;
            burstTimer = data.burstInterval;
            if (burstLeft == 0) cooldown = data.fireInterval;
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
            if (muzzleRadius > 0f) origin = center + direction * muzzleRadius;
            else if (muzzle != null && enemy != null)
            {
                Vector3 local = enemy.transform.InverseTransformPoint(muzzle.position);
                origin = (Vector2)enemy.transform.position + new Vector2(Mathf.Abs(local.x) * enemy.Facing, local.y);
            }
            else origin = center;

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
