using System.Collections.Generic;
using System.Text;
using Core;

namespace UI
{
    /// <summary>Rola: grupa na liście ulepszeń osady: więcej plonu, ochrona przed wydarzeniami, ludzie.</summary>
    public enum UpgradeGroup { Yield, Protection, People }

    /// <summary>
    /// Rola: teksty ulepszeń osady (GDD 4.2): okno ulepszeń, karta Budowy i raport.
    /// Liczby "teraz" i "po budowie" bierze z zasad, więc nie rozjadą się z tym, co policzy wieczór.
    /// Zmienia: nic (czyste funkcje na stanie gry).
    /// </summary>
    public static class UiSettlementUpgradeText
    {
        // Kolumny tabelki porównania (procent szerokości pola).
        private const int NowColumn = 45;
        private const int AfterColumn = 72;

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
                case UpgradeGroup.Yield: return "Wiecej plonu";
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
                    return "wieksza premia z progow";
                case UpgradeGroup.Protection:
                    var names = new List<string>();
                    foreach (string id in upgrade.ImmuneEventIds)
                        names.Add(state.Content.FindEvent(id).Name);
                    if (upgrade.SoftenedEventId != null)
                        names.Add(state.Content.FindEvent(upgrade.SoftenedEventId).Name);
                    if (upgrade.SpoilagePercent < 100)
                        names.Add("psucie zywnosci");
                    return string.Join(", ", names);
                default:
                    return "lepszy dzien wolny";
            }
        }

        // Prawa strona wiersza: koszt i czy da się teraz zbudować; przy budowie i po niej sam stan.
        public static string RowState(GameState state, SettlementUpgradeDefinition upgrade)
        {
            string cost = UiText.Colored(UiColors.SoftHex, $"{upgrade.WoodCost} dr. · {upgrade.StoneCost} kam.") + "\n";
            switch (SettlementUpgradeRules.BlockReason(state, upgrade.Id))
            {
                case ConstructionBlockReason.AlreadyBuilt:
                    return UiText.Colored(UiColors.PositiveStatusHex, "<b>gotowe, dziala</b>");
                case ConstructionBlockReason.InProgress:
                    return UiText.Colored(UiColors.PrimaryHex, $"<b>w budowie</b>\n{Progress(state)} kosci");
                case ConstructionBlockReason.NotEnoughResources:
                    return cost + UiText.Colored(UiColors.WarningHex, $"<b>brakuje {MissingText(state, upgrade)}</b>");
                case ConstructionBlockReason.None:
                    return cost + UiText.Colored(UiColors.PrimaryHex, "<b>mozna budowac</b>");
                default:
                    return cost + UiText.Colored(UiColors.MutedHex, state.Construction != null ? "po obecnej budowie" : "w dzien");
            }
        }

        // ---------- działanie ----------

        // Co daje, jednym zdaniem z liczbami, np. "premie z progow +6" (raport, karta Budowy).
        public static string Effect(GameState state, SettlementUpgradeDefinition upgrade)
        {
            var parts = new List<string>();
            if (upgrade.ThresholdBonus > 0)
                parts.Add($"premie z progow +{upgrade.ThresholdBonus}");
            if (upgrade.StorageBonus > 0)
                parts.Add($"miejsce na {ResourceWords.Accusative(upgrade.StorageResource)} +{upgrade.StorageBonus}");
            if (upgrade.SpoilagePercent < 100)
                parts.Add($"psucie zywnosci -{100 - upgrade.SpoilagePercent}%");
            foreach (string id in upgrade.ImmuneEventIds)
                parts.Add($"{state.Content.FindEvent(id).Name} bez szkod");
            if (upgrade.SoftenedEventId != null)
                parts.Add($"{state.Content.FindEvent(upgrade.SoftenedEventId).Name} o {upgrade.SoftenPercent}% slabsza");
            if (upgrade.UpkeepReduction > 0)
                parts.Add($"{state.Content.FindPosition(upgrade.UpkeepPositionId).Name} zuzywa mniej materialu");
            if (upgrade.RestStressRelief > 0)
                parts.Add($"dzien wolny -{ReliefWith(state, upgrade)}% stresu");
            if (upgrade.RestedExtraDays > 0)
                parts.Add($"Wypoczety +{upgrade.RestedExtraDays} dzien");
            if (upgrade.RestDaysReduction > 0)
                parts.Add($"{state.Content.FindStatus(StatusIds.Exhaustion).Name} mija po {ExhaustionDaysWith(state, upgrade)} dn. wolnym");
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

        public static string Details(GameState state, SettlementUpgradeDefinition upgrade)
        {
            bool built = SettlementUpgradeRules.IsBuilt(state, upgrade.Id);
            var b = new StringBuilder();
            b.Append(UiText.Colored(UiColors.SoftHex, upgrade.Description)).Append("\n\n").Append(Comparison(state, upgrade, built));
            if (built)
                return b.Append("\n\n").Append(UiStyle.Caption("Stan")).Append("\nGotowe, dziala do konca gry.").ToString();
            bool inProgress = IsInProgress(state, upgrade);
            b.Append("\n\n").Append(UiStyle.Caption(inProgress ? "Koszt, juz zaplacony" : "Koszt, platny od razu")).Append('\n');
            b.Append(inProgress ? $"{upgrade.WoodCost} drewna i {upgrade.StoneCost} kamienia"
                : $"{CostWithStock(state, upgrade, ResourceType.Wood)} i {CostWithStock(state, upgrade, ResourceType.Stone)}");
            b.Append("\n\n").Append(UiStyle.Caption("Praca"));
            b.Append($"\n{state.Config.ConstructionDice} dowolne kosci na karcie Budowa, takze w roznych dniach");
            return inProgress ? b.Append($"\nPolozone: <b>{Progress(state)}</b>").ToString() : b.ToString();
        }

        private static string CostWithStock(GameState state, SettlementUpgradeDefinition upgrade, ResourceType resource)
        {
            return $"{SettlementUpgradeRules.Cost(state, upgrade, resource)} {ResourceWords.Genitive(resource)} (masz {state.Storehouse.Get(resource).CurrentAmount})";
        }

        // Tabelka: co się zmienia, ile jest bez ulepszenia i ile z nim.
        private static string Comparison(GameState state, SettlementUpgradeDefinition upgrade, bool built)
        {
            var rows = new List<string>
            {
                $"<size={UiStyle.SecondarySize}><b>" + UiText.Colored(UiColors.MutedHex, built
                    ? TableRow("Co sie zmienilo", "Wczesniej", "Teraz") : TableRow("Co sie zmieni", "Teraz", "Po budowie")) + "</b></size>"
            };
            PositionDefinition position = state.Content.FindPosition(upgrade.PositionId);
            if (position != null)
            {
                foreach (YieldThreshold threshold in state.Config.YieldThresholds)
                {
                    int bare = ProductionRules.BonusFor(state, position.Id, threshold.Pips) - (built ? upgrade.ThresholdBonus : 0);
                    rows.Add(Changed(UiText.Pips(threshold.Pips), $"+{bare}", $"+{bare + upgrade.ThresholdBonus}"));
                }
            }
            if (upgrade.StorageBonus > 0)
            {
                int capacity = state.Storehouse.Get(upgrade.StorageResource).Capacity - (built ? upgrade.StorageBonus : 0);
                rows.Add(Changed($"Miejsce na {ResourceWords.Accusative(upgrade.StorageResource)}", capacity.ToString(), (capacity + upgrade.StorageBonus).ToString()));
            }
            if (upgrade.SpoilagePercent < 100)
            {
                int rate = (int)System.Math.Round(state.Config.FoodSpoilageRate * 1000f);
                rows.Add(Changed("Psucie zywnosci", $"{rate / 10f:0.#}%", $"{rate * upgrade.SpoilagePercent / 1000f:0.#}%"));
            }
            foreach (string id in upgrade.ImmuneEventIds)
                rows.Add(Changed(state.Content.FindEvent(id).Name, "szkodzi", "bez szkod"));
            if (upgrade.SoftenedEventId != null)
            {
                SettlementEventDefinition softened = state.Content.FindEvent(upgrade.SoftenedEventId);
                int penalty = System.Math.Min(softened.WaterProductionPercent, softened.FoodProductionPercent);
                rows.Add(Changed($"{softened.Name}: plon", $"{penalty}%", $"{penalty * (100 - upgrade.SoftenPercent) / 100}%"));
            }
            if (upgrade.UpkeepReduction > 0)
            {
                PositionDefinition served = state.Content.FindPosition(upgrade.UpkeepPositionId);
                string material = ResourceWords.Genitive(served.UpkeepResource);
                rows.Add(Changed($"{served.Name} zuzywa", $"{served.UpkeepAmount} {material}",
                    $"{System.Math.Max(0, served.UpkeepAmount - upgrade.UpkeepReduction)} {material}"));
            }
            if (upgrade.RestStressRelief > 0)
            {
                int relief = ReliefWith(state, upgrade);
                rows.Add(Changed("Stres po dniu wolnym", $"-{relief - upgrade.RestStressRelief}%", $"-{relief}%"));
            }
            if (upgrade.RestedExtraDays > 0 && state.Content.FindStatus(StatusIds.Rested)?.DurationDays is int days)
                rows.Add(Changed("Wypoczety trwa", Days(days), Days(days + upgrade.RestedExtraDays)));
            if (upgrade.RestDaysReduction > 0)
            {
                StatusDefinition exhaustion = state.Content.FindStatus(StatusIds.Exhaustion);
                rows.Add(Changed($"{exhaustion.Name} mija po", Days(exhaustion.RestDaysToRemove.Value) + " wolnych", Days(ExhaustionDaysWith(state, upgrade)) + " wolnym"));
            }
            return string.Join("\n", rows);
        }

        private static int ExhaustionDaysWith(GameState state, SettlementUpgradeDefinition upgrade)
        {
            return System.Math.Max(1, state.Content.FindStatus(StatusIds.Exhaustion).RestDaysToRemove.Value - upgrade.RestDaysReduction);
        }

        private static string Days(int count)
        {
            return count == 1 ? "1 dzien" : $"{count} dni";
        }

        private static string Changed(string caption, string now, string after)
        {
            return TableRow(UiText.Colored(UiColors.SoftHex, caption), now, UiText.Bonus($"<b>{after}</b>"));
        }

        private static string TableRow(string caption, string now, string after)
        {
            return $"{caption}<pos={NowColumn}%>{now}<pos={AfterColumn}%>{after}";
        }

        private static int ReliefWith(GameState state, SettlementUpgradeDefinition upgrade)
        {
            int relief = SettlementUpgradeRules.DayOffRelief(state);
            return SettlementUpgradeRules.IsBuilt(state, upgrade.Id) ? relief : relief + upgrade.RestStressRelief;
        }

        // ---------- przycisk i komunikat ----------

        public static string BuildButton(GameState state, SettlementUpgradeDefinition upgrade)
        {
            return IsInProgress(state, upgrade) ? SettlementUpgradeRules.CanCancel(state) ? "Zrezygnuj, surowce wroca" : "W budowie. Poloz kosci na karcie Budowa" : $"Buduj: {upgrade.Name}";
        }

        // Dlaczego nie można zacząć; pusty, gdy można albo gdy mówi to już przycisk lub opis.
        public static string BlockReasonText(GameState state, SettlementUpgradeDefinition upgrade, ConstructionBlockReason reason)
        {
            switch (reason)
            {
                case ConstructionBlockReason.OtherInProgress:
                    return $"Praca juz trwa, najpierw skoncz: {SettlementUpgradeRules.InProgress(state).Name}.";
                case ConstructionBlockReason.NotDayPhase:
                    return "Budowe zaczyna sie w dzien.";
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
                ? $"Zastapi budowe: {SettlementUpgradeRules.InProgress(state).Name}. Surowce z niej wroca." : "";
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
                    return $"Zostanie Ci {left} {material}, a {position.Name} zuzywa {upkeep} dziennie. Bez tego daje mniejszy plon.";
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
                    return " Czesc zuzyje dzisiejszy plan.";
            }
            return "";
        }

        // Podpowiedź karty Budowa.
        public static string BuildDescription(GameState state)
        {
            SettlementUpgradeDefinition upgrade = SettlementUpgradeRules.InProgress(state);
            if (upgrade == null)
                return "Nic sie nie buduje.";
            return $"Powstaje: <b>{upgrade.Name}</b> ({Effect(state, upgrade)}).\n"
                + $"Kazda dowolna kosc to jedna z {state.Config.ConstructionDice} potrzebnych, a polozone w poprzednich dniach zostaja.\n"
                + "Gotowe wieczorem po ostatniej kosci, dziala od nastepnego dnia.";
        }

        public static string ReportLine(GameState state)
        {
            SettlementUpgradeDefinition upgrade = state.Content.FindSettlementUpgrade(state.BuiltUpgradeId);
            if (upgrade != null)
                return $"Budowa: gotowe <b>{upgrade.Name}</b> ({Effect(state, upgrade)}), dziala od jutra";
            upgrade = SettlementUpgradeRules.InProgress(state);
            return upgrade == null ? "" : $"Budowa: {upgrade.Name}, {Progress(state)} kosci";
        }
    }
}
