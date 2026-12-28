using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: rachunki kamery izometrycznej (GDD 1.2): na jaki punkt ziemi patrzy, ile świata widać i pod jakim kątem.
    /// Punkt ziemi to (x, z) świata, Size to połowa wysokości kadru w metrach. Przesunięcia podaje się w pikselach ekranu.
    /// Nad osadą kąt jest stały; dalej kamera płynnie obraca się do widoku całego labiryntu (CameraOverview).
    /// Zmienia: tylko własny stan. Używane przez: SettlementCamera.
    /// </summary>
    public class CameraFraming
    {
        // Na jakiej części oddalania kamera może już patrzeć na cały labirynt, a nie tylko na osadę.
        private const float ReachGrowth = 0.4f;
        // Bliżej celu niż ta część przelot się kończy.
        private const float FlightEnd = 0.002f;

        private readonly CameraLimits limits;
        private readonly CameraOverview overview;
        private readonly float nearPitch;
        private readonly float nearYaw;

        /// <summary>Kamera może z bliska patrzeć także poza osadę (na ekipę w labiryncie).</summary>
        public bool Roams { get; set; }
        public Vector2 Focus { get; private set; }
        public float Size { get; private set; }

        public CameraFraming(CameraLimits limits, float pitch, float yaw, Vector2 focus, float size, CameraOverview overview = default)
        {
            this.limits = limits;
            this.overview = overview;
            nearPitch = pitch;
            nearYaw = yaw;
            Size = ClampSize(size);
            Focus = ClampFocus(focus);
        }

        /// <summary>0 nad osadą, 1 nad całym labiryntem. Każdy ząbek kółka to tyle samo.</summary>
        public float Distance
        {
            get { return overview.Exists ? Mathf.Clamp01(Mathf.Log(Size / limits.MaxSize) / Mathf.Log(overview.Size / limits.MaxSize)) : 0; }
        }

        public float Pitch => Mathf.Lerp(nearPitch, overview.Pitch, Turn);
        public float Yaw => Mathf.LerpAngle(nearYaw, overview.Yaw, Turn);

        private float Turn => Mathf.SmoothStep(0, 1, Distance);

        // Kamera jedzie o tyle pikseli w prawo i w górę ekranu.
        public void Pan(Vector2 pixels, float screenHeight)
        {
            Focus = ClampFocus(Focus + ToGround(pixels, screenHeight));
        }

        // Dodatni krok przybliża. Punkt pod kursorem zostaje w miejscu; kursor liczony od środka ekranu.
        public void Zoom(float steps, Vector2 cursorFromCenter, float screenHeight)
        {
            Vector2 before = ToGround(cursorFromCenter, screenHeight);
            Size = ClampSize(Size * Mathf.Pow(StepAt(steps), steps));
            Focus = ClampFocus(Focus + before - ToGround(cursorFromCenter, screenHeight));
        }

        // Kawałek przelotu do kadru; part to część pozostałej drogi. Zwraca true, gdy kamera już tam jest.
        public bool FlyTowards(Vector2 focus, float size, float part)
        {
            float left = Mathf.Log(size / Size);
            bool arrived = Mathf.Abs(left) < FlightEnd && Vector2.Distance(focus, Focus) < size * FlightEnd;
            Size = ClampSize(arrived ? size : Size * Mathf.Exp(left * part));
            Focus = ClampFocus(arrived ? focus : Vector2.Lerp(Focus, focus, part));
            return arrived;
        }

        private float StepAt(float steps)
        {
            bool overSettlement = Size < limits.MaxSize || Size == limits.MaxSize && steps > 0;
            return overview.Exists && !overSettlement ? overview.ZoomStep : limits.ZoomStep;
        }

        /// <summary>O ile metrów ziemi przesuwa się obraz po ruchu o tyle pikseli w prawo i w górę ekranu.</summary>
        public Vector2 ToGround(Vector2 pixels, float screenHeight)
        {
            float yaw = Yaw * Mathf.Deg2Rad;
            var right = new Vector2(Mathf.Cos(yaw), -Mathf.Sin(yaw));
            // Ziemia jest pochylona względem ekranu, więc metr w głąb zajmuje mniej pikseli niż metr w bok.
            Vector2 up = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw)) / Mathf.Sin(Pitch * Mathf.Deg2Rad);
            float metersPerPixel = 2 * Size / screenHeight;
            return (right * pixels.x + up * pixels.y) * metersPerPixel;
        }

        private float ClampSize(float size)
        {
            return Mathf.Clamp(size, limits.MinSize, overview.Exists ? overview.Size : limits.MaxSize);
        }

        // Im szerszy kadr, tym bliżej środka mapy musi zostać, żeby nie pokazywać pustki za krawędzią.
        private Vector2 ClampFocus(Vector2 focus)
        {
            float edge = Roams ? overview.MapRadius : overview.Exists ? Mathf.Lerp(limits.MapHalfSide, overview.MapRadius, Distance / ReachGrowth) : limits.MapHalfSide;
            float reach = Mathf.Max(0, edge - Size);
            return new Vector2(Mathf.Clamp(focus.x, -reach, reach), Mathf.Clamp(focus.y, -reach, reach));
        }
    }
}
