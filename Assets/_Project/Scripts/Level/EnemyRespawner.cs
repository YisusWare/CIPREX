using System.Collections.Generic;
using Game.Enemies;
using Game.Pickups;
using Game.Player;
using UnityEngine;

namespace Game.Level
{
    /// <summary>
    /// Al reaparecer el jugador después de morir, los enemigos del nivel vuelven a su sitio con la vida
    /// llena (14.1) y se quitan los pickups que soltaron. Al cargar la escena guarda una copia apagada de
    /// cada enemigo colocado (antes de que corra su Awake); al reaparecer destruye todos los enemigos
    /// vivos o muriendo y crea copias nuevas. Los obstáculos destruidos no vuelven (15.2).
    /// </summary>
    [DefaultExecutionOrder(-500)]
    public class EnemyRespawner : MonoBehaviour
    {
        struct Entry
        {
            public GameObject template;
            public Transform parent;
            public string name;
        }

        readonly List<Entry> entries = new();
        Transform templates;

        void Awake()
        {
            var holder = new GameObject("EnemyTemplates");
            holder.SetActive(false);
            holder.transform.SetParent(transform, false);
            templates = holder.transform;

            foreach (var enemy in FindObjectsByType<Enemy>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                var go = enemy.gameObject;
                var copy = Instantiate(go, go.transform.position, go.transform.rotation, templates);
                copy.name = go.name;
                entries.Add(new Entry { template = copy, parent = go.transform.parent, name = go.name });
            }
        }

        void OnEnable() => PlayerController.Respawned += OnPlayerRespawned;
        void OnDisable() => PlayerController.Respawned -= OnPlayerRespawned;

        void OnPlayerRespawned(PlayerController player)
        {
            foreach (var enemy in FindObjectsByType<Enemy>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                Destroy(enemy.gameObject);
            foreach (var e in entries)
            {
                var copy = Instantiate(e.template, e.template.transform.position, e.template.transform.rotation, e.parent);
                copy.name = e.name;
            }
            Pickup.ClearDropped();
        }
    }
}
