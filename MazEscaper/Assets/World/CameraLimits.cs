using System;

namespace World
{
    /// <summary>
    /// Rola: granice kamery ustawiane w Inspectorze: połowa boku mapy i zakres przybliżenia (metry).
    /// Używane przez: CameraFraming, SettlementCamera.
    /// </summary>
    [Serializable]
    public struct CameraLimits
    {
        public float MapHalfSide;
        public float MinSize;
        public float MaxSize;
        // Mnożnik kadru na jeden ząbek kółka myszy, np. 0.88.
        public float ZoomStep;
    }
}
