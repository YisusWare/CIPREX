using Game.Audio;
using UnityEngine;

namespace Game.Pickups
{
    public enum PickupKind { Health, Energy }

    /// <summary>Un tipo de pickup (sección 10.2): qué recupera, cuánto, su arte y su sonido.</summary>
    [CreateAssetMenu(menuName = "Game/Pickup", fileName = "Pickup")]
    public class PickupData : ScriptableObject
    {
        public PickupKind kind;
        [Tooltip("Puntos de vida o de energía que recupera.")]
        [Min(1)] public int amount = 2;

        [Header("Arte")]
        [Tooltip("Frames en bucle. Con uno solo, queda fijo.")]
        public Sprite[] frames;
        public float fps = 8f;

        [Header("Al soltarlo un enemigo")]
        [Tooltip("Segundos antes de desaparecer (los colocados en el nivel no desaparecen).")]
        public float dropLifetime = 8f;
        [Tooltip("Segundos de parpadeo al final.")]
        public float blinkTime = 2f;

        public SfxData sfx;
        [Tooltip("Prefab genérico de pickup (lo asigna el setup).")]
        public Pickup prefab;
    }
}
