using System;

namespace Core
{
    /// <summary>
    /// Rola: wybór kompletu części na początku gry (GDD 4.10): obie części z przepisu trafiają do osady, a wybór znika.
    /// Bez cofania: to decyzja otwierająca grę. Widok pokazuje tylko komplety z GameState.StartingKits.
    /// </summary>
    public class ChooseStartingKitCommand : ICommand
    {
        private readonly string equipmentId;

        public ChooseStartingKitCommand(string equipmentId)
        {
            this.equipmentId = equipmentId;
        }

        public void Execute(GameState state)
        {
            if (!state.StartingKits.Contains(equipmentId))
                throw new InvalidOperationException($"Tego kompletu nie ma do wyboru: '{equipmentId}'.");
            foreach (string part in state.Content.FindEquipment(equipmentId).RecipePartIds)
                state.Parts.Add(part);
            state.StartingKits.Clear();
        }
    }
}
