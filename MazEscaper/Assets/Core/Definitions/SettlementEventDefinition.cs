using System;

namespace Core
{
    /// <summary>
    /// Rola: opis wydarzenia w osadzie z katalogu GDD 4.9 (czas, warunek, waga w losowaniu i skutki).
    /// Skutki to dane, które czytają reguły i systemy:
    /// - modyfikatory na każdy dzień trwania: produkcja żywności/wody %, zużycie wody %;
    /// - na start: utrata części żywności %, status dla kilku losowych mieszkańców
    ///   (StartStatusPaired: dla dwóch, każdy wskazuje drugiego, np. Konflikt w osadzie);
    /// - nocą (wieczorem każdego dnia trwania): status z szansą dla każdego, chyba że wykonano czynność przeciwdziałającą.
    /// Tylko dane. Tworzy: GameContent. Używają: SettlementEventRules, SettlementEventSystem.
    /// </summary>
    public class SettlementEventDefinition
    {
        public string Id { get; }
        public string Name { get; }
        public bool IsNegative { get; }
        public EventTiming Timing { get; }
        public EventCondition Condition { get; }
        public int Weight { get; }
        public int DurationDays { get; }
        public int DurationMaxDays { get; }

        public int FoodProductionPercent { get; }
        public int WaterProductionPercent { get; }
        public int WaterConsumptionPercent { get; }
        public int FoodLossPercent { get; }
        public string StartStatusId { get; }
        public int StartStatusCount { get; }
        public string NightStatusId { get; }
        public int NightStatusChancePercent { get; }
        public string CounterActionId { get; }
        public bool StartStatusPaired { get; }

        public SettlementEventDefinition(string id, string name, bool isNegative, EventTiming timing, int weight,
            EventCondition condition = EventCondition.None, int durationDays = 1, int? durationMaxDays = null,
            int foodProductionPercent = 0, int waterProductionPercent = 0, int waterConsumptionPercent = 0,
            int foodLossPercent = 0, string startStatusId = null, int startStatusCount = 0,
            string nightStatusId = null, int nightStatusChancePercent = 0, string counterActionId = null,
            bool startStatusPaired = false)
        {
            if (startStatusPaired && (startStatusId == null || startStatusCount != 2))
                throw new ArgumentException($"Wydarzenie '{id}': status w parze wymaga statusu na start dla 2 osob.");
            if (weight < 1)
                throw new ArgumentException($"Wydarzenie '{id}': waga musi wynosic co najmniej 1.");
            if (durationDays < 1 || (durationMaxDays.HasValue && durationMaxDays.Value < durationDays))
                throw new ArgumentException($"Wydarzenie '{id}': zly czas trwania.");
            if (foodLossPercent < 0 || foodLossPercent > 100)
                throw new ArgumentException($"Wydarzenie '{id}': utrata zywnosci musi byc w zakresie 0-100%.");
            if (startStatusId != null && startStatusCount < 1)
                throw new ArgumentException($"Wydarzenie '{id}': status na start wymaga liczby osob >= 1.");
            if (nightStatusId != null && (nightStatusChancePercent < 1 || nightStatusChancePercent > 100))
                throw new ArgumentException($"Wydarzenie '{id}': szansa statusu nocnego musi byc w zakresie 1-100%.");

            Id = id;
            Name = name;
            IsNegative = isNegative;
            Timing = timing;
            Condition = condition;
            Weight = weight;
            DurationDays = durationDays;
            DurationMaxDays = durationMaxDays ?? durationDays;
            FoodProductionPercent = foodProductionPercent;
            WaterProductionPercent = waterProductionPercent;
            WaterConsumptionPercent = waterConsumptionPercent;
            FoodLossPercent = foodLossPercent;
            StartStatusId = startStatusId;
            StartStatusCount = startStatusCount;
            NightStatusId = nightStatusId;
            NightStatusChancePercent = nightStatusChancePercent;
            CounterActionId = counterActionId;
            StartStatusPaired = startStatusPaired;
        }

        public int ProductionPercent(ResourceType resource)
        {
            switch (resource)
            {
                case ResourceType.Food: return FoodProductionPercent;
                case ResourceType.Water: return WaterProductionPercent;
                default: return 0;
            }
        }

        public int ConsumptionPercent(ResourceType resource)
        {
            return resource == ResourceType.Water ? WaterConsumptionPercent : 0;
        }
    }
}
