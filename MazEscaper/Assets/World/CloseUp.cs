using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: zbliżenie kamery na przedmiot w osadzie: punkt, na który patrzy, połowa wysokości kadru w metrach i kąty w stopniach.
    /// Tylko dane. Używane przez: SettlementCamera, WorkshopTable.
    /// </summary>
    public readonly struct CloseUp
    {
        public Vector3 Focus { get; }
        public float HalfHeight { get; }
        public float Pitch { get; }
        public float Yaw { get; }
        public float FieldOfView { get; }

        public CloseUp(Vector3 focus, float halfHeight, float pitch, float yaw, float fieldOfView)
        {
            Focus = focus;
            HalfHeight = halfHeight;
            Pitch = pitch;
            Yaw = yaw;
            FieldOfView = fieldOfView;
        }
    }
}
