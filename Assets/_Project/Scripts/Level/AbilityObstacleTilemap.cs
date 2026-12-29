using System.Collections.Generic;
using Game.Abilities;
using Game.Audio;
using Game.Combat;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Game.Level
{
    /// <summary>
    /// Obstáculo de habilidad en un Tilemap de la capa AbilityObstacle (sección 15.2). Pide una interacción
    /// (Break, Melt, Extinguish…) y se destruye celda por celda:
    /// - Instant: la celda tocada se borra al instante (bloques con el taladro, fuego con el agua).
    /// - Heat: la celda acumula calor mientras la tocan (lanzallamas), cambia de tile por etapas y se funde
    ///   al llegar a meltTime. Si se deja de calentar, se enfría.
    /// Las celdas destruidas no vuelven al morir (solo al reiniciar la misión).
    /// </summary>
    [RequireComponent(typeof(Tilemap))]
    public class AbilityObstacleTilemap : MonoBehaviour, IAbilityObstacle
    {
        public enum DestroyMode { Instant, Heat }

        [Tooltip("Interacción que pide (la habilidad la debe tener en obstacleInteractions).")]
        [SerializeField] ObstacleInteraction requiredInteraction;
        [SerializeField] DestroyMode mode = DestroyMode.Instant;

        [Header("Calor (modo Heat)")]
        [Tooltip("Segundos de llama continua para fundir una celda. [AJUSTAR]")]
        [SerializeField] float meltTime = 0.75f;
        [Tooltip("Calor que pierde por segundo sin llama. [AJUSTAR]")]
        [SerializeField] float coolPerSecond = 0.5f;
        [Tooltip("Tiles por etapa de calor, de menos a más (caliente, al rojo vivo…). El tile original es la etapa 0.")]
        [SerializeField] TileBase[] heatStages;

        [Header("Al destruirse")]
        [SerializeField] Explosion destroyVfx;
        [SerializeField] SfxData destroySfx;

        class HeatCell
        {
            public float heat;
            public TileBase original;
            public int stage;
            public int lastFrame;
        }

        Tilemap map;
        readonly Dictionary<Vector3Int, HeatCell> hot = new();
        readonly List<Vector3Int> toRemove = new();

        public ObstacleInteraction RequiredInteraction => requiredInteraction;

        void Awake() => map = GetComponent<Tilemap>();

        public bool TryInteract(Vector2 hitPoint, Vector2 direction, AbilityData ability, float dt)
        {
            if (ability == null || requiredInteraction == null || !ability.HasInteraction(requiredInteraction))
                return false;
            if (!FindCell(hitPoint, direction, out var cell)) return true;

            if (mode == DestroyMode.Instant)
            {
                DestroyCell(cell);
                return true;
            }

            if (!hot.TryGetValue(cell, out var h))
            {
                h = new HeatCell { original = map.GetTile(cell) };
                hot[cell] = h;
            }
            h.heat += dt;
            h.lastFrame = Time.frameCount;
            if (h.heat >= meltTime)
            {
                hot.Remove(cell);
                DestroyCell(cell);
                return true;
            }
            SetStage(cell, h);
            return true;
        }

        void Update()
        {
            if (hot.Count == 0) return;
            toRemove.Clear();
            foreach (var pair in hot)
            {
                var h = pair.Value;
                if (h.lastFrame >= Time.frameCount - 1) continue; // la están calentando
                h.heat -= coolPerSecond * Time.deltaTime;
                if (h.heat <= 0f)
                {
                    h.heat = 0f;
                    SetStage(pair.Key, h);
                    toRemove.Add(pair.Key);
                }
                else SetStage(pair.Key, h);
            }
            foreach (var c in toRemove) hot.Remove(c);
        }

        void SetStage(Vector3Int cell, HeatCell h)
        {
            int count = heatStages != null ? heatStages.Length : 0;
            // Etapa 0 = tile original; 1..count = heatStages repartidos en el calor.
            int stage = count == 0 ? 0 : Mathf.Clamp(Mathf.FloorToInt(h.heat / meltTime * (count + 1)), 0, count);
            if (stage == h.stage) return;
            h.stage = stage;
            map.SetTile(cell, stage == 0 ? h.original : heatStages[stage - 1]);
        }

        /// <summary>La celda con tile en el punto de impacto (un poco hacia dentro en la dirección del golpe).</summary>
        bool FindCell(Vector2 point, Vector2 direction, out Vector3Int cell)
        {
            Vector2 dir = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.zero;
            foreach (float d in new[] { 0.05f, 0.2f, 0f, -0.05f })
            {
                cell = map.WorldToCell(point + dir * d);
                if (map.HasTile(cell)) return true;
            }
            // Golpe justo en una esquina: busca en las celdas vecinas del punto.
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    cell = map.WorldToCell(point + new Vector2(dx, dy) * 0.05f);
                    if (map.HasTile(cell)) return true;
                }
            cell = default;
            return false;
        }

        void DestroyCell(Vector3Int cell)
        {
            if (!map.HasTile(cell)) return;
            map.SetTile(cell, null);
            Vector3 center = map.GetCellCenterWorld(cell);
            if (destroyVfx != null)
            {
                var fx = Instantiate(destroyVfx, center, Quaternion.identity);
                fx.Explode(center, 0f, 0, default, null); // solo visual
            }
            SfxPlayer.Play(destroySfx, center, cullOffscreen: true);
        }
    }
}
