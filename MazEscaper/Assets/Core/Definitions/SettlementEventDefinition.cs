using System;

namespace Core
{
    /// <summary>
    /// Rola: opis wydarzenia w osadzie z katalogu GDD 4.9 (czas, warunek, waga w losowaniu i skutki).
    /// Skutki to dane, które czytają reguły i systemy:
    /// - modyfikatory na każdy dzień trwania: produkcja żywności/wody %, zużycie wody %;
    /// - wieczorem każdego dnia trwania: utrata części żywności %, status dla kilku losowych mieszkańców;
    /// - nocą: status z szansą dla każdego w osadzie.
    /// CounterActionId: odpowiedź za kość. Położona tego dnia: znosi skutek nocny i większe zużycie wody, stratę żywności zmniejsza
    /// do CounteredFoodLossPercent, a liczbę osób ze statusem do CounteredStatusCount. Trwale chronią ulepszenia osady (SettlementUpgradeRules).
    /// LateWeight: waga od dnia GameConfig.LateEventsFromDay (domyślnie taka sama).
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
        public int LateWeight { get; }
        public int DurationDays { get; }
        public int DurationMaxDays { get; }

        public int FoodProductionPercent { get; }
        public int WaterProductionPercent { get; }
        public int WaterConsumptionPercent { get; }
        public int FoodLossPercent { get; }
        public int CounteredFoodLossPercent { get; }
        public string EveningStatusId { get; }
        public int EveningStatusCount { get; }
        public int CounteredStatusCount { get; }
        public string NightStatusId { get; }
        public int NightStatusChancePercent { get; }
        public string CounterActionId { get; }

        public SettlementEventDefinition(string id, string name, bool isNegative, EventTiming timing, int weight,
            EventCondition condition = EventCondition.None, int durationDays = 1, int? durationMaxDays = null,
            int foodProductionPercent = 0, int waterProductionPercent = 0, int waterConsumptionPercent = 0,
            int foodLossPercent = 0, string eveningStatusId = null, int eveningStatusCount = 0,
            string nightStatusId = null, int nightStatusChancePercent = 0, string counterActionId = null,
            int counteredFoodLossPercent = 0, int counteredStatusCount = 0, int? lateWeight = null)
        {
            if (weight < 1 || (lateWeight.HasValue && lateWeight.Value < 1))
                throw new ArgumentException($"Wydarzenie '{id}': waga musi wynosić co najmniej 1.");
            if (durationDays < 1 || (durationMaxDays.HasValue && durationMaxDays.Value < durationDays))
                throw new ArgumentException($"Wydarzenie '{id}': zły czas trwania.");
            if (foodLossPercent < 0 || foodLossPercent > 100)
                throw new ArgumentException($"Wydarzenie '{id}': utrata żywności musi być w zakresie 0-100%.");
            if (counteredFoodLossPercent < 0 || counteredFoodLossPercent > foodLossPercent || counteredStatusCount < 0 || counteredStatusCount > eveningStatusCount)
                throw new ArgumentException($"Wydarzenie '{id}': odpowiedź musi zmniejszać skutek.");
            if (eveningStatusId != null && eveningStatusCount < 1)
                throw new ArgumentException($"Wydarzenie '{id}': status wieczorem wymaga liczby osób >= 1.");
            if (nightStatusId != null && (nightStatusChancePercent < 1 || nightStatusChancePercent > 100))
                throw new ArgumentException($"Wydarzenie '{id}': szansa statusu nocnego musi być w zakresie 1-100%.");

            Id = id;
            Name = name;
            IsNegative = isNegative;
            Timing = timing;
            Condition = condition;
            Weight = weight;
            LateWeight = lateWeight ?? weight;
            DurationDays = durationDays;
            DurationMaxDays = durationMaxDays ?? durationDays;
            FoodProductionPercent = foodProductionPercent;
            WaterProductionPercent = waterProductionPercent;
            WaterConsumptionPercent = waterConsumptionPercent;
            FoodLossPercent = foodLossPercent;
            CounteredFoodLossPercent = counteredFoodLossPercent;
            EveningStatusId = eveningStatusId;
            EveningStatusCount = eveningStatusCount;
            CounteredStatusCount = counteredStatusCount;
            NightStatusId = nightStatusId;
            NightStatusChancePercent = nightStatusChancePercent;
            CounterActionId = counterActionId;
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
