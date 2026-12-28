using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: reguły ulepszeń osady (GDD 4.2): co już stoi i co daje, czy można zacząć budowę i ile kości jeszcze trzeba.
    /// Każde ulepszenie raz, jedna budowa naraz; zapłatę zmniejsza to, co dziś wieczorem zużyją czynności i Warsztat.
    /// Zmienia: nic. Używane przez: ProductionRules, StressRules, ActionRules, StartConstructionCommand, widoki, boty.
    /// </summary>
    public static class SettlementUpgradeRules
    {
        public static bool IsBuilt(GameState state, string upgradeId)
        {
            return state.SettlementUpgrades.Contains(upgradeId);
        }

        private static IEnumerable<SettlementUpgradeDefinition> Built(GameState state)
        {
            foreach (SettlementUpgradeDefinition upgrade in state.Content.SettlementUpgrades)
            {
                if (IsBuilt(state, upgrade.Id))
                    yield return upgrade;
            }
        }

        // O ile więcej daje każdy próg na tym stanowisku.
        public static int ThresholdBonus(GameState state, string positionId)
        {
            int bonus = 0;
            foreach (SettlementUpgradeDefinition upgrade in Built(state))
            {
                if (upgrade.PositionId == positionId)
                    bonus += upgrade.ThresholdBonus;
            }
            return bonus;
        }

        // O ile mniej materiału dziennie zużywa to stanowisko (Piec).
        public static int UpkeepReduction(GameState state, string positionId)
        {
            int reduction = 0;
            foreach (SettlementUpgradeDefinition upgrade in Built(state))
            {
                if (upgrade.UpkeepPositionId == positionId)
                    reduction += upgrade.UpkeepReduction;
            }
            return reduction;
        }

        // Jaka część żywności psuje się w tej osadzie (100 = zwykły magazyn, ze Spichlerzem mniej).
        public static int SpoilagePercent(GameState state)
        {
            int percent = 100;
            foreach (SettlementUpgradeDefinition upgrade in Built(state))
                percent = percent * upgrade.SpoilagePercent / 100;
            return percent;
        }

        // Czy osada jest na stałe zabezpieczona przed tym wydarzeniem.
        public static bool IsImmune(GameState state, string eventId)
        {
            return ProtectionFrom(state, eventId) != null;
        }

        // Ulepszenie, które chroni przed tym wydarzeniem, albo null.
        public static SettlementUpgradeDefinition ProtectionFrom(GameState state, string eventId)
        {
            foreach (SettlementUpgradeDefinition upgrade in Built(state))
            {
                foreach (string id in upgrade.ImmuneEventIds)
                {
                    if (id == eventId)
                        return upgrade;
                }
            }
            return null;
        }

        // O ile procent słabsza jest kara do produkcji z tego wydarzenia (Cysterna w Suszę).
        public static int SoftenPercent(GameState state, string eventId)
        {
            int percent = 0;
            foreach (SettlementUpgradeDefinition upgrade in Built(state))
            {
                if (upgrade.SoftenedEventId == eventId)
                    percent += upgrade.SoftenPercent;
            }
            return Math.Min(100, percent);
        }

        // O ile dni dłużej trwa Wypoczęty.
        public static int RestedExtraDays(GameState state)
        {
            int days = 0;
            foreach (SettlementUpgradeDefinition upgrade in Built(state))
                days += upgrade.RestedExtraDays;
            return days;
        }

        // Po ilu dniach wolnych znika ten status (Silne zmęczenie z Kątem do odpoczynku szybciej); null, gdy odpoczynek go nie zdejmuje.
        public static int? RestDaysNeeded(GameState state, StatusDefinition status)
        {
            if (!status.RestDaysToRemove.HasValue)
                return null;
            int days = status.RestDaysToRemove.Value;
            foreach (SettlementUpgradeDefinition upgrade in Built(state))
                days -= upgrade.RestDaysReduction;
            return Math.Max(1, days);
        }

        // Ile stresu zdejmuje dzień wolny w tej osadzie.
        public static int DayOffRelief(GameState state)
        {
            int relief = state.Config.StressReliefDayOff;
            foreach (SettlementUpgradeDefinition upgrade in Built(state))
                relief += upgrade.RestStressRelief;
            return relief;
        }

        public static SettlementUpgradeDefinition InProgress(GameState state)
        {
            return state.Construction != null ? state.Content.FindSettlementUpgrade(state.Construction.UpgradeId) : null;
        }

        // Ile kości przyjmie dziś budowa (0 = nic się nie buduje).
        public static int DiceLeft(GameState state)
        {
            return state.Construction == null ? 0 : Math.Max(0, state.Config.ConstructionDice - state.Construction.DiceDone);
        }

        // Kości pracy razem z położonymi w dzisiejszym planie. Wieczorem plan jest już wliczony w DiceDone.
        public static int DiceWithToday(GameState state)
        {
            if (state.Construction == null)
                return 0;
            return state.Construction.DiceDone + (state.Phase == Phase.Day ? DiceToday(state) : 0);
        }

        public static int DiceToday(GameState state)
        {
            int dice = 0;
            foreach (ActionDefinition action in state.Content.Actions)
            {
                if (action.Kind == ActionKind.Build)
                    dice += state.Assignments.DiceOn(action.Id);
            }
            return dice;
        }

        // Budowę, przy której nikt jeszcze nie pracował, można zmienić na inną albo porzucić bez straty.
        public static bool CanCancel(GameState state)
        {
            return state.Phase == Phase.Day && state.Construction != null && state.Construction.DiceDone == 0;
        }

        // Ile surowca wróci z porzuconej budowy, gdy zastąpi ją ta.
        public static int Refund(GameState state, SettlementUpgradeDefinition replacement, ResourceType resource)
        {
            return CanCancel(state) && state.Construction.UpgradeId != replacement.Id ? Cost(state, InProgress(state), resource) : 0;
        }

        public static ConstructionBlockReason BlockReason(GameState state, string upgradeId)
        {
            SettlementUpgradeDefinition upgrade = state.Content.FindSettlementUpgrade(upgradeId);
            if (upgrade == null)
                return ConstructionBlockReason.UnknownUpgrade;
            if (IsBuilt(state, upgradeId))
                return ConstructionBlockReason.AlreadyBuilt;
            if (state.Construction != null && state.Construction.UpgradeId == upgradeId)
                return ConstructionBlockReason.InProgress;
            if (state.Construction != null && state.Construction.DiceDone > 0)
                return ConstructionBlockReason.OtherInProgress;
            if (state.Phase != Phase.Day)
                return ConstructionBlockReason.NotDayPhase;
            return Missing(state, upgrade, ResourceType.Wood) > 0 || Missing(state, upgrade, ResourceType.Stone) > 0
                ? ConstructionBlockReason.NotEnoughResources
                : ConstructionBlockReason.None;
        }

        // Cena w tej grze: sytuacja startowa może ją obniżyć.
        public static int Cost(GameState state, SettlementUpgradeDefinition upgrade, ResourceType resource)
        {
            return upgrade.Cost(resource) * SituationRules.UpgradeCostPercent(state, upgrade.Id) / 100;
        }

        // Ile surowca brakuje na budowę ponad to, co i tak pójdzie dziś na czynności i Warsztat.
        public static int Missing(GameState state, SettlementUpgradeDefinition upgrade, ResourceType resource)
        {
            int cost = Cost(state, upgrade, resource);
            if (cost == 0)
                return 0;
            return Math.Max(0, cost + ActionRules.CostToday(state, resource) - state.Storehouse.Get(resource).CurrentAmount
                - Refund(state, upgrade, resource));
        }
    }
}
