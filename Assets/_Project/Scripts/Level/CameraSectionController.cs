using Game.Player;
using Unity.Cinemachine;
using UnityEngine;

namespace Game.Level
{
    /// <summary>
    /// Cambia el CinemachineConfiner2D a la sección donde está el jugador (sección 13). Si el jugador está
    /// en dos secciones a la vez (zona de traslape), se queda la actual. Va en la Cinemachine Camera.
    /// </summary>
    [RequireComponent(typeof(CinemachineConfiner2D))]
    public class CameraSectionController : MonoBehaviour
    {
        CinemachineConfiner2D confiner;
        CameraSection current;

        public CameraSection Current => current;

        void Awake() => confiner = GetComponent<CinemachineConfiner2D>();

        void LateUpdate()
        {
            var player = PlayerController.Main;
            if (player == null) return;
            Vector2 point = player.Motor.Collider.bounds.center;
            if (current != null && current.isActiveAndEnabled && current.Contains(point)) return;

            foreach (var section in CameraSection.All)
            {
                if (section == current || !section.Contains(point)) continue;
                SetSection(section);
                return;
            }
        }

        void SetSection(CameraSection section)
        {
            current = section;
            confiner.BoundingShape2D = section.Shape;
            confiner.InvalidateBoundingShapeCache();
        }
    }
}
