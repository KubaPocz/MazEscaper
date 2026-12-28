using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: licznik jako rząd kresek: położone kości budowy (niebieskie) albo użycia przedmiotu (zielone). Kreski ustawia layout rodzica.
    /// Zmienia: tylko własne UI. Używane przez: SettlementUpgradesView, WorkshopRowView.
    /// </summary>
    public class ProgressPipsView : MonoBehaviour
    {
        [Tooltip("Wzor kreski: pierwsza z rzedu, kolejne powstaja z niej.")]
        [SerializeField] private Image pip;

        private readonly List<Image> pips = new List<Image>();

        public void Show(int done, int total)
        {
            Show(done, total, UiColors.Primary);
        }

        public void Show(int done, int total, Color doneColor)
        {
            gameObject.SetActive(true);
            if (pips.Count == 0)
                pips.Add(pip);
            while (pips.Count < total)
                pips.Add(Instantiate(pip, pip.transform.parent));
            for (int i = 0; i < pips.Count; i++)
            {
                pips[i].gameObject.SetActive(i < total);
                UiSkin.PaintFlat(pips[i], i < done ? doneColor : UiColors.ControlBorder, UiSkin.RowScale);
            }
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
