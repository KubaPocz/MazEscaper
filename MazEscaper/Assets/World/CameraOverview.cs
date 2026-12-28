using System;

namespace World
{
    /// <summary>
    /// Rola: widok całego labiryntu ustawiany w Inspectorze: dokąd dochodzi oddalanie kamery i jak jest wtedy ustawiona.
    /// Pusty (Size 0): kamera nie wyjeżdża poza osadę. Używane przez: CameraFraming, SettlementCamera.
    /// </summary>
    [Serializable]
    public struct CameraOverview
    {
        public float Pitch;
        public float Yaw;
        // Połowa wysokości kadru, w którym mieści się cały labirynt.
        public float Size;
        // Promień labiryntu w metrach.
        public float MapRadius;
        // Mnożnik kadru na ząbek kółka poza osadą: droga jest długa, więc krok większy niż nad osadą.
        public float ZoomStep;

        public bool Exists => Size > 0;
    }
}
