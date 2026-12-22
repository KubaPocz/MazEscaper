using System;

namespace Core
{
    /// <summary>
    /// Rola: gracz wybiera, co robi warsztat (w dzień). Wybór zostaje na kolejne dni. Cofnięcie przywraca poprzedni.
    /// </summary>
    public class SelectWorkshopItemCommand : IUndoableCommand
    {
        private readonly string equipmentId;
        private string previousId;

        public SelectWorkshopItemCommand(string equipmentId)
        {
            this.equipmentId = equipmentId;
        }

        public static bool CanSelect(GameState state, string equipmentId)
        {
            return state.Phase == Phase.Day && state.Content.FindEquipment(equipmentId) != null;
        }

        public void Execute(GameState state)
        {
            if (!CanSelect(state, equipmentId))
                throw new InvalidOperationException($"Nie mozna teraz wybrac przedmiotu '{equipmentId}'.");
            previousId = state.WorkshopItemId;
            state.WorkshopItemId = equipmentId;
        }

        public void Undo(GameState state)
        {
            state.WorkshopItemId = previousId;
        }
    }
}
