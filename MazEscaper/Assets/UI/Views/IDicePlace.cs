using Core;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: miejsce na ekranie, w którym leżą kości położone na jednym celu: pole tabeli albo karta panelu "Dzis w osadzie".
    /// Dzięki temu wiersz osadnika układa swoje kości tak samo, niezależnie od tego, gdzie jest cel.
    /// Implementują: AssignmentCellView, DayCardView. Używane przez: AssignmentRowView.
    /// </summary>
    public interface IDicePlace
    {
        string TargetId { get; }
        Transform DiceContainer { get; }

        // Podgląd na czas przeciągania kości: czy może tu trafić i co da.
        void ShowDragPreview(GameState state, int residentId, int dieIndex);
    }
}
