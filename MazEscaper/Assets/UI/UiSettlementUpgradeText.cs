using System.Collections.Generic;
using System.Text;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: teksty ulepszeń osady (GDD 4.2): okno ulepszeń, karta Osada, nagłówek kolumny Budowa i raport.
    /// Liczby "teraz" i "po budowie" bierze z zasad, więc nie rozjadą się z tym, co policzy wieczór.
    /// Zmienia: nic (czyste funkcje na stanie gry).
    /// </summary>
    public static class UiSettlementUpgradeText
    {
        // Kolumny tabelki porównania (procent szerokości pola).
        private const int NowColumn = 45;
        private const int AfterColumn = 68;

        // Co daje, jednym zdaniem, np. "premie z progow +4".
        public static string Effect(GameState state, SettlementUpgradeDefinition upgrade)
        {
            var parts = new List<string>();
            if (upgrade.ThresholdBonus > 0)
                parts.Add($"premie z progow +{upgrade.ThresholdBonus}");
            if (upgrade.RestStressRelief > 0)
                parts.Add($"dzien wolny -{ReliefWith(state, upgrade)}% stresu");
            return string.Join(", ", parts);
        }

        public static string Cost(SettlementUpgradeDefinition upgrade)
        {
            return $"{upgrade.WoodCost} drewna · {upgrade.StoneCost} kamienia";
        }

        // Druga linia wiersza: koszt, postęp budowy albo gotowe działanie.
        public static string RowInfo(GameState state, SettlementUpgradeDefinition upgrade)
        {
            if (SettlementUpgradeRules.IsBuilt(state, upgrade.Id))
                return UiText.Bonus($"Gotowe: {Effect(state, upgrade)}");
            return UiText.Colored(UiColors.MutedHex, IsInProgress(state, upgrade) ? $"{Progress(state)} kosci" : Cost(upgrade));
        }

        public static bool IsInProgress(GameState state, SettlementUpgradeDefinition upgrade)
        {
            return state.Construction != null && state.Construction.UpgradeId == upgrade.Id;
        }

        // Kości pracy razem z dzisiejszym planem, np. "2/4".
        public static string Progress(GameState state)
        {
            return $"{SettlementUpgradeRules.DiceWithToday(state)}/{state.Config.ConstructionDice}";
        }

        public static string Details(GameState state, SettlementUpgradeDefinition upgrade)
        {
            bool built = SettlementUpgradeRules.IsBuilt(state, upgrade.Id);
            var b = new StringBuilder();
            b.Append(upgrade.Description).Append("\n\n");
            b.Append(UiStyle.Caption(built ? "Co sie zmienilo" : "Co sie zmieni")).Append('\n').Append(Comparison(state, upgrade, built));
            if (built)
                return b.Append("\n\n").Append(UiStyle.Caption("Stan")).Append("\nGotowe, dziala do konca gry.").ToString();
            bool inProgress = IsInProgress(state, upgrade);
            b.Append("\n\n").Append(UiStyle.Caption(inProgress ? "Koszt, juz zaplacony" : "Koszt, platny od razu"));
            b.Append($"\n{upgrade.WoodCost} drewna i {upgrade.StoneCost} kamienia");
            b.Append("\n\n").Append(UiStyle.Caption("Praca"));
            b.Append($"\n{state.Config.ConstructionDice} dowolne kosci, takze w roznych dniach");
            return inProgress ? b.Append($"\nPolozone: <b>{Progress(state)}</b>").ToString() : b.ToString();
        }

        // Tabelka: próg albo dzień wolny, ile daje bez ulepszenia i z nim.
        private static string Comparison(GameState state, SettlementUpgradeDefinition upgrade, bool built)
        {
            var rows = new List<string>();
            string without = built ? "Wczesniej" : "Teraz";
            string with = built ? "Teraz" : "Po budowie";
            PositionDefinition position = state.Content.FindPosition(upgrade.PositionId);
            if (position != null)
            {
                rows.Add(UiText.Colored(UiColors.MutedHex, TableRow($"Prog: {position.Name}", without, with)));
                foreach (YieldThreshold threshold in state.Config.YieldThresholds)
                {
                    int bare = ProductionRules.BonusFor(state, position.Id, threshold.Pips) - (built ? upgrade.ThresholdBonus : 0);
                    rows.Add(TableRow(UiText.Pips(threshold.Pips), $"+{bare}", UiText.Bonus($"+{bare + upgrade.ThresholdBonus}")));
                }
            }
            if (upgrade.RestStressRelief > 0)
            {
                int relief = ReliefWith(state, upgrade);
                rows.Add(UiText.Colored(UiColors.MutedHex, TableRow("Dzien wolny", without, with)));
                rows.Add(TableRow("Stres", $"-{relief - upgrade.RestStressRelief}%", UiText.Bonus($"-{relief}%")));
            }
            return string.Join("\n", rows);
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

        public static string BuildButton(GameState state, SettlementUpgradeDefinition upgrade)
        {
            return IsInProgress(state, upgrade) ? "W budowie. Poloz kosci w kolumnie Budowa" : $"Buduj: {upgrade.Name}";
        }

        // Dlaczego nie można zacząć; pusty, gdy można albo gdy mówi to już przycisk lub opis.
        public static string BlockReasonText(GameState state, SettlementUpgradeDefinition upgrade, ConstructionBlockReason reason)
        {
            switch (reason)
            {
                case ConstructionBlockReason.OtherInProgress:
                    return $"Najpierw skoncz: {SettlementUpgradeRules.InProgress(state).Name}.";
                case ConstructionBlockReason.NotDayPhase:
                    return "Budowe zaczyna sie w dzien.";
                case ConstructionBlockReason.NotEnoughResources:
                    return $"Brakuje: {MissingText(state, upgrade)}.{ReservedNote(state, upgrade)}";
                default:
                    return "";
            }
        }

        private static string MissingText(GameState state, SettlementUpgradeDefinition upgrade)
        {
            var parts = new List<string>();
            foreach (ResourceType resource in new[] { ResourceType.Wood, ResourceType.Stone })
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
            foreach (ResourceType resource in new[] { ResourceType.Wood, ResourceType.Stone })
            {
                if (SettlementUpgradeRules.Missing(state, upgrade, resource) > 0 && ActionRules.CostToday(state, resource) > 0)
                    return " Czesc zuzyje dzisiejszy plan.";
            }
            return "";
        }

        // Karta Osada: co się buduje; pusty, gdy wszystko już stoi.
        public static string CardConstruction(GameState state)
        {
            SettlementUpgradeDefinition upgrade = SettlementUpgradeRules.InProgress(state);
            if (upgrade != null)
                return $"Budowa: {upgrade.Name}";
            return state.SettlementUpgrades.Count < state.Content.SettlementUpgrades.Count
                ? UiText.Colored(UiColors.MutedHex, "Nic sie nie buduje") : "";
        }

        public static string CardBuilt(GameState state)
        {
            var lines = new List<string>();
            foreach (SettlementUpgradeDefinition upgrade in state.Content.SettlementUpgrades)
            {
                if (SettlementUpgradeRules.IsBuilt(state, upgrade.Id))
                    lines.Add(UiText.Bonus($"{upgrade.Name}: {Effect(state, upgrade)}"));
            }
            return string.Join("\n", lines);
        }

        // Podpowiedź nagłówka kolumny Budowa.
        public static string ColumnDescription(GameState state)
        {
            SettlementUpgradeDefinition upgrade = SettlementUpgradeRules.InProgress(state);
            if (upgrade == null)
                return "Nic sie nie buduje.";
            return $"Powstaje: <b>{upgrade.Name}</b> ({Effect(state, upgrade)}).\n"
                + $"Kazda dowolna kosc to jedna z {state.Config.ConstructionDice} potrzebnych, a polozone w poprzednich dniach zostaja.\n"
                + "Gotowe wieczorem po ostatniej kosci, dziala od nastepnego dnia.\nKliknij naglowek, zeby otworzyc ulepszenia osady.";
        }

        public static string ReportLine(GameState state)
        {
            SettlementUpgradeDefinition upgrade = state.Content.FindSettlementUpgrade(state.BuiltUpgradeId);
            return upgrade == null ? "" : $"Budowa: gotowe <b>{upgrade.Name}</b> ({Effect(state, upgrade)}), dziala od jutra";
        }
    }
}
