using UnityEngine;

namespace Game.Enemies
{
    /// <summary>
    /// Robot volador (14.1): recorre sus puntos de vuelo en bucle y dispara al jugador cuando lo ve.
    /// Los puntos son los hijos de waypoints, colocados en la escena; se leen al empezar.
    /// </summary>
    public class FlyerBrain : EnemyBrain
    {
        [SerializeField] EnemyWeapon weapon;
        [Tooltip("Hijos con los puntos de vuelo (posiciones en la escena). Si no hay, se queda en su lugar.")]
        [SerializeField] Transform waypoints;
        [SerializeField] float pauseAtPoint = 0.5f;

        protected override void Build()
        {
            Vector2[] points;
            if (waypoints != null && waypoints.childCount > 0)
            {
                points = new Vector2[waypoints.childCount];
                for (int i = 0; i < points.Length; i++) points[i] = waypoints.GetChild(i).position;
            }
            else
            {
                points = new[] { (Vector2)transform.position };
            }

            float range = enemy.Data.detectionRange;
            DefaultState = new EnemyFlyToPointsState(enemy, points, pauseAtPoint, weapon, () => SeesPlayer(range));
            AlertState = DefaultState;
        }

#if UNITY_EDITOR
        void OnDrawGizmosSelected()
        {
            if (waypoints == null) return;
            Gizmos.color = Color.cyan;
            for (int i = 0; i < waypoints.childCount; i++)
            {
                Vector3 a = waypoints.GetChild(i).position;
                Vector3 b = waypoints.GetChild((i + 1) % waypoints.childCount).position;
                Gizmos.DrawWireSphere(a, 0.2f);
                Gizmos.DrawLine(a, b);
            }
        }
#endif
    }
}
