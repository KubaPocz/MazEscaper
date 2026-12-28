namespace Core
{
    /// <summary>
    /// Rola: wieczorny postęp budowy ulepszenia osady (GDD 4.2): dolicza kości z dzisiejszego planu; skończone ulepszenie
    /// zostaje na stałe i działa od następnego dnia (dlatego po produkcji i stresie tego wieczoru).
    /// Zmienia: GameState.Construction, SettlementUpgrades, BuiltUpgradeId (raport), EventLog. Używane przez: EveningPhaseSystem.
    /// </summary>
    public static class ConstructionSystem
    {
        public static void Evening(GameState state)
        {
            state.BuiltUpgradeId = null;
            SettlementUpgradeDefinition upgrade = SettlementUpgradeRules.InProgress(state);
            int dice = SettlementUpgradeRules.DiceToday(state);
            if (upgrade == null || dice == 0)
                return;

            state.Construction.DiceDone += dice;
            int needed = state.Config.ConstructionDice;
            if (state.Construction.DiceDone < needed)
            {
                state.EventLog.Add(state.CurrentDay, state.Phase, $"Budowa: {upgrade.Name} {state.Construction.DiceDone}/{needed} kosci.");
                return;
            }
            state.Construction = null;
            Install(state, upgrade);
            state.BuiltUpgradeId = upgrade.Id;
            ChronicleSystem.Add(state, ChronicleKind.UpgradeBuilt, null, upgrade.Id);
            WishSystem.UpgradeBuilt(state);
            state.EventLog.Add(state.CurrentDay, state.Phase, $"Budowa: gotowe {upgrade.Name}, dziala od jutra.");
        }

        // Dopisuje gotowe ulepszenie i powiększa magazyn. Jedyna droga dodania ulepszenia (budowa, wczytanie gry, sytuacja startowa).
        public static void Install(GameState state, SettlementUpgradeDefinition upgrade)
        {
            state.SettlementUpgrades.Add(upgrade.Id);
            state.Storehouse.Get(upgrade.StorageResource).Expand(upgrade.StorageBonus);
        }
    }
}
