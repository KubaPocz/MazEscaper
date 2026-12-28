using Core;

namespace Simulation
{
    /// <summary>
    /// Rola: ulepszenia osady w grze bota (GDD 4.2): co zbudować i kiedy. Buduje, gdy zostaje dość dni, żeby budowa się zwróciła:
    /// najpierw stanowisko surowca, którego jest mniej, potem kąt do odpoczynku, jeśli stres psuje komuś kości. Progi jawne, ROBOCZE.
    /// Zmienia: nic (daje decyzje). Używane przez: SimpleBot.
    /// </summary>
    public static class ConstructionPlanner
    {
        // Ulepszenie zwraca surowce i kości po kilku dniach pracy, więc pod koniec gry już się nie opłaca.
        private const int MinDaysLeft = 8;

        // Co osada chce teraz zbudować albo null (już coś buduje, za późno, wszystko stoi).
        public static SettlementUpgradeDefinition Wanted(GameState state)
        {
            if (state.Construction != null || state.ClosingDaysLeft < MinDaysLeft)
                return null;
            SettlementUpgradeDefinition best = null;
            int bestStock = 0;
            foreach (SettlementUpgradeDefinition upgrade in state.Content.SettlementUpgrades)
            {
                if (SettlementUpgradeRules.IsBuilt(state, upgrade.Id))
                    continue;
                PositionDefinition position = state.Content.FindPosition(upgrade.PositionId);
                if (position == null && !StressHurts(state))
                    continue;
                int stock = position != null ? state.Storehouse.Get(position.Resource).CurrentAmount : int.MaxValue;
                if (best == null || stock < bestStock)
                {
                    best = upgrade;
                    bestStock = stock;
                }
            }
            return best;
        }

        // Kąt do odpoczynku ma sens dopiero, gdy stres komuś psuje kości; bez tego dni wolnych jest za mało, żeby się zwrócił.
        private static bool StressHurts(GameState state)
        {
            foreach (Resident resident in state.Residents)
            {
                if (StressRules.PipPenalty(state.Config, resident) > 0)
                    return true;
            }
            return false;
        }

        // Ile surowca trzeba uzbierać, żeby zacząć: osada nie marnuje kości na zapas, którego nie użyje.
        public static int MaterialWanted(GameState state, ResourceType resource, int least)
        {
            SettlementUpgradeDefinition wanted = Wanted(state);
            return wanted == null ? least : System.Math.Max(least, wanted.Cost(resource));
        }
    }
}
