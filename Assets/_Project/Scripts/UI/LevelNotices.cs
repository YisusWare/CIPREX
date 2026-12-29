using Game.Abilities;
using Game.Level;
using Game.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    /// <summary>
    /// Avisos del nivel en el HUD: el coleccionable de habilidad recogido (icono, "Taladro — Veyron", 8.9)
    /// y el contador de prisioneros ("Prisioneros 2/3", 15.2) unos segundos después de rescatar a uno.
    /// </summary>
    public class LevelNotices : MonoBehaviour
    {
        [Header("Coleccionable de habilidad")]
        [SerializeField] GameObject abilityBanner;
        [SerializeField] Image abilityIcon;
        [SerializeField] Text abilityText;
        [SerializeField] float abilityDuration = 2.5f;

        [Header("Prisioneros")]
        [SerializeField] Text prisonerText;
        [SerializeField] float prisonerDuration = 3f;

        float abilityTimer, prisonerTimer;

        void OnEnable()
        {
            AbilityPickup.Collected += OnAbilityCollected;
            Prisoner.RescuedChanged += OnPrisonerRescued;
            if (abilityBanner != null) abilityBanner.SetActive(false);
            if (prisonerText != null) prisonerText.enabled = false;
        }

        void OnDisable()
        {
            AbilityPickup.Collected -= OnAbilityCollected;
            Prisoner.RescuedChanged -= OnPrisonerRescued;
        }

        void OnAbilityCollected(AbilityData ability, CharacterData owner)
        {
            if (abilityBanner == null) return;
            abilityBanner.SetActive(true);
            if (abilityIcon != null)
            {
                abilityIcon.sprite = ability.icon;
                abilityIcon.enabled = ability.icon != null;
            }
            if (abilityText != null)
                abilityText.text = owner != null ? $"{ability.displayName} — {owner.displayName}" : ability.displayName;
            abilityTimer = abilityDuration;
        }

        void OnPrisonerRescued(int rescued, int total)
        {
            if (prisonerText == null) return;
            prisonerText.enabled = true;
            prisonerText.text = $"Prisioneros {rescued}/{total}";
            prisonerTimer = prisonerDuration;
        }

        void Update()
        {
            if (abilityTimer > 0f)
            {
                abilityTimer -= Time.deltaTime;
                if (abilityTimer <= 0f && abilityBanner != null) abilityBanner.SetActive(false);
            }
            if (prisonerTimer > 0f)
            {
                prisonerTimer -= Time.deltaTime;
                if (prisonerTimer <= 0f && prisonerText != null) prisonerText.enabled = false;
            }
        }
    }
}
