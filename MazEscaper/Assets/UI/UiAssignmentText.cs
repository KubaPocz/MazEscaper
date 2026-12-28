using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: linia pomocy pod tabelą przydziału: przy niedoborze dla ilu osób starczy jedzenia i wody, inaczej co znaczy ramka kości
    /// i czyje kości przepadają przez dzień wolny. Zmienia: nic. Używane przez: AssignmentPanelView.
    /// </summary>
    public static class UiAssignmentText
    {
        public static string Note(GameState state)
        {
            if (state.Phase != Phase.Day)
                return "Kosci rozdziela sie w dzien.";
            if (RationRules.IsShortage(state))
                return Shortage(state);
            var resting = new List<string>();
            foreach (Resident resident in state.Residents)
            {
                if (ActivityRules.IsDayOff(state, resident.Id) && AssignmentRules.FreeDiceCount(state, resident.Id) > 0)
                    resting.Add(resident.Name);
            }
            string wasted = resting.Count > 0 ? $" Dzien wolny: {string.Join(", ", resting)}, reszta tych kosci przepada." : "";
            return "Pomaranczowa ramka: kosc ma juz premie z cechy albo Wprawy." + wasted;
        }

        private static string Shortage(GameState state)
        {
            int count = ExpeditionRules.AtHome(state).Count;
            int food = count - RationRules.Unfed(state, RationRules.AvailableFood(state), ResourceType.Food).Count;
            int water = count - RationRules.Unfed(state, RationRules.AvailableWater(state), ResourceType.Water).Count;
            return $"{UiText.Colored(UiColors.DangerHex, "Niedobor:")} jedzenia starczy dla {food} z {count}, wody dla {water} z {count}. "
                + "Zaznacz \"Je\" przy osobach, ktore maja dostac pelna dawke. Reszta je wedlug kolejnosci listy.";
        }
    }
}
