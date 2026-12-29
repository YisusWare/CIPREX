using System.Collections.Generic;
using Game.Audio;
using Game.Player;
using UnityEngine;

namespace Game.Pickups
{
    /// <summary>
    /// Pickup de vida o de energía (sección 10.2). Cae con gravedad y se apoya en el suelo. Se recoge al
    /// tocar el collider del jugador (consulta por bounds: no depende de la matriz de colisiones).
    /// Los que suelta un enemigo (Spawn) desaparecen tras unos segundos; los colocados en el nivel, no.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class Pickup : MonoBehaviour
    {
        [SerializeField] PickupData data;
        [SerializeField] SpriteRenderer spriteRenderer;
        [Tooltip("Velocidad hacia arriba al soltarlo un enemigo (u/s).")]
        [SerializeField] float dropHop = 5f;

        const float BlinkInterval = 0.08f;
        static readonly List<Pickup> dropped = new();

        Rigidbody2D rb;
        BoxCollider2D box;
        float elapsed;
        bool isDrop;

        public PickupData Data => data;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => dropped.Clear();

        /// <summary>Lo usan los enemigos al morir (drops de EnemyData).</summary>
        public static Pickup Spawn(PickupData data, Vector2 position)
        {
            if (data == null || data.prefab == null) return null;
            var p = Instantiate(data.prefab, position, Quaternion.identity);
            p.data = data;
            p.isDrop = true;
            p.ApplyData();
            p.rb.linearVelocity = new Vector2(0f, p.dropHop);
            dropped.Add(p);
            return p;
        }

        /// <summary>Quita los pickups que soltaron los enemigos (al reaparecer el jugador).</summary>
        public static void ClearDropped()
        {
            foreach (var p in dropped)
                if (p != null) Destroy(p.gameObject);
            dropped.Clear();
        }

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            box = GetComponent<BoxCollider2D>();
            ApplyData();
        }

        void OnDestroy() => dropped.Remove(this);

        void ApplyData()
        {
            if (data == null || spriteRenderer == null || data.frames == null || data.frames.Length == 0) return;
            var sprite = data.frames[0];
            spriteRenderer.sprite = sprite;
            // La caja toma el tamaño del sprite (pivote abajo al centro).
            Vector2 size = sprite.bounds.size;
            box.size = size;
            box.offset = new Vector2(sprite.bounds.center.x, sprite.bounds.center.y);
        }

        void Update()
        {
            if (data == null) return;
            elapsed += Time.deltaTime;

            if (spriteRenderer != null && data.frames != null && data.frames.Length > 1)
                spriteRenderer.sprite = data.frames[Mathf.FloorToInt(elapsed * data.fps) % data.frames.Length];

            if (!isDrop) return;
            float blinkStart = data.dropLifetime - data.blinkTime;
            if (spriteRenderer != null && elapsed >= blinkStart)
                spriteRenderer.enabled = Mathf.FloorToInt((elapsed - blinkStart) / BlinkInterval) % 2 == 0;
            if (elapsed >= data.dropLifetime) Destroy(gameObject);
        }

        void FixedUpdate()
        {
            var player = PlayerController.Main;
            if (data == null || player == null || !(player.IsAlive || player.IsHurt)) return;
            if (!box.bounds.Intersects(player.Motor.Collider.bounds)) return;

            if (data.kind == PickupKind.Health) player.Health.Heal(data.amount);
            else player.Energy.Refill(data.amount);
            SfxPlayer.Play(data.sfx, transform.position);
            Destroy(gameObject);
        }
    }
}
