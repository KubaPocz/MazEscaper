using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: przewijana lista w układzie pionowym, która zajmuje tyle miejsca, ile ma treści, a przewija się dopiero, gdy miejsca brakuje.
    /// Zmienia: tylko własny rozmiar w układzie rodzica. Używane przez: karty panelu "Dzis w osadzie".
    /// </summary>
    [RequireComponent(typeof(ScrollRect))]
    public class FittedScrollView : UIBehaviour, ILayoutElement
    {
        [SerializeField] private RectTransform content;

        public float minWidth => -1f;
        public float preferredWidth => -1f;
        public float flexibleWidth => -1f;
        public float minHeight => 0f;
        public float preferredHeight => LayoutUtility.GetPreferredHeight(content);
        public float flexibleHeight => 0f;
        // Wyżej niż sam ScrollRect, który o rozmiarze nic nie mówi.
        public int layoutPriority => 1;

        public void CalculateLayoutInputHorizontal()
        {
        }

        public void CalculateLayoutInputVertical()
        {
        }
    }
}
