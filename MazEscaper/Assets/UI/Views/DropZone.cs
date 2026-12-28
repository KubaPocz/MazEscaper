using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace UI
{
    /// <summary>
    /// Rola: miejsce, na które można upuścić przeciągany element danego rodzaju (kość, osoba).
    /// Element odłożony tam, skąd go wzięto, nie jest upuszczeniem (może być kliknięciem, patrz DragToken).
    /// Samo nie sprawdza zasad: zgłasza upuszczony element właścicielowi, a ten decyduje, co z nim zrobić.
    /// Wymaga grafiki łapiącej promienie (np. przezroczysty Image) albo, w świecie 3D, collidera na tym samym obiekcie.
    /// Klasy pochodne: DieDropZone, PersonDropZone (Unity nie dodaje do obiektów klas generycznych).
    /// </summary>
    public abstract class DropZone<T> : MonoBehaviour, IDropHandler where T : DragToken
    {
        public event Action<T> Dropped;

        public void OnDrop(PointerEventData eventData)
        {
            T token = eventData.pointerDrag != null ? eventData.pointerDrag.GetComponent<T>() : null;
            if (token == null || !token.IsDragging || token.CameFrom(transform))
                return;
            token.MarkDropped();
            Dropped?.Invoke(token);
        }
    }
}
