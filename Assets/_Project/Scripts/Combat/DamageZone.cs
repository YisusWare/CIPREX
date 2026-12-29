using System.Collections.Generic;
using UnityEngine;

namespace Game.Combat
{
    /// <summary>
    /// Área que se queda un tiempo y daña por tick a una capa (sección 8.7): granada incendiaria, charcos de
    /// ácido, gotas de veneno. Como DamageHitbox, consulta con OverlapBox (no necesita collider).
    /// Con lifetime 0 se queda para siempre. Si tiene frames, los anima en bucle; parpadea antes de irse.
    /// Se puede colocar en la escena (empieza sola) o crear por código y llamar a Activate.
    /// </summary>
    public class DamageZone : MonoBehaviour
    {
        [Tooltip("Tamaño en unidades locales.")]
        [SerializeField] Vector2 size = new(2f, 0.5f);
        [SerializeField] Vector2 offset = new(0f, 0.25f);
        [Tooltip("Capas que reciben daño (EnemyHurtbox o PlayerHurtbox).")]
        [SerializeField] LayerMask targetMask;
        [SerializeField] int damage = 1;
        [Tooltip("Segundos entre golpes al mismo objetivo.")]
        [SerializeField] float tickInterval = 0.5f;
        [Tooltip("Segundos que dura. 0 = para siempre.")]
        [SerializeField] float lifetime = 4f;
        [Tooltip("Segundos de parpadeo al final de su vida.")]
        [SerializeField] float blinkTime = 0.75f;

        [Header("Animación (opcional)")]
        [SerializeField] SpriteRenderer spriteRenderer;
        [SerializeField] Sprite[] frames;
        [SerializeField] float fps = 10f;

        const float BlinkInterval = 0.08f;

        readonly List<Collider2D> results = new();
        readonly Dictionary<IDamageable, float> nextHit = new();
        ContactFilter2D filter;
        GameObject source;
        float elapsed;
        bool activated;

        void Awake()
        {
            filter = new ContactFilter2D();
            filter.SetLayerMask(targetMask);
            filter.useTriggers = true;
        }

        void Start()
        {
            if (!activated) Activate(null);
        }

        /// <summary>Empieza a dañar. Valores negativos = los del prefab.</summary>
        public void Activate(GameObject damageSource, int damageAmount = -1, float lifetimeSeconds = -1f)
        {
            source = damageSource != null ? damageSource : gameObject;
            if (damageAmount >= 0) damage = damageAmount;
            if (lifetimeSeconds >= 0f) lifetime = lifetimeSeconds;
            elapsed = 0f;
            nextHit.Clear();
            activated = true;
        }

        void Update()
        {
            elapsed += Time.deltaTime;

            if (spriteRenderer != null)
            {
                if (frames != null && frames.Length > 0)
                    spriteRenderer.sprite = frames[Mathf.FloorToInt(elapsed * fps) % frames.Length];
                if (lifetime > 0f && blinkTime > 0f && elapsed >= lifetime - blinkTime)
                    spriteRenderer.enabled = Mathf.FloorToInt((elapsed - (lifetime - blinkTime)) / BlinkInterval) % 2 == 0;
            }

            if (lifetime > 0f && elapsed >= lifetime) Destroy(gameObject);
        }

        void FixedUpdate()
        {
            if (!activated) return;
            Vector2 scale = transform.lossyScale;
            Vector2 worldSize = new(Mathf.Abs(size.x * scale.x), Mathf.Abs(size.y * scale.y));
            Vector2 center = transform.TransformPoint(offset);
            int count = Physics2D.OverlapBox(center, worldSize, transform.eulerAngles.z, filter, results);
            float now = Time.time;
            for (int i = 0; i < count; i++)
            {
                var target = results[i].GetComponentInParent<IDamageable>();
                if (target == null) continue;
                if (nextHit.TryGetValue(target, out float t) && now < t) continue;
                nextHit[target] = now + tickInterval;
                Vector2 dir = ((Vector2)results[i].bounds.center - center).normalized;
                target.TakeDamage(new DamageInfo { amount = damage, direction = dir, source = source });
            }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.5f, 0f, 0.8f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(offset, size);
        }
    }
}
