using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: miejsce, w którym leży położona kość. Chowa się samo miejsce, nie kość: trzymana przez gracza kość
    /// musi zostać włączona do końca przeciągania. Używane przez: PlaceCrewView.
    /// </summary>
    public class PlaceDieView : MonoBehaviour
    {
        [SerializeField] private DieView die;

        public DieView Die => die;
    }
}
