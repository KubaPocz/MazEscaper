using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: postęp budowy jako rząd kresek, po jednej na kość: niebieskie są położone. Kreski ustawia layout rodzica.
    /// Zmienia: tylko własne UI. Używane przez: SettlementUpgradeRowView, SettlementUpgradesView, SettlementCardView.
    /// </summary>
    public class ProgressPipsView : MonoBehaviour
    {
        [Tooltip("Wzor kreski: pierwsza z rzedu, kolejne powstaja z niej.")]
        [SerializeField] private Image pip;

        private readonly List<Image> pips = new List<Image>();

        public void Show(int done, int total)
        {
            gameObject.SetActive(true);
            if (pips.Count == 0)
                pips.Add(pip);
            while (pips.Count < total)
                pips.Add(Instantiate(pip, pip.transform.parent));
            for (int i = 0; i < pips.Count; i++)
            {
                pips[i].gameObject.SetActive(i < total);
                UiSkin.PaintFlat(pips[i], i < done ? UiColors.Primary : UiColors.ControlBorder, UiSkin.RowScale);
            }
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
