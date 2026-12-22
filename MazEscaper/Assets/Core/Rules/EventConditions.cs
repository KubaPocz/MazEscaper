using System;

namespace Core
{
    /// <summary>
    /// Rola: warunek wydarzenia jako strategia: czy jest spełniony w danym stanie gry.
    /// Implementacje są bezstanowe; daje je EventConditions.For.
    /// </summary>
    public interface IEventCondition
    {
        bool IsMet(GameState state);
    }

    /// <summary>
    /// Rola: logika warunków z EventCondition (GDD 4.9). Jedno miejsce wiązania enuma z treści z kodem.
    /// Zmienia: nic.
    /// </summary>
    public static class EventConditions
    {
        private static readonly IEventCondition Always = new AlwaysCondition();
        private static readonly IEventCondition FoodNearlyFull = new FoodStorageNearlyFullCondition();
        private static readonly IEventCondition SpoiledOrThirsty = new FoodSpoiledOrWaterMissingCondition();

        public static IEventCondition For(EventCondition condition)
        {
            switch (condition)
            {
                case EventCondition.None: return Always;
                case EventCondition.FoodStorageNearlyFull: return FoodNearlyFull;
                case EventCondition.FoodSpoiledOrWaterMissing: return SpoiledOrThirsty;
                default: throw new ArgumentOutOfRangeException(nameof(condition), condition, null);
            }
        }

        private sealed class AlwaysCondition : IEventCondition
        {
            public bool IsMet(GameState state) => true;
        }

        // Szczury: magazyn żywności zapełniony co najmniej w RatsFoodFillPercent.
        private sealed class FoodStorageNearlyFullCondition : IEventCondition
        {
            public bool IsMet(GameState state)
            {
                ResourceStore food = state.Storehouse.Food;
                return food.Capacity > 0 && food.CurrentAmount * 100 >= food.Capacity * state.Config.RatsFoodFillPercent;
            }
        }

        // Zatrucie: ostatniego wieczoru zepsuło się dużo żywności albo zabrakło wody.
        private sealed class FoodSpoiledOrWaterMissingCondition : IEventCondition
        {
            public bool IsMet(GameState state)
            {
                EveningReport report = state.EveningReport;
                return report != null
                    && (report.SpoiledFood >= state.Config.PoisoningSpoiledFoodThreshold || report.MissingWater > 0);
            }
        }
    }
}
