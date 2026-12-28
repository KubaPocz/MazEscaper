using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace UI
{
    /// <summary>
    /// Rola: miejsce, na które można upuścić przeciągany element danego rodzaju (kość, osoba).
    /// Samo nie sprawdza zasad: zgłasza upuszczony element właścicielowi, a ten decyduje, co z nim zrobić.
    /// Wymaga grafiki łapiącej promienie (np. przezroczysty Image) na tym samym obiekcie.
    /// Klasy pochodne: DieDropZone, PersonDropZone (Unity nie dodaje do obiektów klas generycznych).
    /// </summary>
    public abstract class DropZone<T> : MonoBehaviour, IDropHandler where T : DragToken
    {
        public event Action<T> Dropped;

        public void OnDrop(PointerEventData eventData)
        {
            T token = eventData.pointerDrag != null ? eventData.pointerDrag.GetComponent<T>() : null;
            if (token != null && token.IsDragging)
                Dropped?.Invoke(token);
        }
    }
}
