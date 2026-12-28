using TMPro;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: wiersz "nazwa ... wartość" w panelu planu wyprawy. Zmienia: tylko własne UI. Używane przez: ExpeditionPlanView, ExpeditionRoadView, ZoneCardView.
    /// </summary>
    public class InfoRowView : MonoBehaviour
    {
        [SerializeField] private TMP_Text caption;
        [SerializeField] private TMP_Text value;

        public void Show(string captionText, string valueText)
        {
            gameObject.SetActive(true);
            caption.text = captionText;
            value.text = valueText;
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
