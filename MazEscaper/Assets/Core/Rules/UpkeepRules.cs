using System;

namespace Core
{
    /// <summary>
    /// Rola: materiał, który stanowisko zużywa w dniu pracy (GDD 4.6): Uprawa drewno, Studnia kamień.
    /// Opłata jest jedna na dzień, niezależnie od liczby kości. Liczy się tylko to, co zostaje z zapasu po czynnościach i Warsztacie,
    /// a czynność nie może zabrać materiału już zajętego przez stanowisko (ActionRules.CostToday go wlicza).
    /// Bez materiału stanowisko pracuje słabiej i nic nie płaci.
    /// Zmienia: nic. Używane przez: ProductionRules, ActionRules, EveningPhaseSystem, widoki, boty.
    /// </summary>
    public static class UpkeepRules
    {
        // Opłata za dzień pracy na tym stanowisku, po ulepszeniach osady (Piec).
        public static int Amount(GameState state, PositionDefinition position)
        {
            return Math.Max(0, position.UpkeepAmount - SettlementUpgradeRules.UpkeepReduction(state, position.Id));
        }

        // Czy starcza materiału na dzień pracy (niezależnie od tego, czy już ktoś tu pracuje).
        public static bool IsAffordable(GameState state, PositionDefinition position)
        {
            int amount = Amount(state, position);
            return amount == 0 || state.Storehouse.Get(position.UpkeepResource).CurrentAmount
                - ActionRules.ActionCosts(state, position.UpkeepResource) >= amount;
        }

        // Ile materiału tego rodzaju zużyją dziś wieczorem stanowiska, na których leżą kości.
        public static int PaidToday(GameState state, ResourceType resource)
        {
            int total = 0;
            foreach (PositionDefinition position in state.Content.Positions)
            {
                if (position.UpkeepAmount > 0 && position.UpkeepResource == resource
                    && state.Assignments.DiceOn(position.Id) > 0 && IsAffordable(state, position))
                    total += Amount(state, position);
            }
            return total;
        }
    }
}
