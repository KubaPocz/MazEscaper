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
        private bool inside;
        private bool suppressed;
        private string text = "";

        // Zmiana tekstu przy otwartej podpowiedzi od razu ją odświeża (np. po kliknięciu "+").
        public string Text
        {
            get { return text; }
            set
            {
                text = value ?? "";
                if (!showing || suppressed || TooltipView.Current == null)
                    return;
                if (text.Length == 0)
                    Hide();
                else
                    TooltipView.Current.SetContent(text);
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            inside = true;
            ShowAt(eventData.position);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            inside = false;
            suppressed = false;
            Hide();
        }

        // Węższa podpowiedź (np. TmpLinkTooltip nad ikonką statusu) przejmuje okienko; po jej zejściu wraca ta.
        public void SetSuppressed(bool value, Vector2 screenPosition)
        {
            if (suppressed == value)
                return;
            suppressed = value;
            if (suppressed)
                showing = false;
            else if (inside)
                ShowAt(screenPosition);
        }

        private void ShowAt(Vector2 screenPosition)
        {
            if (suppressed || string.IsNullOrEmpty(Text) || TooltipView.Current == null)
                return;
            TooltipView.Current.Show(Text, screenPosition);
            showing = true;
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
