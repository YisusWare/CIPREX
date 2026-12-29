using System;
using Game.Abilities;
using Game.Audio;
using Game.Combat;
using Game.Player;
using UnityEngine;

namespace Game.Level
{
    /// <summary>
    /// Coleccionable de habilidad (sección 8.9). Lo recoge cualquier personaje y se desbloquea para su dueño
    /// (el CharacterData que la tiene en abilities). Al recogerlo: el jugador queda en Disabled un momento,
    /// suena el jingle y el HUD muestra el aviso (evento Collected); se guarda en el acto. Si el dueño es
    /// el personaje que se juega, queda seleccionada y la energía se llena. Si ya se tenía, no aparece.
    /// </summary>
    public class AbilityPickup : MonoBehaviour
    {
        [SerializeField] AbilityData ability;
        [Tooltip("Dueño de la habilidad. Se busca solo en el editor (el CharacterData que la tiene en abilities).")]
        [SerializeField] CharacterData owner;
        [Tooltip("Interacciones que hacen falta para llegar (Game/Validate, 8.9).")]
        [SerializeField] ObstacleInteraction[] requires;

        [Header("Aspecto")]
        [SerializeField] SpriteRenderer spriteRenderer;
        [Tooltip("Sube y baja (u).")]
        [SerializeField] float bobHeight = 0.125f;
        [SerializeField] float bobSpeed = 3f;
        [Tooltip("Zona que lo recoge (u), centrada en el objeto.")]
        [SerializeField] Vector2 size = new(1f, 1f);

        [Header("Al recogerlo")]
        [Tooltip("Segundos que el jugador queda sin control. [AJUSTAR]")]
        [SerializeField] float freezeDuration = 1.25f;
        [SerializeField] SfxData collectSfx;

        /// <summary>(habilidad, dueño) — lo usa el HUD para el aviso.</summary>
        public static event Action<AbilityData, CharacterData> Collected;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Collected = null;

        public AbilityData Ability => ability;
        public CharacterData Owner => owner;
        public ObstacleInteraction[] Requires => requires;

        Vector3 basePosition;
        float time;
        bool collected;

        void Start()
        {
            if (ability == null)
            {
                Debug.LogWarning("AbilityPickup sin AbilityData.", this);
                gameObject.SetActive(false);
                return;
            }
            if (owner != null && GameManager.Instance.IsAbilityUnlocked(owner, ability))
            {
                gameObject.SetActive(false); // ya recogido (8.9)
                return;
            }
            basePosition = transform.position;
            if (spriteRenderer != null && ability.icon != null) spriteRenderer.sprite = ability.icon;
        }

        void Update()
        {
            if (collected) return;
            time += Time.deltaTime;
            transform.position = basePosition + Vector3.up * (Mathf.Sin(time * bobSpeed) * bobHeight);
        }

        void FixedUpdate()
        {
            if (collected) return;
            var player = PlayerController.Main;
            if (player == null || !player.IsAlive && !player.IsHurt) return;
            var zone = new Bounds(transform.position, new Vector3(size.x, size.y, 10f));
            var pb = player.Motor.Collider.bounds;
            pb.extents = new Vector3(pb.extents.x, pb.extents.y, 1f);
            if (zone.Intersects(pb)) Collect(player);
        }

        void Collect(PlayerController player)
        {
            collected = true;
            if (spriteRenderer != null) spriteRenderer.enabled = false;
            SfxPlayer.Play(collectSfx);

            if (owner == player.Character)
            {
                // Se selecciona y se guarda (GameManager escucha AbilityUnlocked).
                player.Abilities.Unlock(ability, select: true);
                if (player.Abilities.IsUnlocked(ability)) player.Abilities.Select(ability); // ya la tenía (modo de prueba)
                player.Energy.RefillFull();
            }
            else if (owner != null && !AbilityTestMode.Enabled)
            {
                GameManager.Instance.UnlockAbility(owner, ability);
            }

            Collected?.Invoke(ability, owner);
            player.SetDisabled(true);
            Invoke(nameof(Release), freezeDuration);
        }

        void Release()
        {
            var player = PlayerController.Main;
            if (player != null) player.SetDisabled(false);
            Destroy(gameObject);
        }

#if UNITY_EDITOR
        void OnValidate()
        {
            if (ability == null || (owner != null && Array.IndexOf(owner.abilities ?? Array.Empty<AbilityData>(), ability) >= 0))
                return;
            owner = null;
            foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:CharacterData"))
            {
                var c = UnityEditor.AssetDatabase.LoadAssetAtPath<CharacterData>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
                if (c != null && c.abilities != null && Array.IndexOf(c.abilities, ability) >= 0)
                {
                    owner = c;
                    break;
                }
            }
        }
#endif

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.9f, 0.2f, 0.8f);
            Gizmos.DrawWireCube(transform.position, size);
        }
    }
}
