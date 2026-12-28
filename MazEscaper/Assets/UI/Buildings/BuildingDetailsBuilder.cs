using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: układa treść okienka budynku ze stanu gry. Stanowiska pokazują plon i progi, pozostałe miejsca to, co daje położona kość.
    /// Zmienia: nic (czyste funkcje na stanie gry). Używane przez: BuildingWindowView.
    /// </summary>
    public static class BuildingDetailsBuilder
    {
        // Null, gdy tego miejsca dziś nie ma (np. Opieka bez rannych).
        public static BuildingDetails Build(GameState state, string placeId)
        {
            PlaceBadge badge = PlaceBadges.Buildings(state).Find(candidate => candidate.PlaceId == placeId);
            if (badge == null)
                return null;
            var details = new BuildingDetails { PlaceId = placeId, IconId = badge.IconId, Title = badge.Title };
            PositionDefinition position = state.Content.FindPosition(placeId);
            foreach (PlaceCrew crew in badge.Crew)
                details.Workers.Add(new BuildingWorker { Crew = crew, Note = WorkerNote(state, AssignmentRules.FindResident(state, crew.ResidentId), placeId, position) });
            if (position != null)
                AddStation(state, position, details);
            else
                AddLines(badge, details);
            if (details.Workers.Count == 0 && state.Phase == Phase.Day)
                details.Notes.Add(new DetailRow { IconId = "reroll", Text = "Przeciągnij tu kość z listy osadników." });
            return details;
        }

        // ---------- stanowisko ----------

        private static void AddStation(GameState state, PositionDefinition position, BuildingDetails details)
        {
            StationYield station = ProductionRules.Station(state, position.Id);
            details.Value = UiText.Bonus($"+{station.Total}");
            details.ValueCaption = $"{ResourceWords.Genitive(position.Resource)} wieczorem";
            details.ValueNote = YieldNote(position, station);
            foreach (YieldThreshold threshold in state.Config.YieldThresholds)
                details.Thresholds.Add(Threshold(state, position, station, threshold));
            if (position.PairBonus > 0)
                details.Notes.Add(new DetailRow { IconId = "wish", Text = $"Dwie takie same kości: {UiText.Bonus($"+{position.PairBonus}")}" });
            if (position.HighDieBonus > 0)
                details.Notes.Add(new DetailRow { IconId = "wish", Text = $"Każda wyrzucona {position.HighDieMin} lub więcej: {UiText.Bonus($"+{position.HighDieBonus}")}" });
            if (position.UpkeepAmount > 0)
                details.Notes.Add(Upkeep(state, position));
            if (state.Deposits.Left(position.Id) is int left)
                details.Notes.Add(new DetailRow { IconId = ResourceEntry.Icon(position.Resource), Text = UiText.Capitalized(UiStationText.DepositLine(state, station, left)) });
            string risk = UiTooltips.PositionRiskShort(state, position);
            if (risk.Length > 0)
                details.Notes.Add(new DetailRow { IconId = "care", Text = $"{UiText.Status(state.Content, position.RiskStatusId)}: {risk} za każdą kość" });
        }

        // "11 oczek x 2, do tego +2 z progu"
        private static string YieldNote(PositionDefinition position, StationYield station)
        {
            if (station.Pips == 0)
                return $"1 oczko daje {position.UnitsPerPip}";
            var parts = new List<string> { $"{UiText.Pips(station.Pips)} × {(station.UpkeepMissing ? position.UnitsWithoutUpkeep : position.UnitsPerPip)}" };
            if (station.Bonus > 0)
                parts.Add($"+{station.Bonus} z progu");
            if (station.SpecialBonus > 0)
                parts.Add(position.PairBonus > 0 ? $"+{station.SpecialBonus} za parę" : $"+{station.SpecialBonus} za mocną kość");
            if (station.EventBonus != 0)
                parts.Add($"{station.EventBonus:+0;-0} wydarzenie");
            if (station.DepletedLoss > 0)
                parts.Add($"-{station.DepletedLoss} puste złoże");
            return string.Join(", ", parts);
        }

        private static ThresholdRow Threshold(GameState state, PositionDefinition position, StationYield station, YieldThreshold threshold)
        {
            int bonus = ProductionRules.BonusFor(state, position.Id, threshold.Pips);
            bool reached = station.Pips >= threshold.Pips;
            bool current = reached && station.Bonus == bonus;
            return new ThresholdRow
            {
                Pips = $"{threshold.Pips}+",
                Bonus = $"+{bonus} {ResourceWords.Genitive(position.Resource)}",
                Current = current,
                State = current ? UiText.Colored(UiColors.PositiveStatusHex, "<b>jest</b>")
                    : station.Pips > 0 && station.NextPips == threshold.Pips ? $"brakuje {MissingPips(station.PipsToNext)}" : ""
            };
        }

        private static string MissingPips(int count)
        {
            return count == 1 ? "1 oczka" : $"{count} oczek";
        }

        private static DetailRow Upkeep(GameState state, PositionDefinition position)
        {
            int amount = UpkeepRules.Amount(state, position);
            string material = $"{amount} {ResourceWords.Genitive(position.UpkeepResource)}";
            var row = new DetailRow { IconId = ResourceEntry.Icon(position.UpkeepResource) };
            if (amount == 0)
                row.Text = UiText.Colored(UiColors.PositiveStatusHex, "Praca nic nie kosztuje");
            else if (UpkeepRules.IsAffordable(state, position))
                row.Text = $"Kosztuje {material} dziennie";
            else
                row.Text = UiText.Colored(UiColors.WarningHex, $"Brakuje {material}: 1 oczko da tylko {position.UnitsWithoutUpkeep}");
            return row;
        }

        // ---------- pozostałe miejsca ----------

        private static void AddLines(PlaceBadge badge, BuildingDetails details)
        {
            foreach (string line in badge.Details.Split('\n'))
            {
                if (line.Length > 0)
                    details.Notes.Add(new DetailRow { IconId = badge.IconId, Text = UiText.Capitalized(line) });
            }
        }

        // ---------- osoby ----------

        // Co zmienia kości osoby w tym miejscu, np. "Rolnik: +1 do kazdej kosci".
        private static string WorkerNote(GameState state, Resident resident, string placeId, PositionDefinition position)
        {
            var parts = new List<string>();
            int trait = DiceRules.TraitPipBonus(state, resident, placeId);
            if (trait > 0)
                parts.Add(UiText.Bonus($"{TraitName(resident, position)}: +{trait} do każdej kości"));
            int skill = StatusRules.PipBonus(resident, placeId);
            if (skill > 0)
                parts.Add(UiText.Bonus($"{state.Content.FindStatus(StatusIds.Skill).Name}: +{skill}"));
            int penalty = DiceRules.PipPenalty(state.Config, resident);
            if (penalty > 0)
                parts.Add(UiText.Colored(UiColors.WarningHex, $"stres i statusy: -{penalty}"));
            return string.Join("\n", parts);
        }

        private static string TraitName(Resident resident, PositionDefinition position)
        {
            foreach (TraitDefinition trait in resident.Traits)
            {
                bool helps = position == null ? trait.CarePipBonus > 0
                    : position.Resource == ResourceType.Food ? trait.FoodPipBonus > 0 : position.Resource == ResourceType.Water && trait.WaterPipBonus > 0;
                if (helps)
                    return trait.Name;
            }
            return "Cecha";
        }
    }
}
