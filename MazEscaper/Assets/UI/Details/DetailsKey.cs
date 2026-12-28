using UnityEngine;
using UnityEngine.InputSystem;

namespace UI
{
    /// <summary>
    /// Rola: przytrzymany klawisz (domyślnie Shift) pokazuje szczegóły w całym interfejsie. Puszczenie klawisza
    /// albo wyjście z okna gry je chowa.
    /// Zmienia: DetailsMode. Klawisz ustawia się w UiControls.inputactions.
    /// </summary>
    public class DetailsKey : MonoBehaviour
    {
        [SerializeField] private InputActionReference action;

        private void OnEnable()
        {
            action.action.performed += OnPressed;
            action.action.canceled += OnReleased;
            action.action.Enable();
        }

        private void OnDisable()
        {
            action.action.performed -= OnPressed;
            action.action.canceled -= OnReleased;
            action.action.Disable();
            DetailsMode.Set(false);
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
                DetailsMode.Set(false);
        }

        private void OnPressed(InputAction.CallbackContext context)
        {
            DetailsMode.Set(true);
        }

        private void OnReleased(InputAction.CallbackContext context)
        {
            DetailsMode.Set(false);
        }
    }
}
