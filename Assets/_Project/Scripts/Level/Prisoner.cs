using System;
using System.Collections.Generic;
using Game.Audio;
using Game.Combat;
using Game.Player;
using UnityEngine;

namespace Game.Level
{
    /// <summary>
    /// Prisionero (sección 15.2): basta con tocarlo para rescatarlo. Agradece, se va con un teletransporte y
    /// se guarda en el acto. No detiene el juego. Si ya fue rescatado, no aparece.
    /// El contador del nivel (Rescued/Total) cuenta todos los Prisoner de la escena.
    /// </summary>
    public class Prisoner : MonoBehaviour
    {
        [Tooltip("Id único en todo el juego (por ejemplo, forest_p1). Va en MissionData.prisonerIds.")]
        [SerializeField] string id;
        [Tooltip("Interacciones que hacen falta para llegar (Game/Validate, 8.9).")]
        [SerializeField] ObstacleInteraction[] requires;

        [Header("Aspecto")]
        [SerializeField] SpriteRenderer spriteRenderer;
        [SerializeField] Sprite idleSprite;
        [Tooltip("Pose de agradecimiento al rescatarlo.")]
        [SerializeField] Sprite thanksSprite;
        [Tooltip("Zona que lo rescata (u), apoyada en el suelo.")]
        [SerializeField] Vector2 size = new(1f, 1.5f);

        [Header("Rescate")]
        [Tooltip("Segundos de agradecimiento antes del teletransporte.")]
        [SerializeField] float thanksDuration = 0.6f;
        [Tooltip("Segundos del teletransporte (sube y parpadea).")]
        [SerializeField] float teleportDuration = 0.4f;
        [SerializeField] SfxData rescueSfx;

        static readonly List<Prisoner> inLevel = new();

        /// <summary>Prisioneros del nivel actual.</summary>
        public static int Total => inLevel.Count;
        /// <summary>Rescatados en este nivel (incluye los de partidas anteriores).</summary>
        public static int Rescued { get; private set; }
        /// <summary>(rescatados, total) al rescatar uno.</summary>
        public static event Action<int, int> RescuedChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            inLevel.Clear();
            Rescued = 0;
            RescuedChanged = null;
        }

        public string Id => id;
        public ObstacleInteraction[] Requires => requires;

        bool rescued;
        float timer;
        Vector3 startPosition;

        void Awake()
        {
            inLevel.Add(this);
            if (GameManager.Instance.IsPrisonerRescued(id))
            {
                rescued = true;
                Rescued++;
                gameObject.SetActive(false);
            }
            else if (spriteRenderer != null && idleSprite != null) spriteRenderer.sprite = idleSprite;
        }

        void OnDestroy()
        {
            if (inLevel.Remove(this) && rescued) Rescued = Mathf.Max(0, Rescued - 1);
        }

        void FixedUpdate()
        {
            if (rescued) return;
            var player = PlayerController.Main;
            if (player == null || !player.IsAlive && !player.IsHurt) return;
            var zone = new Bounds(transform.position + Vector3.up * (size.y * 0.5f), new Vector3(size.x, size.y, 10f));
            var pb = player.Motor.Collider.bounds;
            pb.extents = new Vector3(pb.extents.x, pb.extents.y, 1f);
            if (zone.Intersects(pb)) Rescue();
        }

        void Rescue()
        {
            rescued = true;
            Rescued++;
            timer = 0f;
            startPosition = transform.position;
            if (spriteRenderer != null && thanksSprite != null) spriteRenderer.sprite = thanksSprite;
            SfxPlayer.Play(rescueSfx, transform.position);
            GameManager.Instance.RescuePrisoner(id);
            RescuedChanged?.Invoke(Rescued, Total);
        }

        void Update()
        {
            if (!rescued) return;
            timer += Time.deltaTime;
            if (timer < thanksDuration) return;

            // Teletransporte: sube rápido y parpadea, luego se va (no se destruye: cuenta para Total).
            float t = (timer - thanksDuration) / teleportDuration;
            transform.position = startPosition + Vector3.up * (t * t * 3f);
            if (spriteRenderer != null) spriteRenderer.enabled = Mathf.FloorToInt(t * 12f) % 2 == 0;
            if (t >= 1f) gameObject.SetActive(false);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.4f, 1f, 0.8f, 0.8f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * (size.y * 0.5f), new Vector3(size.x, size.y, 0f));
        }
    }
}
