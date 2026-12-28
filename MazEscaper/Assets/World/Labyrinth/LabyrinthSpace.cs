using Core;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: przelicza punkt mapy (środek osady to 0, promień labiryntu to 1) na metry świata i z powrotem.
    /// Góra mapy to oś X świata, bo w tę stronę patrzy kamera nad całym labiryntem.
    /// Zmienia: nic (czyste funkcje). Używane przez: widoki labiryntu 3D.
    /// </summary>
    public static class LabyrinthSpace
    {
        // Połowa boku osady 3D; z niej wynika skala, więc mur na mapie wypada dokładnie na murze osady.
        public const float SettlementHalfSide = 64;
        public const float Radius = SettlementHalfSide / (float)RingGeometry.SettlementHalfSide;

        public static Vector3 ToWorld(Vector2 mapPoint, float height = 0)
        {
            return new Vector3(mapPoint.y * Radius, height, -mapPoint.x * Radius);
        }

        public static Vector2 ToMap(Vector3 worldPoint)
        {
            return new Vector2(-worldPoint.z, worldPoint.x) / Radius;
        }
    }
}
