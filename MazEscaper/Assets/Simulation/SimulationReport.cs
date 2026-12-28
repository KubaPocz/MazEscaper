using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Simulation
{
    /// <summary>
    /// Rola: tekst raportu z symulacji (konsola, plik) i CSV z wynikiem każdej gry do dalszej analizy.
    /// Liczby w kulturze niezmiennej (kropka dziesiętna), żeby CSV czytał się wszędzie tak samo.
    /// </summary>
    public static class SimulationReport
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        public static string Text(SimulationSummary summary, string botName, int firstSeed)
        {
            var b = new StringBuilder();
            b.AppendLine($"Symulacja: {summary.Games} gier, bot {botName}, seedy {firstSeed}..{firstSeed + summary.Games - 1}");
            b.AppendLine();
            b.AppendLine("Wynik");
            Line(b, "Wygrane (ucieczka)", Share(summary.Escaped, summary.Games));
            Line(b, "Porażka: labirynt zamknięty", Share(summary.LabyrinthClosed, summary.Games));
            Line(b, "Porażka: wszyscy martwi", Share(summary.AllDead, summary.Games));
            if (summary.TimedOut > 0)
                Line(b, "Przerwane (limit dni)", Share(summary.TimedOut, summary.Games));
            Line(b, "Dzień końca: średnio / mediana", $"{Number(summary.AverageLastDay)} / {summary.MedianLastDay}");
            Line(b, "Dzień porażki (średnio)", Number(summary.AverageLossDay));
            b.AppendLine();
            b.AppendLine("Przetrwanie");
            Line(b, "Gry z brakiem jedzenia lub wody", Percent(summary.ShortageGamesShare));
            Line(b, "Pierwszy brak (średni dzień)", Number(summary.AverageFirstShortageDay));
            Line(b, "Wieczory z głodem / pragnieniem", $"{Number(summary.AverageHungerDays)} / {Number(summary.AverageThirstDays)}");
            Line(b, "Rany w wyprawach na grę", Number(summary.AverageWounds));
            Line(b, "Polegli na grę", Number(summary.AverageFallen));
            Line(b, "Gry z poległym", Percent(summary.FallenGamesShare));
            Line(b, "Ocaleni przy wygranej", Number(summary.AverageSurvivorsOnWin));
            Line(b, "Dni wolne (część osobodni)", Percent(summary.DayOffShare));
            Line(b, "Stres średni / czas w Strachu", $"{Number(summary.AverageStress)} / {Percent(summary.FearShare)}");
            Line(b, "Konflikty na grę", Number(summary.AverageConflicts));
            Line(b, "Ulepszenia osady na grę", Number(summary.AverageUpgrades));
            b.AppendLine();
            b.AppendLine("Wydarzenia na grę");
            foreach (KeyValuePair<string, double> pair in summary.AverageEvents)
                Line(b, pair.Key, pair.Value.ToString("0.00", Invariant));
            b.AppendLine();
            b.AppendLine("Wygrane według sytuacji startowej");
            foreach (KeyValuePair<string, (int Won, int All)> pair in summary.Situations)
                Line(b, pair.Key, Share(pair.Value.Won, pair.Value.All));
            b.AppendLine();
            b.AppendLine("Spełnione pragnienia");
            foreach (KeyValuePair<string, (int Done, int All)> pair in summary.Wishes)
                Line(b, pair.Key, Share(pair.Value.Done, pair.Value.All));
            b.AppendLine();
            b.AppendLine("Labirynt");
            Line(b, "Element ucieczki zdobyty", Percent(summary.ElementShare));
            Line(b, "Dzień zdobycia (średnio)", Number(summary.AverageElementDay));
            Line(b, "Wyprawy na grę", Number(summary.AverageExpeditions));
            Line(b, "W tym zbieranie", Number(summary.AverageGatherings));
            Line(b, "Przedmioty zrobione / zabrane", $"{Number(summary.AverageItemsMade)} / {Number(summary.AverageItemsUsed)}");
            Line(b, "Osoby w ekipie (średnio)", Number(summary.AverageCrew));
            Line(b, "Udział dwóch najczęściej wysyłanych", Percent(summary.TopTwoShare));
            Line(b, "Znane sektory na grę", Number(summary.AverageSectorsKnown));
            return b.ToString();
        }

        public const string CsvHeader =
            "bot,seed,outcome,timed_out,last_day,survivors,fallen,wounds,expeditions,expeditions_lost,gatherings,items_used,crew_sum,crew_trips,top_two_trips,sectors_known,element_day,hunger_days,thirst_days,first_shortage_day,resident_evenings,days_off,stress_sum,fear_evenings,conflicts,upgrades,commands";

        // bot: nazwa w kolumnie, żeby kilka botów dało się zapisać do jednego pliku (nagłówek tylko raz).
        public static string Csv(IEnumerable<GameRecord> records, string bot = "", bool withHeader = true)
        {
            var b = new StringBuilder();
            if (withHeader)
                b.AppendLine(CsvHeader);
            foreach (GameRecord r in records)
            {
                b.Append(string.Join(",", new[]
                {
                    bot, r.Seed.ToString(Invariant), r.Outcome.ToString(), r.TimedOut ? "1" : "0", r.LastDay.ToString(Invariant),
                    r.Survivors.ToString(Invariant), r.Fallen.ToString(Invariant), r.Wounds.ToString(Invariant), r.Expeditions.ToString(Invariant),
                    r.ExpeditionsLost.ToString(Invariant), r.Gatherings.ToString(Invariant), r.ItemsUsed.ToString(Invariant),
                    r.CrewSum.ToString(Invariant), r.CrewTrips.ToString(Invariant), r.TopTwoTrips.ToString(Invariant), r.SectorsKnown.ToString(Invariant), r.ElementDay.ToString(Invariant),
                    r.HungerDays.ToString(Invariant), r.ThirstDays.ToString(Invariant), r.FirstShortageDay.ToString(Invariant),
                    r.ResidentEvenings.ToString(Invariant), r.DaysOff.ToString(Invariant), r.StressSum.ToString(Invariant),
                    r.FearEvenings.ToString(Invariant), r.Conflicts.ToString(Invariant), r.Upgrades.ToString(Invariant), r.Commands.ToString(Invariant)
                }));
                b.AppendLine();
            }
            return b.ToString();
        }

        private static void Line(StringBuilder b, string label, string value)
        {
            b.AppendLine($"  {label,-34}{value}");
        }

        private static string Share(int count, int total)
        {
            return $"{Percent(total == 0 ? 0 : (double)count / total)} ({count})";
        }

        private static string Percent(double share)
        {
            return (share * 100).ToString("0.0", Invariant) + "%";
        }

        private static string Number(double value)
        {
            return value.ToString("0.0", Invariant);
        }
    }
}
