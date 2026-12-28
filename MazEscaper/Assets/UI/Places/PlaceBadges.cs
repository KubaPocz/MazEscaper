using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: układa tabliczki dla miejsc w osadzie i dla wydarzeń. Miejsca, z których dziś nic nie wynika
    /// (Opieka bez rannych, Ognisko bez stresu), tabliczki nie mają. Teksty czynności i wydarzeń pisze UiDayCards.
    /// Zmienia: nic. Używane przez: SettlementPlacesView, SettlementEventsView.
    /// </summary>
    public static class PlaceBadges
    {
        public const string TowerId = "tower";
        public const string BuildId = "build";

        public static List<PlaceBadge> Buildings(GameState state)
        {
            var badges = new List<PlaceBadge>();
            foreach (PositionDefinition position in state.Content.Positions)
                badges.Add(Station(state, position));
            badges.Add(Rest(state));
            foreach (DayCard card in UiDayCards.Actions(state))
                badges.Add(FromCard(state, card));
            foreach (ActionDefinition action in state.Content.Actions)
            {
                if (action.Kind == ActionKind.Workshop)
                    badges.Add(Workshop(state, action));
            }
            // Bez budowy w toku plac czeka na wybór ulepszenia.
            if (state.Construction == null && state.Assignments.DiceOn(BuildId) == 0)
                badges.Add(EmptyPlot());
            badges.Add(Tower(state));
            return badges;
        }

        public static List<PlaceBadge> Events(GameState state)
        {
            return UiDayCards.Events(state).ConvertAll(card => FromCard(state, card));
        }

        // ---------- miejsca pracy ----------

        private static PlaceBadge Station(GameState state, PositionDefinition position)
        {
            StationYield station = ProductionRules.Station(state, position.Id);
            var badge = new PlaceBadge
            {
                PlaceId = position.Id,
                TargetId = position.Id,
                IconId = position.Id,
                Title = position.Name,
                Details = UiStationText.Details(state, position),
                Depleted = state.Deposits.Left(position.Id) == 0,
                Tooltip = UiTooltips.PositionHeader(state, position),
                Action = PlaceAction.Building
            };
            AddCrew(state, badge);
            if (badge.Crew.Count > 0)
            {
                badge.Value = UiText.Bonus($"<b>+{station.Total}</b>");
                badge.Progress = UiStationText.Progress(station);
            }
            return badge;
        }

        private static PlaceBadge Rest(GameState state)
        {
            var badge = new PlaceBadge
            {
                PlaceId = AssignmentPlan.RestId,
                TargetId = AssignmentPlan.RestId,
                IconId = AssignmentPlan.RestId,
                Title = UiTargets.Name(state.Content, AssignmentPlan.RestId),
                Details = $"1 kosc, caly dzien\n{UiText.StressDelta(-SettlementUpgradeRules.DayOffRelief(state))} stresu",
                Tooltip = UiTooltips.RestHeader(state),
                Action = PlaceAction.Building
            };
            AddCrew(state, badge);
            return badge;
        }

        private static PlaceBadge Workshop(GameState state, ActionDefinition workshop)
        {
            var badge = new PlaceBadge
            {
                PlaceId = workshop.Id,
                TargetId = workshop.Id,
                IconId = workshop.Id,
                Title = workshop.Name,
                Details = UiWorkshopText.OrderLine(state),
                Tooltip = UiTooltips.ActionHeader(state, workshop),
                Action = PlaceAction.Workshop
            };
            AddCrew(state, badge);
            int ready = WorkshopCatalog.Ready(state).Count;
            if (badge.Crew.Count == 0 && ready > 0)
                badge.Value = UiText.Colored(UiColors.PositiveStatusHex, $"<b>{ready} do zrobienia</b>");
            return badge;
        }

        private static PlaceBadge EmptyPlot()
        {
            return new PlaceBadge
            {
                PlaceId = BuildId,
                IconId = BuildId,
                Title = "Plac budowy",
                Details = "wybierz ulepszenie osady",
                Action = PlaceAction.Upgrades
            };
        }

        private static PlaceBadge FromCard(GameState state, DayCard card)
        {
            var badge = new PlaceBadge
            {
                PlaceId = card.TargetId ?? card.IconId,
                TargetId = card.TargetId,
                IconId = card.IconId,
                Tone = card.Tone,
                Value = card.Short,
                Requirement = card.SlotLabel == DayCard.AnyDie ? "" : card.SlotLabel,
                DetailsReplaceValue = card.IsEvent,
                ShowsSlot = card.IsEvent && card.HasRoom && !card.Blocked,
                Title = card.Title,
                Details = card.Effect.Length > 0 && card.Detail.Length > 0 ? $"{card.Detail}\n{card.Effect}" : card.Detail + card.Effect,
                Tooltip = card.Tooltip,
                Action = card.TargetId == BuildId ? PlaceAction.Upgrades : card.IsEvent ? PlaceAction.None : PlaceAction.Building
            };
            AddCrew(state, badge);
            return badge;
        }

        // ---------- wieża: wyprawa ----------

        private static PlaceBadge Tower(GameState state)
        {
            Expedition active = ExpeditionRules.FindActive(state);
            var badge = new PlaceBadge
            {
                PlaceId = TowerId,
                IconId = TowerId,
                Title = "Wyprawa",
                Details = state.Phase == Phase.Evening ? "wybierz strefe na mapie" : "plan ukladasz wieczorem",
                Action = PlaceAction.Labyrinth
            };
            if (active == null)
            {
                if (state.Phase == Phase.Evening && !state.IsOver)
                    badge.ButtonLabel = "Zaplanuj wyprawe";
                return badge;
            }
            badge.Title = UiExpeditionText.MissionName(active.Mission);
            badge.Value = $"<b>{state.Labyrinth.LabelOf(active.Target)}</b>";
            badge.Details = UiExpeditionText.CrewLine(state, active);
            foreach (int id in active.MemberIds)
                badge.Crew.Add(new PlaceCrew { ResidentId = id, Portrait = UiPortraits.Of(state, id) });
            if (active.DepartureDay > state.CurrentDay)
                return badge;
            (int spent, int budget) = UiExpeditionText.MissionTime(state, active);
            badge.Progress = budget > 0 ? System.Math.Min(1f, (float)spent / budget) : 1f;
            badge.Details = $"{UiExpeditionText.EventCountsText(active)}\nczas {spent} z {budget}\n{badge.Details}";
            Expedition waiting = ExpeditionEventRules.PendingDecision(state);
            if (waiting == active && state.Phase != Phase.Evening)
            {
                badge.Action = PlaceAction.Decision;
                badge.ButtonLabel = $"{waiting.PendingEvent.Definition.Name}: zdecyduj";
            }
            return badge;
        }

        // ---------- kto tu jest ----------

        private static void AddCrew(GameState state, PlaceBadge badge)
        {
            if (badge.TargetId == null)
                return;
            foreach (Resident resident in state.Residents)
            {
                IReadOnlyList<int> indexes = state.Assignments.DiceIndexes(resident.Id, badge.TargetId);
                if (indexes.Count == 0)
                    continue;
                var crew = new PlaceCrew { ResidentId = resident.Id, Portrait = UiPortraits.Of(state, resident.Id) };
                foreach (int index in indexes)
                {
                    int value = DiceRules.EffectiveValue(state, resident, index, badge.TargetId);
                    crew.Dice.Add(new PlacedDie(index, value, value - DiceRules.RawValue(state, resident.Id, index),
                        AssignmentRules.CanRemove(state, resident.Id, index)));
                }
                badge.Crew.Add(crew);
            }
        }
    }
}
