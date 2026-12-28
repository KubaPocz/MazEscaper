using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: układa treść wierszy listy osadników ze stanu gry. Zmienia: nic. Używane przez: SettlerListView.
    /// </summary>
    public static class SettlerRowBuilder
    {
        // draft: układany plan wyprawy; osoby, które już w nim są, wyglądają jak na wyprawie.
        public static List<SettlerRow> Build(GameState state, ExpeditionDraft draft = null)
        {
            var rows = new List<SettlerRow>();
            foreach (Resident resident in state.Residents)
                rows.Add(Row(state, resident, draft));
            return rows;
        }

        private static SettlerRow Row(GameState state, Resident resident, ExpeditionDraft draft)
        {
            GameConfig config = state.Config;
            Expedition away = ExpeditionRules.ExpeditionOf(state, resident.Id, state.CurrentDay);
            var row = new SettlerRow
            {
                ResidentId = resident.Id,
                Name = resident.Name,
                Portrait = UiPortraits.Of(state, resident.Id),
                Stress = (float)resident.Stress / config.MaxStress,
                StressMarks = StressMarks(config),
                Statuses = StatusIcons(resident),
                AwayZone = CrewZone(state, resident.Id, draft) is int zone ? $"strefa {state.Labyrinth.LabelOf(zone)}" : null,
                Details = UiSettlerText.Brief(state, resident, away),
                PersonTooltip = UiTooltips.Resident(state, resident),
                DiceTooltip = UiTooltips.Dice(state, resident)
            };
            if (row.IsAway)
                return row;
            if (draft != null && draft.CanEdit)
            {
                row.CanJoinCrew = draft.CanJoin(resident.Id);
                row.BlockedReason = row.CanJoinCrew ? null : UiExpeditionText.UnavailableReason(state, resident);
            }
            if (row.BlockedReason != null)
                return row;
            AddDice(state, resident, row);
            row.Ration = Ration(state, resident);
            return row;
        }

        // Osoba z ekipy w labiryncie, zaplanowanej na jutro albo dopiero układanej.
        private static int? CrewZone(GameState state, int residentId, ExpeditionDraft draft)
        {
            Expedition active = ExpeditionRules.FindActive(state);
            if (active != null && active.Includes(residentId))
                return active.Target;
            return draft != null && draft.Includes(residentId) ? draft.Target.Id : (int?)null;
        }

        public static string StatusIcons(Resident resident)
        {
            var icons = new List<string>();
            foreach (ResidentStatus status in resident.Statuses)
                icons.Add(UiText.StatusIconOnly(status.Definition));
            return string.Join(" ", icons);
        }

        private static void AddDice(GameState state, Resident resident, SettlerRow row)
        {
            bool dayOff = ActivityRules.IsDayOff(state, resident.Id);
            for (int i = 0; i < DiceRules.Count(state, resident.Id); i++)
            {
                string target = state.Assignments.TargetOf(resident.Id, i);
                // Oczka z premią cechy zależą od miejsca; wolna kość pokazuje to, co da bez niej.
                int value = DiceRules.EffectiveValue(state, resident, i, target ?? AssignmentPlan.RestId);
                row.Dice.Add(new SettlerDie
                {
                    Index = i,
                    Value = value,
                    Delta = value - DiceRules.RawValue(state, resident.Id, i),
                    PlaceIconId = target != null ? UiTargets.IconId(state.Content, target) : null,
                    PlaceName = target != null ? UiTargets.Name(state.Content, target) : null,
                    Wasted = dayOff && target == null,
                    Draggable = state.Phase == Phase.Day && target == null && !dayOff,
                    CanReroll = DiceRules.CanReroll(state, resident.Id, i),
                    CanTakeBack = target != null && AssignmentRules.CanRemove(state, resident.Id, i)
                });
            }
            ResidentDice own = state.Dice.Of(resident.Id);
            row.Rerolls = own != null && state.Phase == Phase.Day ? own.RerollsLeft : 0;
        }

        // Racje to decyzja tylko przy niedoborze.
        private static SettlerRation Ration(GameState state, Resident resident)
        {
            if (state.Phase != Phase.Day || !RationRules.IsShortage(state))
                return null;
            return new SettlerRation
            {
                Reserved = resident.RationReserved,
                CanToggle = RationRules.CanToggleRation(state, resident.Id),
                Tooltip = UiTooltips.Ration(state, resident)
            };
        }

        // Progi na pasku stresu od 0 do 1: gorsze kości i Strach.
        public static float[] StressMarks(GameConfig config)
        {
            return new[] { (float)config.StressPipPenaltyMin / config.MaxStress, (float)config.StressFearMin / config.MaxStress };
        }
    }
}
