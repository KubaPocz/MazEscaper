using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: teksty raportu wieczornego (GDD 3.7): cztery surowce z księgi wieczoru, wyprawa, ludzie i co czeka jutro.
    /// Zmienia: nic (czyste funkcje na stanie gry). Używane przez: EveningReportView, LedgerBoxView.
    /// </summary>
    public static class UiEveningReportText
    {
        // ---------- surowce ----------

        // "Zywnosc: 96 > 82"
        public static string LedgerTitle(EveningLedger ledger, ResourceType resource)
        {
            return $"{UiText.ResourceName(resource)}: {ledger.Before(resource)} > {ledger.After(resource)}";
        }

        public static string EntryName(GameState state, LedgerEntry entry)
        {
            switch (entry.Kind)
            {
                case LedgerKind.Production:
                case LedgerKind.Upkeep:
                    return state.Content.FindPosition(entry.SourceId)?.Name ?? "";
                case LedgerKind.Action:
                    return state.Content.FindAction(entry.SourceId)?.Name ?? "";
                case LedgerKind.Event:
                    return state.Content.FindEvent(entry.SourceId)?.Name ?? "";
                case LedgerKind.Consumption:
                    return entry.Resource == ResourceType.Water ? "Wypito" : PortionName(state.EveningReport.Portion) + " porcja";
                case LedgerKind.Spoilage: return "Zepsulo sie";
                case LedgerKind.Overflow: return "Nie zmiescilo sie";
                case LedgerKind.Workshop: return "Warsztat";
                default: return "Wyprawa";
            }
        }

        // Kwota ze znakiem; straty, którym da się zapobiec, są żółte.
        public static string EntryAmount(LedgerEntry entry)
        {
            string amount = $"<b>{entry.Amount:+0;-0}</b>";
            return entry.Kind == LedgerKind.Event || entry.Kind == LedgerKind.Overflow
                ? UiText.Colored(UiColors.WarningHex, amount) : amount;
        }

        // Uwaga pod wpisami: niedobór, praca bez materiału, kończące się złoże; pusta, gdy wszystko w porządku.
        public static string LedgerNote(GameState state, ResourceType resource)
        {
            EveningReport report = state.EveningReport;
            var notes = new List<string>();
            int missing = resource == ResourceType.Food ? report.MissingFood : resource == ResourceType.Water ? report.MissingWater : 0;
            if (missing > 0)
                notes.Add(UiText.Colored(UiColors.DangerHex, $"Zabraklo {missing}: {Names(state, resource == ResourceType.Food ? report.HungryResidentIds : report.ThirstyResidentIds)}"));
            foreach (PositionDefinition position in state.Content.Positions)
            {
                if (position.Resource != resource)
                    continue;
                foreach (string id in report.UnsuppliedPositionIds)
                {
                    if (id == position.Id)
                        notes.Add(UiText.Colored(UiColors.WarningHex, $"{position.Name} bez {ResourceWords.Genitive(position.UpkeepResource)}: mniejszy plon"));
                }
                if (state.Deposits.Left(position.Id) is int left && left < state.Config.DepositStart / 4)
                    notes.Add(UiText.Colored(UiColors.WarningHex, (left > 0 ? $"Zloze: zostalo {left}." : $"Zloze puste: {state.Config.DepletedYieldPercent}% plonu.")
                        + $" Powiekszy je zmapowanie strefy z {ResourceWords.Instrumental(resource)}"));
            }
            return string.Join("\n", notes);
        }

        public static string PortionName(FoodPortion portion)
        {
            switch (portion)
            {
                case FoodPortion.Modest: return "Skromna";
                case FoodPortion.Lavish: return "Obfita";
                default: return "Zwykla";
            }
        }

        // ---------- wyprawa ----------

        public static string Expeditions(GameState state)
        {
            var lines = new List<string>();
            foreach (Expedition expedition in ExpeditionRules.ReturnedToday(state))
                lines.Add(UiExpeditionText.Result(state, expedition));
            return string.Join("\n", lines);
        }

        // ---------- ludzie ----------

        public static string People(GameState state)
        {
            var lines = new List<string>();
            foreach (FallenResident fallen in state.Fallen)
            {
                if (fallen.Day == state.CurrentDay)
                    lines.Add(UiText.Colored(UiColors.DangerHex, $"<b>Nie zyje {fallen.Name}</b>") + $" ({fallen.Cause})");
            }
            var alike = new List<(string change, List<string> names)>();
            foreach (Resident resident in state.Residents)
            {
                string statuses = StatusChanges(state, resident);
                StressChange stress = state.RecentStressChanges.Find(change => change.ResidentId == resident.Id);
                if (statuses.Length > 0)
                    lines.Add($"<b>{resident.Name}</b>: {statuses}{(stress != null ? ", " + StressLine(stress, true) : "")}");
                else if (stress != null)
                    Group(alike, StressLine(stress, false), resident.Name);
            }
            // Komu zmienił się tylko stres, i to tak samo: jedna linia dla wszystkich.
            foreach ((string change, List<string> names) in alike)
                lines.Add($"<b>{string.Join(", ", names)}</b>: {change}");

            foreach (ChronicleEntry entry in state.Chronicle)
            {
                if (entry.Kind == ChronicleKind.WishFulfilled && entry.Day == state.CurrentDay && AssignmentRules.FindResident(state, entry.ResidentId.Value) is Resident happy)
                    lines.Add(UiText.Colored(UiColors.PositiveStatusHex, $"<b>{happy.Name}: spelnione pragnienie</b>")
                        + $" ({WishWords.Name(happy.Wish)}). Codziennie {UiWishText.RerollsText(state.Config)}.");
            }

            if (state.CraftedItem != null)
                lines.Add($"Warsztat: gotowy przedmiot <b>{UiWorkshopText.ItemName(state.CraftedItem)}</b> ({UiWorkshopText.ItemEffect(state.Content, state.CraftedItem.Definition)})");
            if (state.RepairedItemId != null && state.Equipment.Find(state.RepairedItemId.Value) is EquipmentItem repaired)
                lines.Add($"Warsztat: naprawiony przedmiot <b>{UiWorkshopText.ItemName(repaired)}</b> (uzycia {repaired.UsesLeft})");
            if (state.CraftedPartId != null)
                lines.Add($"Warsztat: gotowa czesc <b>{UiWorkshopText.PartName(state.Content, state.CraftedPartId)}</b>");
            string built = UiSettlementUpgradeText.ReportLine(state);
            if (built.Length > 0)
                lines.Add(built);
            return lines.Count > 0 ? string.Join("\n", lines) : UiText.Colored(UiColors.MutedHex, "Nic sie nie zmienilo.");
        }

        private static void Group(List<(string change, List<string> names)> groups, string change, string name)
        {
            foreach ((string known, List<string> names) in groups)
            {
                if (known == change)
                {
                    names.Add(name);
                    return;
                }
            }
            groups.Add((change, new List<string> { name }));
        }

        private static string StressLine(StressChange change, bool withLevels)
        {
            var reasons = new List<string>();
            foreach (StressReason reason in change.Reasons)
                reasons.Add(UiText.StressReasonText(reason));
            string amount = withLevels ? $"stres {change.Before}% > {change.After}%" : $"stres {change.After - change.Before:+0;-0}%";
            return (change.After < change.Before ? UiText.Colored(UiColors.PositiveStatusHex, amount) : amount)
                + UiText.Colored(UiColors.MutedHex, $" ({string.Join(", ", reasons)})");
        }

        private static string StatusChanges(GameState state, Resident resident)
        {
            var parts = new List<string>();
            foreach (StatusChange change in state.RecentStatusChanges)
            {
                if (change.ResidentId == resident.Id)
                    parts.Add(StatusChangeText(change));
            }
            return string.Join(", ", parts);
        }

        private static string StatusChangeText(StatusChange change)
        {
            string days = change.DaysLeft.HasValue ? $" ({change.DaysLeft} d)" : "";
            switch (change.Kind)
            {
                case StatusChangeKind.Granted:
                    return UiText.Status(change.Status) + days;
                case StatusChangeKind.Escalated:
                    return $"{UiText.Status(change.PreviousStatus)} przechodzi w {UiText.Status(change.Status)}{days}";
                default:
                    return $"{UiText.Colored(UiColors.MutedHex, "koniec:")} {UiText.Status(change.Status)}";
            }
        }

        // ---------- jutro ----------

        // Zapowiedziane i trwające wydarzenia z tym, co na nie pomaga, oraz kłótnia, której da się jeszcze uniknąć.
        public static string Tomorrow(GameState state)
        {
            var lines = new List<string>();
            foreach (SettlementEvent settlementEvent in SettlementEventRules.ActiveOn(state, state.CurrentDay + 1))
            {
                SettlementEventDefinition definition = settlementEvent.Definition;
                if (SettlementUpgradeRules.ProtectionFrom(state, definition.Id) is SettlementUpgradeDefinition protection)
                {
                    lines.Add($"{definition.Name}: {protection.Name} chroni osade.");
                    continue;
                }
                string preparation = UiTooltips.Preparation(state, definition);
                lines.Add(UiText.Colored(definition.IsNegative ? UiColors.WarningHex : UiColors.PositiveStatusHex,
                    $"<b>{definition.Name}</b>: {UiTooltips.EventHarm(state, definition)}.") + (preparation.Length > 0 ? $" {preparation}." : ""));
            }
            if (state.NextClosing != null)
                lines.Add(UiText.Colored(UiColors.WarningHex, $"<b>Zamknie sie przejscie</b> {PassageWords.Name(state.Labyrinth, state.NextClosing.Passage)}."));
            IReadOnlyList<Resident> quarrel = state.Phase == Phase.Evening ? ConflictRules.PairOn(state, state.CurrentDay + 1) : null;
            if (quarrel != null)
                lines.Add($"Rano {UiText.Status(state.Content, StatusIds.Conflict)}: {quarrel[0].Name} i {quarrel[1].Name} (obie osoby w stresie).");
            return lines.Count > 0 ? string.Join("\n", lines) : UiText.Colored(UiColors.MutedHex, "Nic nie zapowiedziano.");
        }

        private static string Names(GameState state, IReadOnlyList<int> residentIds)
        {
            var names = new List<string>();
            foreach (int id in residentIds)
            {
                Resident resident = AssignmentRules.FindResident(state, id);
                if (resident != null)
                    names.Add(resident.Name);
            }
            return string.Join(", ", names);
        }
    }
}
