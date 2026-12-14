using System.Collections.Generic;
using System.Text;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: pokazuje ostatni raport wieczorny (produkcja, zużycie, psucie, straty, braki, kto głodny).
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
            if (report.ProducedFood > 0 || report.ProducedWater > 0)
                builder.AppendLine($"Wyprodukowano: {report.ProducedFood} zywnosci, {report.ProducedWater} wody");
            if (report.LostFood > 0 || report.LostWater > 0)
                builder.AppendLine($"Przepadlo (pelny magazyn): {report.LostFood} zywnosci, {report.LostWater} wody");

            builder.AppendLine($"Zywnosc: zjedzono {report.UsedFood} z {report.NeededFood}");
            builder.AppendLine($"Woda: wypito {report.UsedWater} z {report.NeededWater}");

            if (report.SpoiledFood > 0)
                builder.AppendLine($"Zepsulo sie: {report.SpoiledFood} zywnosci");
            if (report.MissingFood > 0)
                builder.AppendLine($"Brakuje: {report.MissingFood} zywnosci");
            if (report.MissingWater > 0)
                builder.AppendLine($"Brakuje: {report.MissingWater} wody");
            if (report.HungryResidentIds.Count > 0)
                builder.AppendLine($"Bez jedzenia (Glod): {Names(state, report.HungryResidentIds)}");
            if (report.ThirstyResidentIds.Count > 0)
                builder.AppendLine($"Bez wody (Pragnienie): {Names(state, report.ThirstyResidentIds)}");

            text.text = builder.ToString();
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
