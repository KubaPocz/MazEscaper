using UnityEngine;
using UnityEngine.EventSystems;

namespace UI
{
    /// <summary>
    /// Rola: pokazuje podpowiedź, gdy kursor jest nad obiektem (lub jego dziećmi). Tekst ustawia widok
    /// w Refresh/Render; pusty tekst = brak podpowiedzi. Obiekt potrzebuje grafiki z Raycast Target.
    /// </summary>
    public class TooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private bool showing;
        private string text = "";

        // Zmiana tekstu przy otwartej podpowiedzi od razu ją odświeża (np. po kliknięciu "+").
        public string Text
        {
            get { return text; }
            set
            {
                text = value ?? "";
                if (!showing || TooltipView.Current == null)
                    return;
                if (text.Length == 0)
                    Hide();
                else
                    TooltipView.Current.SetContent(text);
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (string.IsNullOrEmpty(Text) || TooltipView.Current == null)
                return;
            TooltipView.Current.Show(Text, eventData.position);
            showing = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            Hide();
        }

        private void OnDisable()
        {
            Hide();
        }

        private void Hide()
        {
            if (showing && TooltipView.Current != null)
                TooltipView.Current.Hide();
            showing = false;
        }
    }
}
