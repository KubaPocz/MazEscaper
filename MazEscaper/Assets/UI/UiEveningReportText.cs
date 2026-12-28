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

        // "96 → 82", wynik większy i pogrubiony.
        public static string LedgerBalance(EveningLedger ledger, ResourceType resource)
        {
            return $"{ledger.Before(resource)} → <size={UiStyle.KeySize}><b>{ledger.After(resource)}</b></size>";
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
                case LedgerKind.Spoilage: return "Zepsuło się";
                case LedgerKind.Overflow: return "Nie zmieściło się";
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
                notes.Add(UiText.Colored(UiColors.DangerHex, $"Zabrakło {missing}: {Names(state, resource == ResourceType.Food ? report.HungryResidentIds : report.ThirstyResidentIds)}"));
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
                    notes.Add(UiText.Colored(UiColors.WarningHex, (left > 0 ? $"Złoże: zostało {left}." : $"Złoże puste: {state.Config.DepletedYieldPercent}% plonu.")
                        + $" Powiększy je zmapowanie strefy z {ResourceWords.Instrumental(resource)}"));
            }
            return string.Join("\n", notes);
        }

        public static string PortionName(FoodPortion portion)
        {
            switch (portion)
            {
                case FoodPortion.Modest: return "Skromna";
                case FoodPortion.Lavish: return "Obfita";
                default: return "Zwykła";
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

        public static List<DetailRow> People(GameState state)
        {
            var rows = new List<DetailRow>();
            foreach (FallenResident fallen in state.Fallen)
            {
                if (fallen.Day == state.CurrentDay)
                    rows.Add(new DetailRow { IconId = "fallen", Title = UiText.Colored(UiColors.DangerHex, $"Nie żyje {fallen.Name}"), Text = UiText.Capitalized(fallen.Cause) });
            }
            // Komu zmienił się tylko stres, i to tak samo: jeden wiersz dla wszystkich.
            var alike = new List<(StressChange change, string text, List<string> names)>();
            foreach (Resident resident in state.Residents)
            {
                string statuses = StatusChanges(state, resident);
                StressChange stress = state.RecentStressChanges.Find(change => change.ResidentId == resident.Id);
                if (statuses.Length > 0)
                {
                    rows.Add(new DetailRow
                    {
                        Portrait = UiPortraits.Of(state, resident.Id), Title = resident.Name,
                        Text = stress != null ? $"{statuses}, {Reasons(stress)}" : statuses,
                        Side = stress != null ? StressAmount(stress, $"stres {stress.Before} → {stress.After}%") : ""
                    });
                }
                else if (stress != null)
                {
                    string text = StressAmount(stress, $"stres {stress.After - stress.Before:+0;-0}%") + Reasons(stress);
                    List<string> names = alike.Find(group => group.text == text).names;
                    if (names != null)
                        names.Add(resident.Name);
                    else
                        alike.Add((stress, text, new List<string> { resident.Name }));
                }
            }
            foreach ((StressChange change, string _, List<string> names) in alike)
            {
                rows.Add(new DetailRow
                {
                    IconText = UiText.StressIcon, Title = UiText.Listed(names), Text = UiText.Capitalized(Reasons(change)),
                    Side = StressAmount(change, $"stres {change.After - change.Before:+0;-0}%")
                });
            }
            AddWishes(state, rows);
            AddWork(state, rows);
            if (rows.Count == 0)
                rows.Add(new DetailRow { Text = UiText.Colored(UiColors.MutedHex, "Nic się nie zmieniło.") });
            return rows;
        }

        private static void AddWishes(GameState state, List<DetailRow> rows)
        {
            foreach (ChronicleEntry entry in state.Chronicle)
            {
                if (entry.Kind != ChronicleKind.WishFulfilled || entry.Day != state.CurrentDay || !(AssignmentRules.FindResident(state, entry.ResidentId.Value) is Resident happy))
                    continue;
                rows.Add(new DetailRow
                {
                    Portrait = UiPortraits.Of(state, happy.Id), Title = UiText.Colored(UiColors.PositiveStatusHex, $"{happy.Name}: spełnione pragnienie"),
                    Text = $"{WishWords.Name(happy.Wish)}. Codziennie {UiWishText.RerollsText(state.Config)}."
                });
            }
        }

        // Co powstało wieczorem: przedmiot, naprawa, część i ulepszenie osady.
        private static void AddWork(GameState state, List<DetailRow> rows)
        {
            if (state.CraftedItem != null)
                rows.Add(new DetailRow { IconId = state.CraftedItem.Definition.Id, Title = $"Gotowe: {UiWorkshopText.ItemName(state.CraftedItem)}", Text = UiText.Capitalized(UiWorkshopText.ItemEffect(state.Content, state.CraftedItem.Definition)) });
            if (state.RepairedItemId != null && state.Equipment.Find(state.RepairedItemId.Value) is EquipmentItem repaired)
                rows.Add(new DetailRow { IconId = repaired.Definition.Id, Title = $"Naprawione: {UiWorkshopText.ItemName(repaired)}", Side = UiWorkshopText.UseCount(repaired.UsesLeft) });
            if (state.CraftedPartId != null)
                rows.Add(new DetailRow { IconId = state.CraftedPartId, Title = $"Gotowa część: {UiWorkshopText.PartName(state.Content, state.CraftedPartId)}" });
            string built = UiSettlementUpgradeText.ReportLine(state);
            if (built.Length > 0)
                rows.Add(new DetailRow { IconId = PlaceBadges.BuildId, Text = built });
        }

        // Mniej stresu to dobra wiadomość, więc zielona.
        private static string StressAmount(StressChange change, string text)
        {
            return change.After < change.Before ? UiText.Colored(UiColors.PositiveStatusHex, text) : text;
        }

        private static string Reasons(StressChange change)
        {
            var reasons = new List<string>();
            foreach (StressReason reason in change.Reasons)
                reasons.Add(UiText.StressReasonText(reason));
            return string.Join(", ", reasons);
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
        public static List<DetailRow> Tomorrow(GameState state)
        {
            var rows = new List<DetailRow>();
            foreach (SettlementEvent settlementEvent in SettlementEventRules.ActiveOn(state, state.CurrentDay + 1))
                rows.Add(TomorrowEvent(state, settlementEvent.Definition));
            if (state.NextClosing != null)
                rows.Add(new DetailRow { IconId = "closed", Tone = CardTone.Warning, Text = $"{UiText.Colored(UiColors.WarningHex, "<b>Zamknie się przejście</b>")} {PassageWords.Name(state.Labyrinth, state.NextClosing.Passage)}." });
            IReadOnlyList<Resident> quarrel = state.Phase == Phase.Evening ? ConflictRules.PairOn(state, state.CurrentDay + 1) : null;
            if (quarrel != null)
                rows.Add(new DetailRow { IconText = UiText.StatusIconOnly(state.Content.FindStatus(StatusIds.Conflict)), Text = $"Rano kłótnia: {quarrel[0].Name} i {quarrel[1].Name} (obie osoby w stresie)." });
            if (rows.Count == 0)
                rows.Add(new DetailRow { Text = UiText.Colored(UiColors.MutedHex, "Nic nie zapowiedziano.") });
            return rows;
        }

        private static DetailRow TomorrowEvent(GameState state, SettlementEventDefinition definition)
        {
            if (SettlementUpgradeRules.ProtectionFrom(state, definition.Id) is SettlementUpgradeDefinition protection)
                return new DetailRow { IconId = definition.Id, Tone = CardTone.Good, Text = $"{definition.Name}: {protection.Name} chroni osadę." };
            string preparation = UiTooltips.Preparation(state, definition);
            CardTone tone = definition.IsNegative ? CardTone.Warning : CardTone.Good;
            return new DetailRow
            {
                IconId = definition.Id, Tone = tone,
                Text = UiText.Colored(UiColors.HexOf(tone), $"<b>{definition.Name}</b>: {UiTooltips.EventHarm(state, definition)}.") + (preparation.Length > 0 ? $" {preparation}." : "")
            };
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
