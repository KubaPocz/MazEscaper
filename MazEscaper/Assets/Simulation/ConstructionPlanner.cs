using Core;

namespace Simulation
{
    /// <summary>
    /// Rola: ulepszenia osady w grze bota (GDD 4.2): co zbudować i kiedy. Buduje, gdy zostaje dość dni, żeby budowa się zwróciła:
    /// zabezpieczenie przed tym, co teraz grozi (Szczury, Zatrucie, Susza, późne mrozy), potem stanowisko surowca, którego jest mniej,
    /// a kąt do odpoczynku tylko, jeśli stres psuje komuś kości. Progi jawne, ROBOCZE.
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
                if (position == null && !(upgrade.RestStressRelief > 0 && StressHurts(state)) && !Threatened(state, upgrade))
                    continue;
                int stock = position != null ? state.Storehouse.Get(position.Resource).CurrentAmount
                    : upgrade.RestStressRelief > 0 ? int.MaxValue : -1;
                if (best == null || stock < bestStock)
                {
                    best = upgrade;
                    bestStock = stock;
                }
            }
            return best;
        }

        // Czy ulepszenie chroni przed czymś, co osadzie teraz grozi: zapowiedzianym, trwającym albo z widocznym ryzykiem;
        // przed wydarzeniem częstszym w drugiej części gry także od tego dnia.
        private static bool Threatened(GameState state, SettlementUpgradeDefinition upgrade)
        {
            foreach (SettlementEventDefinition definition in state.Content.Events)
            {
                bool covers = upgrade.SoftenedEventId == definition.Id;
                foreach (string id in upgrade.ImmuneEventIds)
                    covers |= id == definition.Id;
                if (!covers)
                    continue;
                if (definition.LateWeight > definition.Weight && SettlementEventRules.IsLate(state))
                    return true;
                if (SettlementEventRules.Risks(state).Contains(definition)
                    || state.SettlementEvents.Exists(e => e.Definition == definition && e.LastDay >= state.CurrentDay))
                    return true;
            }
            return false;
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
            return wanted == null ? least : System.Math.Max(least, SettlementUpgradeRules.Cost(state, wanted, resource));
        }
    }
}
