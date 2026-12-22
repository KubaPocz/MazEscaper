using Core;
using NUnit.Framework;

namespace Tests
{
    // Czysta ekonomia (bez statusów z czynności), żeby liczby były dokładne przez 10 dni.
    public class BalanceOverTenDaysTests
    {
        private const string Farm = "farm";
        private const string Well = "well";

        // Jeden pelny dzien: Poranek -> Dzien (przydzial) -> Wieczor (raport) -> Poranek.
        private static EveningReport RunDay(GameState state, params ICommand[] commands)
        {
            new AdvancePhaseCommand().Execute(state); // Dzien
            TestHelpers.SetDice(state, TestHelpers.DefaultDieValue); // liczby bez losowania kości
            foreach (ICommand command in commands)
            {
                command.Execute(state);
            }

            new AdvancePhaseCommand().Execute(state); // Wieczor
            EveningReport report = state.EveningReport;
            new AdvancePhaseCommand().Execute(state); // Poranek (czysci plan)
            return report;
        }

        private static ICommand[] GoodPlan(GameState state)
        {
            var farmer = state.Residents[0].Id;
            var carrier = state.Residents[1].Id;
            return new ICommand[]
            {
                new AssignDieCommand(farmer, 0, Farm),
                new AssignDieCommand(farmer, 1, Farm),
                new AssignDieCommand(farmer, 2, Farm),
                new AssignDieCommand(carrier, 0, Well),
                new AssignDieCommand(carrier, 1, Well),
                new AssignDieCommand(carrier, 2, Well),
            };
        }

        private static int Stock(GameState state, ResourceType type)
        {
            return state.Storehouse.Get(type).CurrentAmount;
        }

        [Test]
        public void GoodPlan_TenDays_NoShortageAndStableStock()
        {
            GameState state = TestHelpers.MakeState(80, 80, null, content: TestHelpers.EconomyContent());

            for (int day = 1; day <= 10; day++)
            {
                EveningReport report = RunDay(state, GoodPlan(state));

                Assert.AreEqual(0, report.MissingFood, "zywnosc, dzien " + day);
                Assert.AreEqual(0, report.MissingWater, "woda, dzien " + day);
                Assert.AreEqual(80, Stock(state, ResourceType.Food), "zapas zywnosci, dzien " + day);
                Assert.AreEqual(80 + 4 * day, Stock(state, ResourceType.Water), "zapas wody, dzien " + day);
            }
        }

        [Test]
        public void NoPlan_Food_RunsShortOnFourthEvening()
        {
            GameState state = TestHelpers.MakeState(80, 80, null);

            RunDay(state);
            Assert.AreEqual(57, Stock(state, ResourceType.Food));
            RunDay(state);
            Assert.AreEqual(36, Stock(state, ResourceType.Food));
            RunDay(state);
            Assert.AreEqual(16, Stock(state, ResourceType.Food));

            EveningReport fourth = RunDay(state);

            Assert.AreEqual(20, fourth.NeededFood);
            Assert.AreEqual(16, fourth.UsedFood);
            Assert.AreEqual(4, fourth.MissingFood);
            Assert.AreEqual(0, Stock(state, ResourceType.Food));
        }

        [Test]
        public void NoPlan_Water_RunsShortOnFifthEvening()
        {
            GameState state = TestHelpers.MakeState(80, 80, null);

            for (int day = 1; day <= 4; day++)
            {
                Assert.AreEqual(0, RunDay(state).MissingWater, "dzien " + day);
            }

            Assert.AreEqual(0, Stock(state, ResourceType.Water));

            EveningReport fifth = RunDay(state);

            Assert.AreEqual(20, fifth.MissingWater);
        }

        [Test]
        public void Maintenance_FiveResidents_CostsOneThirdOfActionPoints()
        {
            GameState state = TestHelpers.MakeState(80, 80, null);

            int needed = ConsumptionRules.NeededFood(state) + ConsumptionRules.NeededWater(state);
            int perPoint = ProductionRules.UnitsPerDie(state.Config, ResourceType.Food);
            int maintenancePoints = needed / perPoint;
            int allPoints = state.ResidentCount * state.Config.DicePerResident;

            Assert.AreEqual(5, maintenancePoints);
            Assert.AreEqual(allPoints, maintenancePoints * 3);
        }
    }
}