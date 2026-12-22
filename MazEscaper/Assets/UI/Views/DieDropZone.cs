using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace UI
{
    /// <summary>
    /// Rola: miejsce, na które można upuścić przeciąganą kość (pole celu, wolne kości wiersza, przerzut).
    /// Samo nie sprawdza zasad: zgłasza upuszczoną kość właścicielowi, a ten decyduje, co z nią zrobić.
    /// Wymaga grafiki łapiącej promienie (np. przezroczysty Image) na tym samym obiekcie.
    /// Używane przez: AssignmentCellView, AssignmentRowView.
    /// </summary>
    public class DieDropZone : MonoBehaviour, IDropHandler
    {
        public event Action<DieView> Dropped;

        public void OnDrop(PointerEventData eventData)
        {
            DieView die = eventData.pointerDrag != null ? eventData.pointerDrag.GetComponent<DieView>() : null;
            if (die != null && die.IsDragging)
                Dropped?.Invoke(die);
        }
    }
}
