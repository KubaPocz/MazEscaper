using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: brama, przez którą osadnicy uciekają na ekranie wygranej. Ustawia przy niej punkty osadników
    /// (dzieci tego obiektu) i mówi, jak obrócić kamerę, żeby każda brama wyglądała tak samo.
    /// Zmienia: własne położenie i widoczność drzew, które zasłaniałyby osadników. Używane przez: SettlementWallsView, SceneShots, SettlersView.
    /// </summary>
    public class EscapeGate : MonoBehaviour
    {
        [Tooltip("O ile metrów dalej od bramy osadnicy zaczynają marsz do swoich punktów.")]
        [SerializeField] private float walk = 14;
        [Tooltip("Drzewa i skały osady.")]
        [SerializeField] private Transform scenery;
        [Tooltip("Pas między osadnikami a kamerą: środek, w bok i w głąb osady.")]
        [SerializeField] private Vector2 clearFrom = new Vector2(0, 9);
        [SerializeField] private float clearLength = 18;
        [SerializeField] private float clearHalfWidth = 7;
        [Tooltip("Niższe rzeczy niczego nie zasłaniają.")]
        [SerializeField] private float clearHeight = 2;

        public Vector3 WalkStart => transform.forward * -walk;

        /// <summary>Obrót boku z bramą: 0, 90, 180 albo 270 stopni.</summary>
        public float Turn { get; private set; }

        // Oś Z patrzy na zewnątrz osady.
        public void PlaceAt(SettlementWallPiece gate, float wallLine)
        {
            Turn = gate.Turn;
            transform.SetPositionAndRotation(gate.Rotation * new Vector3(gate.Offset, 0, -wallLine), gate.Rotation * Quaternion.Euler(0, 180, 0));
        }

        /// <summary>Chowa wysokie rzeczy między osadnikami a kamerą, która patrzy w podaną stronę.</summary>
        public void ClearView(Vector3 cameraForward)
        {
            Vector2 toCamera = -new Vector2(cameraForward.x, cameraForward.z).normalized;
            Vector2 start = PointInside(clearFrom);
            foreach (Renderer model in scenery.GetComponentsInChildren<Renderer>())
            {
                Bounds bounds = model.bounds;
                if (bounds.size.y < clearHeight)
                    continue;
                Vector2 way = new Vector2(bounds.center.x, bounds.center.z) - start;
                float along = Vector2.Dot(way, toCamera);
                float aside = Mathf.Abs(way.x * toCamera.y - way.y * toCamera.x);
                if (along > -clearHalfWidth && along < clearLength && aside < clearHalfWidth)
                    model.enabled = false;
            }
        }

        // aside: w prawo, patrząc od bramy na osadę, i metry w głąb osady.
        public Vector2 PointInside(Vector2 aside)
        {
            Vector3 point = transform.TransformPoint(new Vector3(-aside.x, 0, -aside.y));
            return new Vector2(point.x, point.z);
        }
    }
}
