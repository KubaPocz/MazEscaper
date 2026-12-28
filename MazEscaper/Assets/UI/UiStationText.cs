using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: teksty stanowiska na tabliczce nad budynkiem: plon, ile brakuje do progu, skąd premia, ile materiału zużyje dzień pracy i co zostało w złożu.
    /// Zmienia: nic (czyste funkcje). Używane przez: PlaceBadges, DropPreview.
    /// </summary>
    public static class UiStationText
    {
        // Od tylu procent początkowego złoża i niżej liczba robi się żółta.
        private const int LowDepositPercent = 25;

        public static string Yield(StationYield station)
        {
            return UiText.Bonus($"<b>{station.Total} {ResourceWords.Genitive(station.Resource)}</b>");
        }

        // Ile paska do następnego progu jest już zapełnione (0-1); pełny, gdy najwyższy próg jest osiągnięty.
        public static float Progress(StationYield station)
        {
            return station.HasNext ? (float)station.Pips / station.NextPips : 1f;
        }

        public static string Details(GameState state, PositionDefinition position)
        {
            StationYield station = ProductionRules.Station(state, position.Id);
            var lines = new List<string> { UiText.Colored(UiColors.SoftHex, PipsLine(position, station)) };
            if (position.UpkeepAmount > 0)
                lines.Add(UpkeepLine(state, position));
            if (station.EventBonus != 0)
                lines.Add(station.EventBonus > 0 ? UiText.Bonus($"wydarzenie +{station.EventBonus}")
                    : UiText.Colored(UiColors.WarningHex, $"wydarzenie {station.EventBonus}"));
            if (state.Deposits.Left(position.Id) is int left)
                lines.Add(DepositLine(state, station, left));
            string risk = UiTooltips.PositionRiskShort(state, position);
            if (risk.Length > 0)
                lines.Add(risk);
            return string.Join("\n", lines);
        }

        public static string PipsLine(PositionDefinition position, StationYield station)
        {
            string pips = UiText.Pips(station.Pips);
            if (station.SpecialBonus > 0)
                return $"{pips}, {(position.PairBonus > 0 ? "para" : "mocna kosc")} {UiText.Bonus("+" + station.SpecialBonus)}";
            return station.HasNext ? $"{pips}, {station.PipsToNext} do +{station.NextBonus}" : $"{pips}, premia +{station.Bonus}";
        }

        private static string UpkeepLine(GameState state, PositionDefinition position)
        {
            int amount = UpkeepRules.Amount(state, position);
            string material = $"{amount} {ResourceWords.Genitive(position.UpkeepResource)}";
            if (amount == 0)
                return UiText.Colored(UiColors.PositiveStatusHex, "bez zuzycia materialu");
            return UpkeepRules.IsAffordable(state, position)
                ? $"zuzyje {material}"
                : UiText.Colored(UiColors.WarningHex, $"brak {material}");
        }

        private static string DepositLine(GameState state, StationYield station, int left)
        {
            if (left == 0)
                return UiText.Colored(UiColors.WarningHex, $"zloze puste: {state.Config.DepletedYieldPercent}% plonu");
            if (state.Phase == Phase.Day && station.FromDeposit == left)
                return UiText.Colored(UiColors.WarningHex, $"zloze: {left}, dzis sie skonczy");
            string text = $"zloze: {left}";
            return left * 100 <= state.Config.DepositStart * LowDepositPercent ? UiText.Colored(UiColors.WarningHex, text) : UiText.Colored(UiColors.SoftHex, text);
        }
    }
}
