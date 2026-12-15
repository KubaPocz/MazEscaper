using Core;

namespace Tests
{
    public static class TestHelpers
    {
        // Stan z jawnie ustawionymi liczbami, żeby testy nie zależały od domyślnych wartości configu.
        // Mieszkańcy są podmieniani na 5 osób o tej samej cesze (domyślnie brak cechy),
        // więc wynik nie zależy od losowania cech.
        // random: domyślnie SeededRandom(1); FakeRandom, gdy test steruje losowaniem (ryzyko statusów).
        // content: domyślnie prototyp; EconomyContent(), gdy test liczy samą ekonomię.
        public static GameState MakeState(int food = 80, int water = 80, TraitDefinition trait = null, IRandom random = null,
            GameContent content = null)
        {
            var config = new GameConfig();
            config.StartingFood = food;
            config.StartingWater = water;
            config.StartingResidentCount = 5;
            config.ActionPointsPerDay = 3;
            config.FoodPerResidentPerDay = 4;
            config.WaterPerResidentPerDay = 4;
            config.FoodWaterPerActionPoint = 8;
            config.WoodStonePerActionPoint = 4;
            config.FoodSpoilageRate = 0.05f;
            config.FoodSpoilageMinStock = 20;
            config.FoodWaterStorageCapacity = 400;
            config.ForecastHorizonDays = 10;
            config.ForecastYellowDays = 3;
            config.ForecastRedDays = 1;
            config.MaxNegativeStatuses = 2;
            config.MaxTotalApPenalty = 2;
            config.MinApForAbleResident = 1;
            config.ProtectionPeriodDays = 1;
            config.RiskChancePerPoint = 0.05f;
            config.FatigueWorkDaysThreshold = 3;
            config.ExhaustionDaysThreshold = 2;
            config.SkillMinPoints = 3;
            config.RestPointsPerResident = 1;
            config.StartingWood = 40;
            config.DailyEventChance = 0.30f;
            config.RatsFoodFillPercent = 75;
            config.PoisoningSpoiledFoodThreshold = 15;

            var state = new GameState(config, random ?? new SeededRandom(1), content);

            state.Residents.Clear();
            for (int i = 0; i < 5; i++)
                state.Residents.Add(new Resident(i, "Test" + i, trait));

            return state;
        }

        // Cecha z treści prototypu po identyfikatorze (farmer, waterbearer, handyman, frugal, tough, tracker).
        public static TraitDefinition Trait(string id)
        {
            return GameContent.CreatePrototype().FindTrait(id);
        }

        // Treść prototypu bez statusów i bez ryzyka stanowisk: systemy statusów nic wtedy nie nadają,
        // więc testy ekonomii (wiele dni tego samego planu) liczą czyste liczby bez Zmęczenia i Wprawy.
        public static GameContent EconomyContent()
        {
            GameContent prototype = GameContent.CreatePrototype();
            var positions = new System.Collections.Generic.List<PositionDefinition>();
            foreach (PositionDefinition p in prototype.Positions)
                positions.Add(new PositionDefinition(p.Id, p.Name, p.Resource, p.PointLimitPerDay));
            return new GameContent(prototype.Traits, positions, prototype.ResidentNames);
        }

        // Podmienia jednego mieszkańca na osobę z podaną cechą.
        public static void SetTrait(GameState state, int residentId, string traitId)
        {
            state.Residents[residentId] = new Resident(residentId, "Test" + residentId, Trait(traitId));
        }
    }
}
