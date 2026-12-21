using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: okno "Na pewno?" przed krokiem, którego gracz mógł nie chcieć (np. koniec dnia z niewydanymi punktami).
    /// Pokazuje tytuł, powód i dwa przyciski; akcję wykonuje dopiero potwierdzenie. "Wroc" zamyka okno (WindowView).
    /// Zmienia: tylko własne UI; skutek gry wykonuje przekazana akcja.
    /// </summary>
    public class ConfirmDialogView : MonoBehaviour
    {
        [SerializeField] private WindowView window;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private Button confirmButton;
        [SerializeField] private TMP_Text confirmLabel;

        private Action pending;

        private void Awake()
        {
            confirmButton.onClick.AddListener(OnConfirmed);
        }

        public bool IsOpen => window.IsOpen;

        public void Ask(string title, string body, string confirmText, Action onConfirm)
        {
            pending = onConfirm;
            titleText.text = title;
            bodyText.text = body;
            confirmLabel.text = confirmText;
            window.Open();
        }

        private void OnConfirmed()
        {
            Action action = pending;
            pending = null;
            window.Close();
            action?.Invoke();
        }
    }
}
