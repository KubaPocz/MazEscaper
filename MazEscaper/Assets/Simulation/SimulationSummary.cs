using System;
using System.Collections.Generic;
using Core;

namespace Simulation
{
    /// <summary>
    /// Rola: statystyki z wielu gier do balansu (Część 7): odsetek wygranych, przyczyny porażek,
    /// dzień końca, braki jedzenia i wody, straty, postęp w labiryncie.
    /// </summary>
    public class SimulationSummary
    {
        public int Games { get; }
        public int Escaped { get; }
        public int AllDead { get; }
        public int LabyrinthClosed { get; }
        public int TimedOut { get; }
        public double AverageLastDay { get; }
        public int MedianLastDay { get; }
        public double AverageLossDay { get; }
        public double AverageFallen { get; }
        public double AverageWounds { get; }
        public double FallenGamesShare { get; }
        public double AverageSurvivorsOnWin { get; }
        public double ShortageGamesShare { get; }
        public double AverageFirstShortageDay { get; }
        public double AverageHungerDays { get; }
        public double AverageThirstDays { get; }
        public double ElementShare { get; }
        public double AverageElementDay { get; }
        public double AverageExpeditions { get; }
        public double AverageGatherings { get; }
        public double AverageItemsUsed { get; }
        public double AverageItemsMade { get; }
        public double AverageCrew { get; }
        public double TopTwoShare { get; }
        public double AverageSectorsKnown { get; }
        public double DayOffShare { get; }
        public double AverageStress { get; }
        public double FearShare { get; }
        public double AverageConflicts { get; }
        public double AverageUpgrades { get; }
        // Id wydarzenia -> średnia liczba wystąpień na grę, w stałej kolejności (alfabetycznie).
        // Wygrane i wszystkie gry z tą sytuacją startową; spełnione i rozdane pragnienia każdego rodzaju.
        public SortedDictionary<string, (int Won, int All)> Situations { get; } = new SortedDictionary<string, (int Won, int All)>(StringComparer.Ordinal);
        public SortedDictionary<string, (int Done, int All)> Wishes { get; } = new SortedDictionary<string, (int Done, int All)>(StringComparer.Ordinal);
        public SortedDictionary<string, double> AverageEvents { get; } = new SortedDictionary<string, double>(StringComparer.Ordinal);

        public double WinRate
        {
            get { return Games == 0 ? 0 : (double)Escaped / Games; }
        }

        public SimulationSummary(IReadOnlyList<GameRecord> records)
        {
            if (records == null)
                throw new ArgumentNullException(nameof(records));
            Games = records.Count;
            if (Games == 0)
                return;

            var lastDays = new List<int>();
            int lossDays = 0, losses = 0, winSurvivors = 0, shortageGames = 0, firstShortage = 0, elements = 0, elementDays = 0;
            double wounds = 0;
            int fallenGames = 0;
            double evenings = 0, daysOff = 0, stress = 0, fear = 0, conflicts = 0, upgrades = 0;
            double fallen = 0, hunger = 0, thirst = 0, expeditions = 0, gatherings = 0, items = 0, itemsMade = 0, crew = 0, sectors = 0, lastDaySum = 0, trips = 0, topTwo = 0;
            foreach (GameRecord record in records)
            {
                switch (record.Outcome)
                {
                    case GameOutcome.Escaped:
                        Escaped++;
                        winSurvivors += record.Survivors;
                        break;
                    case GameOutcome.AllDead:
                        AllDead++;
                        break;
                    case GameOutcome.LabyrinthClosed:
                        LabyrinthClosed++;
                        break;
                }
                if (record.TimedOut)
                    TimedOut++;
                if (record.Outcome == GameOutcome.AllDead || record.Outcome == GameOutcome.LabyrinthClosed)
                {
                    losses++;
                    lossDays += record.LastDay;
                }
                lastDays.Add(record.LastDay);
                lastDaySum += record.LastDay;
                fallen += record.Fallen;
                wounds += record.Wounds;
                if (record.Fallen > 0)
                    fallenGames++;
                hunger += record.HungerDays;
                thirst += record.ThirstDays;
                expeditions += record.Expeditions;
                gatherings += record.Gatherings;
                items += record.ItemsUsed;
                itemsMade += record.ItemsMade;
                crew += record.CrewSum;
                sectors += record.SectorsKnown;
                trips += record.CrewTrips;
                topTwo += record.TopTwoTrips;
                evenings += record.ResidentEvenings;
                daysOff += record.DaysOff;
                stress += record.StressSum;
                fear += record.FearEvenings;
                conflicts += record.Conflicts;
                upgrades += record.Upgrades;
                string situation = record.SituationId.Length > 0 ? record.SituationId : "(brak)";
                Situations.TryGetValue(situation, out (int Won, int All) games);
                Situations[situation] = (games.Won + (record.Outcome == GameOutcome.Escaped ? 1 : 0), games.All + 1);
                foreach (string wish in record.WishesDealt)
                {
                    Wishes.TryGetValue(wish, out (int Done, int All) count);
                    Wishes[wish] = (count.Done + (record.WishesFulfilled.Contains(wish) ? 1 : 0), count.All + 1);
                }
                foreach (KeyValuePair<string, int> pair in record.Events)
                {
                    AverageEvents.TryGetValue(pair.Key, out double average);
                    AverageEvents[pair.Key] = average + (double)pair.Value / Games;
                }
                if (record.FirstShortageDay > 0)
                {
                    shortageGames++;
                    firstShortage += record.FirstShortageDay;
                }
                if (record.ElementDay > 0)
                {
                    elements++;
                    elementDays += record.ElementDay;
                }
            }

            lastDays.Sort();
            AverageLastDay = lastDaySum / Games;
            MedianLastDay = lastDays[(Games - 1) / 2];
            AverageLossDay = losses == 0 ? 0 : (double)lossDays / losses;
            AverageFallen = fallen / Games;
            AverageWounds = wounds / Games;
            FallenGamesShare = (double)fallenGames / Games;
            AverageSurvivorsOnWin = Escaped == 0 ? 0 : (double)winSurvivors / Escaped;
            ShortageGamesShare = (double)shortageGames / Games;
            AverageFirstShortageDay = shortageGames == 0 ? 0 : (double)firstShortage / shortageGames;
            AverageHungerDays = hunger / Games;
            AverageThirstDays = thirst / Games;
            ElementShare = (double)elements / Games;
            AverageElementDay = elements == 0 ? 0 : (double)elementDays / elements;
            AverageExpeditions = expeditions / Games;
            AverageGatherings = gatherings / Games;
            AverageItemsUsed = items / Games;
            AverageItemsMade = itemsMade / Games;
            AverageCrew = expeditions == 0 ? 0 : crew / expeditions;
            TopTwoShare = trips == 0 ? 0 : topTwo / trips;
            AverageSectorsKnown = sectors / Games;
            DayOffShare = evenings == 0 ? 0 : daysOff / evenings;
            AverageStress = evenings == 0 ? 0 : stress / evenings;
            FearShare = evenings == 0 ? 0 : fear / evenings;
            AverageConflicts = conflicts / Games;
            AverageUpgrades = upgrades / Games;
        }
    }
}
