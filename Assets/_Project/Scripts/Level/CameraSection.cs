using System.Collections.Generic;
using UnityEngine;

namespace Game.Level
{
    /// <summary>
    /// Zona del nivel que limita la cámara (sección 13): su PolygonCollider2D (trigger) es el área que
    /// puede mostrar la cámara mientras el jugador está dentro. CameraSectionController elige la sección.
    /// Para una sala de jefe, una sección del tamaño de la pantalla (20×11.25 tiles) fija la cámara.
    /// </summary>
    [RequireComponent(typeof(PolygonCollider2D))]
    public class CameraSection : MonoBehaviour
    {
        static readonly List<CameraSection> all = new();
        public static IReadOnlyList<CameraSection> All => all;

        public PolygonCollider2D Shape { get; private set; }

        void Awake()
        {
            Shape = GetComponent<PolygonCollider2D>();
            Shape.isTrigger = true;
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        public bool Contains(Vector2 point) => Shape != null && Shape.OverlapPoint(point);

        void OnDrawGizmos()
        {
            var shape = GetComponent<PolygonCollider2D>();
            if (shape == null) return;
            Gizmos.color = new Color(1f, 0.6f, 1f, 0.7f);
            var pts = shape.points;
            for (int i = 0; i < pts.Length; i++)
                Gizmos.DrawLine(transform.TransformPoint(pts[i] + shape.offset),
                    transform.TransformPoint(pts[(i + 1) % pts.Length] + shape.offset));
        }
    }
}
