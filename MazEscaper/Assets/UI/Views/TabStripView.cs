using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: zakładki w nagłówku okna; wybrana ma niebieską obwódkę. Co pokazać, decyduje okno.
    /// Zmienia: tylko własne UI; kliknięcie zgłasza numerem zakładki. Używane przez: Warsztat, Dziennik, Pomoc, Labirynt.
    /// </summary>
    public class TabStripView : MonoBehaviour
    {
        [SerializeField] private Button[] tabs;
        [SerializeField] private Image[] fills;
        [SerializeField] private TMP_Text[] labels;

        public event Action<int> Clicked;

        private void Awake()
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                int index = i;
                tabs[i].onClick.AddListener(() => Clicked?.Invoke(index));
            }
        }

        // -1: żadna (np. strona jednej części w Warsztacie).
        public void Select(int current)
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                UiSkin.PaintOutlined(tabs[i].image, fills[i], i == current ? UiColors.Primary : UiColors.ControlBorder,
                    i == current ? UiColors.SelectedFill : UiColors.Row, UiSkin.RowScale);
                labels[i].fontStyle = i == current ? FontStyles.Bold : FontStyles.Normal;
            }
        }

        public void SetLabel(int index, string text)
        {
            labels[index].text = text;
        }
    }
}
