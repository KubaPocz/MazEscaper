using NUnit.Framework;
using Core;

namespace Tests
{
    // Plon stanowiska: suma oczek wszystkich kości razy wartość oczka (żywność i woda 2, drewno i kamień 1)
    // plus premia najwyższego progu (6: +2, 12: +5, 18: +10, 24: +16).
    public class ProductionRulesTests
    {
        private static void AddDice(GameState state, int residentId, string target, int count)
        {
            for (int i = 0; i < count; i++)
                TestHelpers.AddDie(state, residentId, target);
        }

        [TestCase(0, 0)]
        [TestCase(5, 0)]
        [TestCase(6, 2)]
        [TestCase(11, 2)]
        [TestCase(12, 5)]
        [TestCase(18, 10)]
        [TestCase(36, 16)]
        public void BonusFor_HighestReachedThresholdOnly(int pips, int expected)
        {
            Assert.AreEqual(expected, ProductionRules.BonusFor(TestHelpers.MakeState().Config, pips));
        }

        // Przykład z ustaleń: trzy osoby po jednej szóstce = 18 oczek, trzeci próg.
        [Test]
        public void Station_SumsDiceOfDifferentResidents()
        {
            var state = TestHelpers.MakeState();
            TestHelpers.SetDice(state, 6);
            for (int id = 0; id < 3; id++)
                AddDice(state, id, "farm", 1);

            StationYield farm = ProductionRules.Station(state, "farm");

            Assert.AreEqual((18, 36, 10, 46), (farm.Pips, farm.Base, farm.Bonus, farm.Total));
            Assert.AreEqual((24, 16, 6), (farm.NextPips, farm.NextBonus, farm.PipsToNext));
            Assert.AreEqual(46, ProductionRules.Produced(state, ResourceType.Food));
            Assert.AreEqual(0, ProductionRules.Produced(state, ResourceType.Water));
        }

        [Test]
        public void Station_AboveLastThreshold_HasNoNext()
        {
            var state = TestHelpers.MakeState();
            AddDice(state, 0, "farm", 3);
            AddDice(state, 1, "farm", 3);

            StationYield farm = ProductionRules.Station(state, "farm");

            Assert.AreEqual(24 * 2 + 16, farm.Total);
            Assert.IsFalse(farm.HasNext);
            Assert.AreEqual(0, farm.PipsToNext);
        }

        [Test]
        public void Produced_TraitPip_OnlyOnItsResource()
        {
            var state = TestHelpers.MakeState();
            TestHelpers.SetTrait(state, 0, "waterbearer");
            TestHelpers.SetTrait(state, 1, "waterbearer");
            AddDice(state, 0, "farm", 3);
            AddDice(state, 1, "well", 3);

            Assert.AreEqual(12 * 2 + 5, ProductionRules.Produced(state, ResourceType.Food));
            Assert.AreEqual(15 * 2 + 5, ProductionRules.Produced(state, ResourceType.Water));
        }

        [Test]
        public void Produced_Sickness_TakesPipFromEveryDie_NotBelowOne()
        {
            var state = TestHelpers.MakeState();
            StatusSystem.Grant(state, state.Residents[0], state.Content.FindStatus("sickness"), false);
            state.Dice.Set(0, new[] { 3, 5, 1 });
            AddDice(state, 0, "farm", 3);

            // 2 + 4 + 1 = 7 oczek, pierwszy próg.
            Assert.AreEqual(7 * 2 + 2, ProductionRules.Produced(state, ResourceType.Food));
        }

        [Test]
        public void Produced_RestDiceProduceNothing()
        {
            var state = TestHelpers.MakeState();
            AddDice(state, 0, AssignmentPlan.RestId, 3);

            Assert.AreEqual(0, ProductionRules.Produced(state, ResourceType.Food));
            Assert.AreEqual(0, ProductionRules.Produced(state, ResourceType.Water));
        }

        // Przykład z GDD: 9 oczek na Uprawie = 20 żywności. Kamieniołom: wyrzucona 5 dokłada 2.
        [TestCase("farm", 20)]
        [TestCase("well", 20)]
        [TestCase("lumber", 11)]
        [TestCase("quarry", 13)]
        public void Station_NinePips_DependsOnUnitsPerPip(string positionId, int expected)
        {
            var state = TestHelpers.MakeState();
            state.Dice.Set(0, new[] { 4, 5 });
            AddDice(state, 0, positionId, 2);

            Assert.AreEqual(expected, ProductionRules.Station(state, positionId).Total);
        }

        // Szóstka Rolnika liczy się jako 7: premia nie przepada na najlepszej kości.
        [Test]
        public void Station_TraitRaisesSixAboveDieFaces()
        {
            var state = TestHelpers.MakeState();
            TestHelpers.SetTrait(state, 0, "farmer");
            TestHelpers.SetDice(state, 6);
            AddDice(state, 0, "farm", 1);

            Assert.AreEqual(7, ProductionRules.Station(state, "farm").Pips);
        }

        [Test]
        public void PositionDefinition_PipWithoutYield_Throws()
        {
            Assert.Throws<System.ArgumentException>(() => new PositionDefinition("x", "X", ResourceType.Wood, 6, unitsPerPip: 0));
        }

        // Podgląd przeciąganej kości liczy też próg, który ta kość przekroczy.
        [Test]
        public void DieGain_IncludesCrossedThreshold_AndMatchesRealGain()
        {
            var state = TestHelpers.MakeState();
            state.Phase = Phase.Day;
            state.Dice.Set(0, new[] { 4, 2, 3 });
            new AssignDieCommand(0, 0, "farm").Execute(state);
            Resident resident = state.Residents[0];

            Assert.AreEqual(3 * 2 + 2, ProductionRules.DieGain(state, resident, 2, "farm"), "4 + 3 = 7: prog 6");
            int before = ProductionRules.Produced(state, ResourceType.Food);
            int preview = ProductionRules.DieGain(state, resident, 1, "farm");
            new AssignDieCommand(0, 1, "farm").Execute(state);

            Assert.AreEqual(2 * 2 + 2, preview);
            Assert.AreEqual(before + preview, ProductionRules.Produced(state, ResourceType.Food));
        }
    }
}
