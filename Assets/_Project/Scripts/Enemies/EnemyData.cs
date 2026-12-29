using System;
using Game.Pickups;
using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Valores de un tipo de enemigo (sección 14.1). El comportamiento lo arma su EnemyBrain con los
    /// estados de la biblioteca; el arma, su EnemyWeaponData.
    /// </summary>
    [CreateAssetMenu(menuName = "Game/Enemy", fileName = "Enemy")]
    public class EnemyData : ScriptableObject
    {
        public string displayName;

        [Header("Vida y daño")]
        [Min(1)] public int maxHealth = 3;
        [Tooltip("Daño al tocar al jugador.")]
        [Min(0)] public int contactDamage = 2;

        [Header("Movimiento y detección")]
        [Tooltip("u/s al patrullar, perseguir o volar.")]
        public float moveSpeed = 1.5f;
        [Tooltip("Distancia (u) a la que detecta al jugador.")]
        public float detectionRange = 7f;
        [Tooltip("Diferencia de altura (u) máxima para ver al jugador (enemigos que disparan en horizontal).")]
        public float verticalTolerance = 2f;

        [Header("Reacciones (10.1)")]
        [Tooltip("0 = recibe todo el empuje, 1 = no se mueve.")]
        [Range(0f, 1f)] public float knockbackResistance;
        [Tooltip("Segundos que dura el empuje.")]
        public float knockbackDuration = 0.15f;
        public bool canBeStunned = true;
        public bool canBeFrozen = true;
        [Tooltip("Congelamiento acumulado necesario para congelarse.")]
        public float freezeThreshold = 10f;
        [Tooltip("Cuánto baja el medidor de congelamiento por segundo.")]
        public float freezeDecayPerSecond = 2f;
        [Tooltip("Segundos congelado.")]
        public float freezeDuration = 3f;

        [Header("Drops (10.2)")]
        [Tooltip("Al morir se tira una sola vez: suelta el primero de la lista cuya probabilidad acumulada " +
                 "alcance la tirada (como mucho uno). La suma no debería pasar de 1.")]
        public PickupDrop[] drops;

        /// <summary>Elige el pickup que suelta (o null).</summary>
        public PickupData RollDrop()
        {
            if (drops == null) return null;
            float roll = UnityEngine.Random.value, acc = 0f;
            foreach (var d in drops)
            {
                acc += d.chance;
                if (roll < acc) return d.pickup;
            }
            return null;
        }
    }

    [Serializable]
    public struct PickupDrop
    {
        public PickupData pickup;
        [Range(0f, 1f)] public float chance;
    }
}
