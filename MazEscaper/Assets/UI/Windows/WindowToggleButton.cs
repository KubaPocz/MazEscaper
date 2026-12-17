using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>Rola: przycisk (np. na górnym pasku), który otwiera i zamyka wskazane okno.</summary>
    [RequireComponent(typeof(Button))]
    public class WindowToggleButton : MonoBehaviour
    {
        [SerializeField] private WindowView window;

        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(window.Toggle);
        }
    }
}
