using Game.Audio;
using Game.Combat;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>Cómo apunta un arma enemiga (sección 14.1).</summary>
    public enum EnemyAimMode
    {
        /// <summary>Siempre hacia adelante (soldados).</summary>
        Forward,
        /// <summary>Adelante, diagonal arriba y arriba a la vez (tank).</summary>
        ThreeWay,
        /// <summary>Hacia el jugador, redondeado a 8 direcciones (torreta).</summary>
        EightWayAtPlayer,
        /// <summary>Directo al jugador (robot volador).</summary>
        AtPlayer,
        /// <summary>En parábola (escarabajo). Todavía no implementado: dispara directo al jugador.</summary>
        Arc,
    }

    /// <summary>Arma de un enemigo (sección 14.1). Las variantes de soldado solo cambian este asset.</summary>
    [CreateAssetMenu(menuName = "Game/Enemy Weapon", fileName = "EnemyWeapon")]
    public class EnemyWeaponData : ScriptableObject
    {
        [Tooltip("Prefab de proyectil en la capa EnemyProjectile, con collider trigger (para que la espada lo destruya).")]
        public Projectile projectilePrefab;
        [Min(0)] public int damage = 2;
        [Tooltip("u/s")]
        public float projectileSpeed = 8f;
        public EnemyAimMode aimMode = EnemyAimMode.Forward;

        [Header("Cadencia")]
        [Tooltip("Segundos entre ráfagas.")]
        public float fireInterval = 1.5f;
        [Tooltip("Disparos por ráfaga.")]
        [Min(1)] public int burstCount = 1;
        [Tooltip("Segundos entre los disparos de una ráfaga.")]
        public float burstInterval = 0.15f;
        [Tooltip("Espera antes del primer disparo al ver al jugador (aviso).")]
        public float windup = 0.3f;

        public SfxData fireSfx;
    }
}
