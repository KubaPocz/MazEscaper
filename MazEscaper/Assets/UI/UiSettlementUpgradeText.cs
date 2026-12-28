using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>Rola: grupa na liście ulepszeń osady: więcej plonu, ochrona przed wydarzeniami, ludzie.</summary>
    public enum UpgradeGroup { Yield, Protection, People }

    /// <summary>Rola: jedna rzecz, którą poprawia ulepszenie: ile jest bez niego i ile z nim. Używane przez: UpgradeChangeView.</summary>
    public readonly struct UpgradeChange
    {
        public string Name { get; }
        public string Before { get; }
        public string After { get; }

        public UpgradeChange(string name, string before, string after)
        {
            Name = name;
            Before = before;
            After = after;
        }
    }

    /// <summary>
    /// Rola: teksty ulepszeń osady (GDD 4.2): okno ulepszeń, karta Budowy i raport.
    /// Liczby "teraz" i "po budowie" bierze z zasad, więc nie rozjadą się z tym, co policzy wieczór.
    /// Zmienia: nic (czyste funkcje na stanie gry).
    /// </summary>
    public static class UiSettlementUpgradeText
    {
        private static readonly ResourceType[] Materials = { ResourceType.Wood, ResourceType.Stone };

        // ---------- lista ----------

        public static UpgradeGroup Group(SettlementUpgradeDefinition upgrade)
        {
            if (upgrade.ThresholdBonus > 0)
                return UpgradeGroup.Yield;
            return upgrade.ImmuneEventIds.Count > 0 || upgrade.SoftenedEventId != null ? UpgradeGroup.Protection : UpgradeGroup.People;
        }

        public static string GroupName(UpgradeGroup group)
        {
            switch (group)
            {
                case UpgradeGroup.Yield: return "Więcej plonu";
                case UpgradeGroup.Protection: return "Ochrona przed wydarzeniami";
                default: return "Ludzie";
            }
        }

        // Druga linia wiersza: przed czym chroni albo co poprawia, bez liczb.
        public static string Summary(GameState state, SettlementUpgradeDefinition upgrade)
        {
            switch (Group(upgrade))
            {
                case UpgradeGroup.Yield:
                    return "większa premia z progów";
                case UpgradeGroup.Protection:
                    var names = new List<string>();
                    foreach (string id in upgrade.ImmuneEventIds)
                        names.Add(state.Content.FindEvent(id).Name);
                    if (upgrade.SoftenedEventId != null)
                        names.Add(state.Content.FindEvent(upgrade.SoftenedEventId).Name);
                    if (upgrade.SpoilagePercent < 100)
                        names.Add("psucie żywności");
                    return string.Join(", ", names);
                default:
                    return "lepszy dzień wolny";
            }
        }

        // Prawa strona wiersza: cena "drewno + kamien" (żółta, gdy brakuje) albo stan budowy.
        public static string RowState(GameState state, SettlementUpgradeDefinition upgrade)
        {
            if (SettlementUpgradeRules.IsBuilt(state, upgrade.Id))
                return UiText.Colored(UiColors.PositiveStatusHex, "<b>gotowe</b>");
            if (IsInProgress(state, upgrade))
                return UiText.Colored(UiColors.PrimaryHex, "<b>w budowie</b>");
            string price = $"<b>{upgrade.WoodCost} + {upgrade.StoneCost}</b>";
            return SettlementUpgradeRules.BlockReason(state, upgrade.Id) == ConstructionBlockReason.NotEnoughResources
                ? UiText.Colored(UiColors.WarningHex, price) : price;
        }

        // ---------- działanie ----------

        // Co daje, jednym zdaniem z liczbami, np. "premie z progow +6" (raport, karta Budowy).
        public static string Effect(GameState state, SettlementUpgradeDefinition upgrade)
        {
            var parts = new List<string>();
            if (upgrade.ThresholdBonus > 0)
                parts.Add($"premie z progów +{upgrade.ThresholdBonus}");
            if (upgrade.StorageBonus > 0)
                parts.Add($"miejsce na {ResourceWords.Accusative(upgrade.StorageResource)} +{upgrade.StorageBonus}");
            if (upgrade.SpoilagePercent < 100)
                parts.Add($"psucie żywności -{100 - upgrade.SpoilagePercent}%");
            foreach (string id in upgrade.ImmuneEventIds)
                parts.Add($"{state.Content.FindEvent(id).Name} bez szkód");
            if (upgrade.SoftenedEventId != null)
                parts.Add($"{state.Content.FindEvent(upgrade.SoftenedEventId).Name} o {upgrade.SoftenPercent}% słabsza");
            if (upgrade.UpkeepReduction > 0)
                parts.Add($"{state.Content.FindPosition(upgrade.UpkeepPositionId).Name} zużywa mniej materiału");
            if (upgrade.RestStressRelief > 0)
                parts.Add($"dzień wolny -{ReliefWith(state, upgrade)}% stresu");
            if (upgrade.RestedExtraDays > 0)
                parts.Add($"Wypoczęty +{upgrade.RestedExtraDays} dzień");
            if (upgrade.RestDaysReduction > 0)
                parts.Add($"{state.Content.FindStatus(StatusIds.Exhaustion).Name} mija po {UiText.AfterDays(ExhaustionDaysWith(state, upgrade))} bez pracy");
            return string.Join(", ", parts);
        }

        public static bool IsInProgress(GameState state, SettlementUpgradeDefinition upgrade)
        {
            return state.Construction != null && state.Construction.UpgradeId == upgrade.Id;
        }

        // Kości pracy razem z dzisiejszym planem, np. "2 z 3".
        public static string Progress(GameState state)
        {
            return $"{SettlementUpgradeRules.DiceWithToday(state)} z {state.Config.ConstructionDice}";
        }

        // Dół karty: ile kosztuje i ile osada ma; przy budowie i po niej sam stan.
        public static string CostNote(GameState state, SettlementUpgradeDefinition upgrade)
        {
            if (SettlementUpgradeRules.IsBuilt(state, upgrade.Id))
                return "Gotowe, działa do końca gry.";
            if (IsInProgress(state, upgrade))
                return $"Zapłacone z góry: {upgrade.WoodCost} drewna i {upgrade.StoneCost} kamienia.";
            return $"Koszt, płatny od razu: {CostWithStock(state, upgrade, ResourceType.Wood)} i {CostWithStock(state, upgrade, ResourceType.Stone)}.";
        }

        private static string CostWithStock(GameState state, SettlementUpgradeDefinition upgrade, ResourceType resource)
        {
            return $"{SettlementUpgradeRules.Cost(state, upgrade, resource)} {ResourceWords.Genitive(resource)} (masz {state.Storehouse.Get(resource).CurrentAmount})";
        }

        // Co się zmienia: ile jest bez ulepszenia i ile z nim (tak samo przed budową i po niej).
        public static List<UpgradeChange> Changes(GameState state, SettlementUpgradeDefinition upgrade)
        {
            bool built = SettlementUpgradeRules.IsBuilt(state, upgrade.Id);
            var rows = new List<UpgradeChange>();
            PositionDefinition position = state.Content.FindPosition(upgrade.PositionId);
            if (position != null)
            {
                foreach (YieldThreshold threshold in state.Config.YieldThresholds)
                {
                    int bare = ProductionRules.BonusFor(state, position.Id, threshold.Pips) - (built ? upgrade.ThresholdBonus : 0);
                    rows.Add(new UpgradeChange($"Próg {UiText.Pips(threshold.Pips)}", $"+{bare}", $"+{bare + upgrade.ThresholdBonus}"));
                }
            }
            if (upgrade.StorageBonus > 0)
            {
                int capacity = state.Storehouse.Get(upgrade.StorageResource).Capacity - (built ? upgrade.StorageBonus : 0);
                rows.Add(new UpgradeChange($"Miejsce na {ResourceWords.Accusative(upgrade.StorageResource)}", capacity.ToString(), (capacity + upgrade.StorageBonus).ToString()));
            }
            if (upgrade.SpoilagePercent < 100)
            {
                int rate = (int)System.Math.Round(state.Config.FoodSpoilageRate * 1000f);
                rows.Add(new UpgradeChange("Psucie żywności", $"{rate / 10f:0.#}%", $"{rate * upgrade.SpoilagePercent / 1000f:0.#}%"));
            }
            foreach (string id in upgrade.ImmuneEventIds)
                rows.Add(new UpgradeChange(state.Content.FindEvent(id).Name, "szkodzi", "bez szkód"));
            if (upgrade.SoftenedEventId != null)
            {
                SettlementEventDefinition softened = state.Content.FindEvent(upgrade.SoftenedEventId);
                int penalty = System.Math.Min(softened.WaterProductionPercent, softened.FoodProductionPercent);
                rows.Add(new UpgradeChange($"{softened.Name}: plon", $"{penalty}%", $"{penalty * (100 - upgrade.SoftenPercent) / 100}%"));
            }
            if (upgrade.UpkeepReduction > 0)
            {
                PositionDefinition served = state.Content.FindPosition(upgrade.UpkeepPositionId);
                string material = ResourceWords.Genitive(served.UpkeepResource);
                rows.Add(new UpgradeChange($"{served.Name} zużywa", $"{served.UpkeepAmount} {material}",
                    $"{System.Math.Max(0, served.UpkeepAmount - upgrade.UpkeepReduction)} {material}"));
            }
            if (upgrade.RestStressRelief > 0)
            {
                int relief = ReliefWith(state, upgrade);
                rows.Add(new UpgradeChange("Stres po dniu wolnym", $"-{relief - upgrade.RestStressRelief}%", $"-{relief}%"));
            }
            if (upgrade.RestedExtraDays > 0 && state.Content.FindStatus(StatusIds.Rested)?.DurationDays is int days)
                rows.Add(new UpgradeChange("Wypoczęty trwa", UiText.Days(days), UiText.Days(days + upgrade.RestedExtraDays)));
            if (upgrade.RestDaysReduction > 0)
            {
                StatusDefinition exhaustion = state.Content.FindStatus(StatusIds.Exhaustion);
                rows.Add(new UpgradeChange($"{exhaustion.Name} mija po", UiText.Days(exhaustion.RestDaysToRemove.Value) + " wolnych", UiText.Days(ExhaustionDaysWith(state, upgrade)) + " wolnym"));
            }
            return rows;
        }

        private static int ExhaustionDaysWith(GameState state, SettlementUpgradeDefinition upgrade)
        {
            return System.Math.Max(1, state.Content.FindStatus(StatusIds.Exhaustion).RestDaysToRemove.Value - upgrade.RestDaysReduction);
        }

        private static int ReliefWith(GameState state, SettlementUpgradeDefinition upgrade)
        {
            int relief = SettlementUpgradeRules.DayOffRelief(state);
            return SettlementUpgradeRules.IsBuilt(state, upgrade.Id) ? relief : relief + upgrade.RestStressRelief;
        }

        // ---------- przycisk i komunikat ----------

        public static string BuildButton(GameState state, SettlementUpgradeDefinition upgrade)
        {
            return IsInProgress(state, upgrade) ? SettlementUpgradeRules.CanCancel(state) ? "Zrezygnuj, surowce wrócą" : "W budowie" : $"Buduj: {upgrade.Name}";
        }

        // Dlaczego nie można zacząć; pusty, gdy można albo gdy mówi to już przycisk lub opis.
        public static string BlockReasonText(GameState state, SettlementUpgradeDefinition upgrade, ConstructionBlockReason reason)
        {
            switch (reason)
            {
                case ConstructionBlockReason.OtherInProgress:
                    return $"Praca już trwa, najpierw skończ: {SettlementUpgradeRules.InProgress(state).Name}.";
                case ConstructionBlockReason.NotDayPhase:
                    return "Budowę zaczyna się w dzień.";
                case ConstructionBlockReason.NotEnoughResources:
                    return $"Brakuje: {MissingText(state, upgrade)}.{ReservedNote(state, upgrade)}";
                default:
                    return "";
            }
        }

        // Co stanie się z budową, którą ta zastąpi; pusty, gdy żadnej nie zastępuje.
        public static string ReplaceNote(GameState state, SettlementUpgradeDefinition upgrade)
        {
            return SettlementUpgradeRules.CanCancel(state) && !IsInProgress(state, upgrade)
                ? $"Zastąpi budowę: {SettlementUpgradeRules.InProgress(state).Name}. Surowce z niej wrócą." : "";
        }

        // Ostrzeżenie, gdy po zapłacie nie starczy materiału na jutrzejszą pracę stanowiska (dzisiejsza jest już odliczona); pusty, gdy starczy.
        public static string LeftoverWarning(GameState state, SettlementUpgradeDefinition upgrade)
        {
            foreach (PositionDefinition position in state.Content.Positions)
            {
                int upkeep = UpkeepRules.Amount(state, position);
                int cost = SettlementUpgradeRules.Cost(state, upgrade, position.UpkeepResource);
                if (upkeep == 0 || cost == 0)
                    continue;
                int left = state.Storehouse.Get(position.UpkeepResource).CurrentAmount + SettlementUpgradeRules.Refund(state, upgrade, position.UpkeepResource) - cost - ActionRules.CostToday(state, position.UpkeepResource);
                if (left < upkeep)
                {
                    string material = ResourceWords.Genitive(position.UpkeepResource);
                    return $"Zostanie Ci {left} {material}, a {position.Name} zużywa {upkeep} dziennie. Bez tego daje mniejszy plon.";
                }
            }
            return "";
        }

        private static string MissingText(GameState state, SettlementUpgradeDefinition upgrade)
        {
            var parts = new List<string>();
            foreach (ResourceType resource in Materials)
            {
                int missing = SettlementUpgradeRules.Missing(state, upgrade, resource);
                if (missing > 0)
                    parts.Add($"{missing} {ResourceWords.Genitive(resource)}");
            }
            return string.Join(" i ", parts);
        }

        // Magazyn mógłby starczyć, gdyby nie dzisiejszy plan: bez tej uwagi liczba w magazynie przeczyłaby komunikatowi.
        private static string ReservedNote(GameState state, SettlementUpgradeDefinition upgrade)
        {
            foreach (ResourceType resource in Materials)
            {
                if (SettlementUpgradeRules.Missing(state, upgrade, resource) > 0 && ActionRules.CostToday(state, resource) > 0)
                    return " Część zużyje dzisiejszy plan.";
            }
            return "";
        }

        // Podpowiedź karty Budowa.
        public static string BuildDescription(GameState state)
        {
            SettlementUpgradeDefinition upgrade = SettlementUpgradeRules.InProgress(state);
            if (upgrade == null)
                return "Nic się nie buduje.";
            return $"Powstaje: <b>{upgrade.Name}</b> ({Effect(state, upgrade)}).\n"
                + $"Każda dowolna kość to jedna z {state.Config.ConstructionDice} potrzebnych, a położone w poprzednich dniach zostają.\n"
                + "Gotowe wieczorem po ostatniej kości, działa od następnego dnia.";
        }

        public static string ReportLine(GameState state)
        {
            SettlementUpgradeDefinition upgrade = state.Content.FindSettlementUpgrade(state.BuiltUpgradeId);
            if (upgrade != null)
                return $"Budowa: gotowe <b>{upgrade.Name}</b> ({Effect(state, upgrade)}), działa od jutra";
            upgrade = SettlementUpgradeRules.InProgress(state);
            return upgrade == null ? "" : $"Budowa: {upgrade.Name}, {Progress(state)} kości";
        }
    }
}
