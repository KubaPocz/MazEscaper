using System;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: pokazuje wskazane obiekty tylko wtedy, gdy kamera patrzy na któreś z podanych miejsc (osada, labirynt, ekipa).
    /// Stoi na obiekcie, który jest zawsze włączony. Zmienia: tylko widoczność wskazanych obiektów.
    /// </summary>
    public class WorldPlaceOnly : MonoBehaviour
    {
        [Serializable]
        private struct Group
        {
            public WorldPlace[] Places;
            public GameObject[] Targets;
        }

        [SerializeField] private WorldCamera worldCamera;
        [SerializeField] private Group[] groups;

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
            foreach (Group group in groups)
            {
                bool shown = Array.IndexOf(group.Places, worldCamera.Place) >= 0;
                foreach (GameObject target in group.Targets)
                    target.SetActive(shown);
            }
        }
    }
}
