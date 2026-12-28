using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: rachunki kamery izometrycznej (GDD 1.2): na jaki punkt ziemi patrzy i ile świata widać.
    /// Punkt ziemi to (x, z) świata, Size to połowa wysokości kadru w metrach. Przesunięcia podaje się w pikselach ekranu.
    /// Zmienia: tylko własny stan. Używane przez: SettlementCamera.
    /// </summary>
    public class CameraFraming
    {
        private readonly CameraLimits limits;
        // Kierunki ekranu na ziemi: w prawo i w głąb.
        private readonly Vector2 screenRight;
        private readonly Vector2 screenUp;

        public Vector2 Focus { get; private set; }
        public float Size { get; private set; }

        public CameraFraming(CameraLimits limits, float pitch, float yaw, Vector2 focus, float size)
        {
            this.limits = limits;
            float yawRadians = yaw * Mathf.Deg2Rad;
            screenRight = new Vector2(Mathf.Cos(yawRadians), -Mathf.Sin(yawRadians));
            // Ziemia jest pochylona względem ekranu, więc metr w głąb zajmuje mniej pikseli niż metr w bok.
            screenUp = new Vector2(Mathf.Sin(yawRadians), Mathf.Cos(yawRadians)) / Mathf.Sin(pitch * Mathf.Deg2Rad);
            Size = ClampSize(size);
            Focus = ClampFocus(focus);
        }

        // Kamera jedzie o tyle pikseli w prawo i w górę ekranu.
        public void Pan(Vector2 pixels, float screenHeight)
        {
            Focus = ClampFocus(Focus + ToGround(pixels, screenHeight));
        }

        // Dodatni krok przybliża. Punkt pod kursorem zostaje w miejscu; kursor liczony od środka ekranu.
        public void Zoom(float steps, Vector2 cursorFromCenter, float screenHeight)
        {
            Vector2 before = ToGround(cursorFromCenter, screenHeight);
            Size = ClampSize(Size * Mathf.Pow(limits.ZoomStep, steps));
            Focus = ClampFocus(Focus + before - ToGround(cursorFromCenter, screenHeight));
        }

        private Vector2 ToGround(Vector2 pixels, float screenHeight)
        {
            float metersPerPixel = 2 * Size / screenHeight;
            return (screenRight * pixels.x + screenUp * pixels.y) * metersPerPixel;
        }

        private float ClampSize(float size)
        {
            return Mathf.Clamp(size, limits.MinSize, limits.MaxSize);
        }

        // Im szerszy kadr, tym bliżej środka mapy musi zostać, żeby nie pokazywać pustki za krawędzią.
        private Vector2 ClampFocus(Vector2 focus)
        {
            float reach = Mathf.Max(0, limits.MapHalfSide - Size);
            return new Vector2(Mathf.Clamp(focus.x, -reach, reach), Mathf.Clamp(focus.y, -reach, reach));
        }
    }
}
