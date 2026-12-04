using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Game.Level
{
    /// <summary>Una columna de escalera: centro en X y alturas de arriba y de abajo (en el mundo).</summary>
    public struct LadderInfo
    {
        public float centerX;
        /// <summary>Superficie de arriba: donde quedan los pies al salir por arriba.</summary>
        public float topY;
        /// <summary>Base del tile más bajo.</summary>
        public float bottomY;
    }

    /// <summary>
    /// Tilemap de escaleras (capa Ladder, sección 6.3). Las escaleras se pintan como tiles, sin collider.
    /// Al empezar, crea una plataforma de un solo sentido sobre el tile de arriba de cada columna, para
    /// poder pararse encima. Mientras el jugador trepa, esas plataformas se ignoran (Ladders.SetIgnoreTops).
    /// </summary>
    [RequireComponent(typeof(Tilemap))]
    public class LadderTilemap : MonoBehaviour
    {
        static readonly List<LadderTilemap> active = new();
        public static IReadOnlyList<LadderTilemap> Active => active;

        Tilemap map;
        readonly List<Collider2D> tops = new();
        public IReadOnlyList<Collider2D> Tops => tops;

        void Awake()
        {
            map = GetComponent<Tilemap>();
            BuildTops();
        }

        void OnEnable() => active.Add(this);
        void OnDisable() => active.Remove(this);

        void BuildTops()
        {
            var go = new GameObject("LadderTops") { layer = gameObject.layer };
            go.transform.SetParent(transform, false);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Static;
            var effector = go.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;

            map.CompressBounds();
            foreach (var cell in map.cellBounds.allPositionsWithin)
            {
                if (!map.HasTile(cell) || map.HasTile(cell + Vector3Int.up)) continue;
                Vector3 a = map.CellToWorld(cell + Vector3Int.up);
                Vector3 b = map.CellToWorld(cell + Vector3Int.up + Vector3Int.right);
                var edge = go.AddComponent<EdgeCollider2D>();
                edge.usedByEffector = true;
                edge.points = new[]
                {
                    (Vector2)go.transform.InverseTransformPoint(a),
                    (Vector2)go.transform.InverseTransformPoint(b),
                };
                tops.Add(edge);
            }
        }

        /// <summary>La columna de escalera que contiene el punto, si hay una.</summary>
        public bool TryGetLadder(Vector2 point, out LadderInfo info)
        {
            info = default;
            if (map == null) return false;
            var cell = map.WorldToCell(point);
            if (!map.HasTile(cell)) return false;

            var top = cell;
            int guard = 0;
            while (map.HasTile(top + Vector3Int.up) && guard++ < 256) top += Vector3Int.up;
            var bottom = cell;
            guard = 0;
            while (map.HasTile(bottom + Vector3Int.down) && guard++ < 256) bottom += Vector3Int.down;

            info = new LadderInfo
            {
                centerX = map.GetCellCenterWorld(cell).x,
                topY = map.CellToWorld(top + Vector3Int.up).y,
                bottomY = map.CellToWorld(bottom).y,
            };
            return true;
        }
    }

    /// <summary>Consultas sobre todas las escaleras de la escena.</summary>
    public static class Ladders
    {
        public static bool Find(Vector2 point, out LadderInfo info)
        {
            foreach (var ladder in LadderTilemap.Active)
                if (ladder.TryGetLadder(point, out info)) return true;
            info = default;
            return false;
        }

        /// <summary>Mientras se trepa, las plataformas de arriba de las escaleras no deben frenar al jugador.</summary>
        public static void SetIgnoreTops(Collider2D collider, bool ignore)
        {
            if (collider == null) return;
            foreach (var ladder in LadderTilemap.Active)
                foreach (var top in ladder.Tops)
                    if (top != null) Physics2D.IgnoreCollision(collider, top, ignore);
        }
    }
}
