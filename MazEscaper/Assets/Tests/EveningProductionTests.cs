using NUnit.Framework;
using Core;

namespace Tests
{
    public class EveningProductionTests
    {
        private static void AssignThreeToFarm(GameState state, int residentId = 0)
        {
            state.Phase = Phase.Day;
            for (int i = 0; i < 3; i++)
                TestHelpers.Assign(state, residentId, "farm");
        }

        [Test]
        public void ApplyPhase_ProductionIsAddedBeforeConsumptionAndSpoilage()
        {
            var state = TestHelpers.MakeState(80, 80);
            AssignThreeToFarm(state);

            EveningPhaseSystem.ApplyPhase(state);

            // 80 + 29 = 109, zużycie 20 -> 89, psucie 4 -> 85
            Assert.AreEqual(85, state.Storehouse.Food.CurrentAmount);
            Assert.AreEqual(60, state.Storehouse.Water.CurrentAmount);
            Assert.AreEqual(29, state.EveningReport.ProducedFood);
            Assert.AreEqual(20, state.EveningReport.UsedFood);
            Assert.AreEqual(4, state.EveningReport.SpoiledFood);
        }

        [Test]
        public void ApplyPhase_FarmerAddsPipToEveryDie()
        {
            var state = TestHelpers.MakeState(80, 80);
            TestHelpers.SetTrait(state, 0, "farmer");
            AssignThreeToFarm(state);

            EveningPhaseSystem.ApplyPhase(state);

            Assert.AreEqual(15 * 2 + 5, state.EveningReport.ProducedFood);
        }

        [Test]
        public void ApplyPhase_OverflowIsLostAndReported()
        {
            var state = TestHelpers.MakeState(395, 80);
            AssignThreeToFarm(state);

            EveningPhaseSystem.ApplyPhase(state);

            // 395 + 29 -> przycięte do 400 (przepadło 24), zużycie 20 -> 380, psucie 19 -> 361
            Assert.AreEqual(24, state.EveningReport.LostFood);
            Assert.AreEqual(361, state.Storehouse.Food.CurrentAmount);
        }

        [Test]
        public void ApplyPhase_FrugalResidentReducesConsumption()
        {
            var state = TestHelpers.MakeState(80, 80);
            TestHelpers.SetTrait(state, 0, "frugal");

            EveningPhaseSystem.ApplyPhase(state);

            Assert.AreEqual(19, state.EveningReport.UsedFood);
            Assert.AreEqual(19, state.EveningReport.UsedWater);
        }

        [Test]
        public void ApplyPhase_LogsProductionAndOverflow()
        {
            var state = TestHelpers.MakeState(395, 80);
            AssignThreeToFarm(state);

            EveningPhaseSystem.ApplyPhase(state);

            var texts = new System.Collections.Generic.List<string>();
            foreach (EventLogEntry entry in state.EventLog.Entries)
                texts.Add(entry.Text);

            Assert.IsTrue(texts.Exists(t => t.Contains("Wyprodukowano 29 zywnosci")));
            Assert.IsTrue(texts.Exists(t => t.Contains("przepadlo 24 zywnosci")));
        }

        // Drewno i kamień trafiają do magazynu, a nadwyżka przepada i jest w raporcie.
        [Test]
        public void ApplyPhase_WoodAndStone_GoToStorehouse()
        {
            var state = TestHelpers.MakeState(80, 80);
            state.Phase = Phase.Day;
            for (int i = 0; i < 3; i++)
            {
                TestHelpers.Assign(state, 0, "lumber");
                TestHelpers.Assign(state, 1, "quarry");
            }
            ResourceStore stone = state.Storehouse.Stone;
            stone.AddResource(stone.Capacity);
            int wood = state.Storehouse.Wood.CurrentAmount;

            Assert.AreEqual(21, ResourceForecastSystem.MaterialBalance(state, ResourceType.Wood), "12 oczek + prog 5 + para 4");
            Assert.AreEqual(0, ResourceForecastSystem.MaterialBalance(state, ResourceType.Stone), "pelny magazyn");
            EveningPhaseSystem.ApplyPhase(state);

            Assert.AreEqual(wood + 21, state.Storehouse.Wood.CurrentAmount);
            Assert.AreEqual((21, 0), (state.EveningReport.ProducedWood, state.EveningReport.LostWood));
            Assert.AreEqual((17, 17), (state.EveningReport.ProducedStone, state.EveningReport.LostStone));
        }

        // Prognoza drewna odejmuje dzisiejsze czynności; po rozliczeniu wieczoru nic już się nie zmieni.
        [Test]
        public void MaterialBalance_CountsActionCosts()
        {
            var state = TestHelpers.MakeState(80, 80);
            state.Phase = Phase.Day;
            TestHelpers.Assign(state, 0, "campfire");
            int cost = state.Content.FindAction("campfire").CostPerDie;

            Assert.AreEqual(-cost, ResourceForecastSystem.MaterialBalance(state, ResourceType.Wood));
            state.Phase = Phase.Evening;
            Assert.AreEqual(0, ResourceForecastSystem.MaterialBalance(state, ResourceType.Wood));
        }

        [Test]
        public void EnteringMorning_ClearsAssignmentPlan()
        {
            var state = TestHelpers.MakeState();
            var advance = new AdvancePhaseCommand();

            advance.Execute(state); // Poranek -> Dzień
            TestHelpers.Assign(state, 0, "farm");
            advance.Execute(state); // Dzień -> Wieczór
            advance.Execute(state); // Wieczór -> Poranek

            Assert.AreEqual(Phase.Morning, state.Phase);
            Assert.AreEqual(0, state.Assignments.Entries.Count);
        }
    }
}
