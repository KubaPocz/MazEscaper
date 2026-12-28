using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: kto gdzie stoi w ekipie: w marszu luźnym szeregiem, na noclegu dookoła ogniska.
    /// Odległości podane dla postaci w skali 1. Zmienia: nic (czyste funkcje). Używane przez: ExpeditionCrewView.
    /// </summary>
    public static class CrewFormation
    {
        private const float SideStep = 1.7f;
        private const float MaxWidth = 5f;
        private const float DepthStep = 0.9f;
        private const float CampRadius = 2.1f;

        // Szereg w poprzek ekranu, co druga osoba krok z tyłu: tabliczka nad jedną nie zasłania wtedy drugiej.
        // x w prawo ekranu, z w głąb; szerokość mieści się w korytarzu.
        public static Vector3 InMarch(int index, int count)
        {
            float step = count > 1 ? Mathf.Min(SideStep, MaxWidth / (count - 1)) : 0;
            return new Vector3((index - (count - 1) / 2f) * step, 0, index % 2 == 0 ? DepthStep : -DepthStep);
        }

        public static Vector3 AtCamp(int index, int count)
        {
            return Quaternion.Euler(0, 360f * index / count, 0) * Vector3.forward * CampRadius;
        }
    }
}
