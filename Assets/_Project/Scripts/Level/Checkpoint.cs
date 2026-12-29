using Game.Audio;
using Game.Player;
using UnityEngine;

namespace Game.Level
{
    /// <summary>
    /// Checkpoint (sección 15.2): al pasar el jugador por su zona, se vuelve el punto de reaparición.
    /// Solo cuenta si su orden es mayor que el del último activado (no se retrocede al volver atrás).
    /// No recarga vida ni energía (8.6). Solo existe mientras se juega la misión (no se guarda).
    /// El jugador reaparece en la posición de este objeto (los pies).
    /// </summary>
    public class Checkpoint : MonoBehaviour
    {
        [Tooltip("Orden en el nivel (de izquierda a derecha). Uno con orden menor no reemplaza al actual.")]
        [SerializeField] int order;
        [Tooltip("Zona que lo activa, centrada en el objeto y apoyada en el suelo (u).")]
        [SerializeField] Vector2 triggerSize = new(1f, 4f);

        [Header("Aspecto")]
        [SerializeField] SpriteRenderer spriteRenderer;
        [SerializeField] Sprite inactiveSprite;
        [SerializeField] Sprite activeSprite;
        [SerializeField] SfxData activateSfx;

        static Checkpoint current;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => current = null;

        public bool IsActive => current == this;

        Bounds TriggerBounds =>
            new(transform.position + Vector3.up * (triggerSize.y * 0.5f), new Vector3(triggerSize.x, triggerSize.y, 1f));

        void Start() => Refresh();

        void OnDestroy()
        {
            if (current == this) current = null;
        }

        void FixedUpdate()
        {
            if (IsActive || (current != null && current.order >= order)) return;
            var player = PlayerController.Main;
            if (player == null || !player.IsAlive && !player.IsHurt) return;

            var playerBounds = player.Motor.Collider.bounds;
            playerBounds.extents = new Vector3(playerBounds.extents.x, playerBounds.extents.y, 1f);
            if (!TriggerBounds.Intersects(playerBounds)) return;

            var previous = current;
            current = this;
            player.RespawnPoint = transform.position;
            if (previous != null) previous.Refresh();
            Refresh();
            SfxPlayer.Play(activateSfx, transform.position);
        }

        void Refresh()
        {
            if (spriteRenderer == null) return;
            var sprite = IsActive ? activeSprite : inactiveSprite;
            if (sprite != null) spriteRenderer.sprite = sprite;
        }

        void OnDrawGizmos()
        {
            var b = TriggerBounds;
            Gizmos.color = IsActive ? new Color(0.3f, 1f, 0.4f, 0.9f) : new Color(0.3f, 0.8f, 1f, 0.6f);
            Gizmos.DrawWireCube(b.center, b.size);
        }
    }
}
