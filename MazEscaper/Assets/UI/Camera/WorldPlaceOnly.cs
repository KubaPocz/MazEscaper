using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: pokazuje wskazane obiekty tylko wtedy, gdy kamera patrzy na osadę albo tylko na labirynt.
    /// Stoi na obiekcie, który jest zawsze włączony. Zmienia: tylko widoczność wskazanych obiektów.
    /// </summary>
    public class WorldPlaceOnly : MonoBehaviour
    {
        [SerializeField] private WorldCamera worldCamera;
        [SerializeField] private GameObject[] settlement;
        [SerializeField] private GameObject[] labyrinth;

        private void Start()
        {
            worldCamera.PlaceChanged += Apply;
            Apply();
        }

        private void OnDestroy()
        {
            worldCamera.PlaceChanged -= Apply;
        }

        private void Apply()
        {
            Set(settlement, worldCamera.Place == WorldPlace.Settlement);
            Set(labyrinth, worldCamera.Place == WorldPlace.Labyrinth);
        }

        private static void Set(GameObject[] targets, bool shown)
        {
            foreach (GameObject target in targets)
                target.SetActive(shown);
        }
    }
}
