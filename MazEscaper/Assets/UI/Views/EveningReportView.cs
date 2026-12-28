using System.Collections.Generic;
using System.Text;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: pokazuje ostatni raport wieczorny (produkcja, zużycie, psucie, straty, braki, kto głodny)
    /// oraz zmiany statusów i stresu z tego wieczoru, z zapowiedzią porannego Konfliktu.
    /// Wejście: state.EveningReport (null przed pierwszym wieczorem).
    /// Zmienia: tylko własny tekst. Linie z zerem są pomijane, jak we wpisach logu.
    /// Używane przez: GameController (lista widoków).
    /// </summary>
    public class EveningReportView : LabelView
    {
        private readonly StringBuilder builder = new StringBuilder();

        public override void Render(GameState state)
        {
            EveningReport report = state.EveningReport;
            if (report == null)
            {
                text.text = "Brak raportu: pierwszy wieczor jeszcze przed nami.";
                return;
            }

            builder.Clear();
            string food = UiText.Resource(ResourceType.Food, "zywnosci");
            string water = UiText.Resource(ResourceType.Water, "wody");
            if (report.ProducedFood > 0 || report.ProducedWater > 0)
                builder.AppendLine($"Wyprodukowano: {report.ProducedFood} {food}, {report.ProducedWater} {water}");
            if (report.ProducedWood > 0 || report.ProducedStone > 0)
                builder.AppendLine($"Wydobyto: {UiText.Amount(report.ProducedWood, ResourceType.Wood)}, {UiText.Amount(report.ProducedStone, ResourceType.Stone)}");
            if (report.LostFood > 0 || report.LostWater > 0)
                builder.AppendLine($"Przepadlo (pelny magazyn): {report.LostFood} {food}, {report.LostWater} {water}");
            if (report.LostWood > 0 || report.LostStone > 0)
                builder.AppendLine($"Przepadlo (pelny magazyn): {UiText.Amount(report.LostWood, ResourceType.Wood)}, {UiText.Amount(report.LostStone, ResourceType.Stone)}");

            builder.AppendLine($"{UiText.Resource(ResourceType.Food, "Zywnosc")}: zjedzono {report.UsedFood} z {report.NeededFood}");
            builder.AppendLine($"{UiText.Resource(ResourceType.Water, "Woda")}: wypito {report.UsedWater} z {report.NeededWater}");

            if (report.SpoiledFood > 0)
                builder.AppendLine($"Zepsulo sie: {report.SpoiledFood} {food}");
            if (report.MissingFood > 0)
                builder.AppendLine($"Brakuje: {report.MissingFood} {food}");
            if (report.MissingWater > 0)
                builder.AppendLine($"Brakuje: {report.MissingWater} {water}");
            if (report.HungryResidentIds.Count > 0)
                builder.AppendLine($"Bez {UiText.Resource(ResourceType.Food, "jedzenia")} ({UiText.Status(state.Content, StatusIds.Hunger)}): {Names(state, report.HungryResidentIds)}");
            if (report.ThirstyResidentIds.Count > 0)
                builder.AppendLine($"Bez {water} ({UiText.Status(state.Content, StatusIds.Thirst)}): {Names(state, report.ThirstyResidentIds)}");

            EquipmentItem crafted = state.CraftedItem;
            if (crafted != null)
                builder.AppendLine($"Warsztat: gotowy przedmiot <b>{UiWorkshopText.ItemName(crafted)}</b> ({UiWorkshopText.ItemEffect(state.Content, crafted.Definition)})");

            if (state.CraftedPartId != null)
                builder.AppendLine($"Warsztat: gotowa czesc <b>{UiWorkshopText.PartName(state.Content, state.CraftedPartId)}</b>");

            string built = UiSettlementUpgradeText.ReportLine(state);
            if (built.Length > 0)
                builder.AppendLine(built);

            AppendExpeditions(state);
            AppendDeaths(state);
            AppendStatusChanges(state);
            AppendStressChanges(state);
            text.text = builder.ToString();
        }

        // Raport ekspedycji, które wróciły dziś wieczorem (GDD 3.7).
        private void AppendExpeditions(GameState state)
        {
            foreach (Expedition expedition in ExpeditionRules.ReturnedToday(state))
            {
                builder.AppendLine();
                builder.AppendLine(UiExpeditionText.Result(state, expedition));
            }
        }

        // Śmierci z dzisiejszego wieczoru (GDD 5.9); stres pozostałych jest niżej.
        private void AppendDeaths(GameState state)
        {
            int deaths = 0;
            foreach (FallenResident fallen in state.Fallen)
            {
                if (fallen.Day != state.CurrentDay)
                    continue;
                if (deaths == 0)
                    builder.AppendLine();
                builder.AppendLine(UiText.Colored(UiColors.DangerHex, $"<b>Nie zyje {fallen.Name}</b>") + $" ({fallen.Cause})");
                deaths++;
            }
        }

        // Nowe, zakończone i pogorszone statusy, po jednej linii na zmianę.
        private void AppendStatusChanges(GameState state)
        {
            if (state.RecentStatusChanges.Count == 0)
                return;
            builder.AppendLine();
            builder.AppendLine("<b>Statusy</b>");
            foreach (StatusChange change in state.RecentStatusChanges)
            {
                Resident resident = AssignmentRules.FindResident(state, change.ResidentId);
                string name = resident != null ? resident.Name : "?";
                builder.AppendLine($"{name}: {ChangeText(change)}");
            }
        }

        // Komu zmienił się stres i dlaczego; wieczorem także kto pokłóci się rano (da się jeszcze wysłać go na wyprawę).
        private void AppendStressChanges(GameState state)
        {
            IReadOnlyList<Resident> quarrel = state.Phase == Phase.Evening ? ConflictRules.PairOn(state, state.CurrentDay + 1) : null;
            if (state.RecentStressChanges.Count == 0 && quarrel == null)
                return;
            builder.AppendLine();
            builder.AppendLine("<b>Stres</b>");
            foreach (StressChange change in state.RecentStressChanges)
            {
                Resident resident = AssignmentRules.FindResident(state, change.ResidentId);
                if (resident == null)
                    continue;
                var reasons = new List<string>();
                foreach (StressReason reason in change.Reasons)
                    reasons.Add(UiText.StressReasonText(reason));
                builder.AppendLine($"{resident.Name}: {UiText.StressDelta(change.After - change.Before)} "
                    + $"{UiText.Colored(UiColors.MutedHex, $"({string.Join(", ", reasons)})")}, teraz {UiText.Stress(state.Config, change.After)}");
            }
            if (quarrel != null)
                builder.AppendLine($"Rano {UiText.Status(state.Content, StatusIds.Conflict)}: {quarrel[0].Name} i {quarrel[1].Name} (obie osoby w stresie).");
        }

        private static string ChangeText(StatusChange change)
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
