using System.Collections.Generic;
using System.Linq;
using Core;
using NUnit.Framework;
using UI;

namespace Tests
{
    // Stres osadnika (prototyp 2.0, Etap 3): źródła, ulga, skutki progów i Konflikt. Nic tu nie losuje.
    public class StressTests
    {
        private static GameState DayState(int food = 400, int water = 400, Labyrinth labyrinth = null)
        {
            GameState state = TestHelpers.MakeState(food, water, random: new FakeRandom(),
                content: TestHelpers.WoundContent(), labyrinth: labyrinth);
            state.Phase = Phase.Day;
            return state;
        }

        private static int[] Stress(GameState state)
        {
            return state.Residents.Select(r => r.Stress).ToArray();
        }

        private static Expedition SendOvernight(GameState state, ThreatLevel threat, int food = 100)
        {
            var target = new GridPosition(2, 1);
            state.Labyrinth.Get(target).State = SectorState.Mapped;
            state.Phase = Phase.Evening;
            new PlanExpeditionCommand(new ExpeditionPlan(MissionType.Gathering, target, new[] { 0, 1 })).Execute(state);
            Expedition expedition = state.Expeditions[0];
            expedition.ReturnDay = expedition.DepartureDay + 1;
            expedition.FoodLeft = food;
            expedition.WaterLeft = 100;
            state.CurrentDay = expedition.DepartureDay;
            return expedition;
        }

        // ---------- Źródła i ulga ----------

        [Test]
        public void Shortage_FoodAndWaterTogether_IsOneStress()
        {
            GameState state = DayState(food: 0, water: 0);

            PhaseSystem.NextPhase(state);

            CollectionAssert.AreEqual(new[] { 1, 1, 1, 1, 1 }, Stress(state));
        }

        [Test]
        public void DayOff_LowersStress_WorkDoesNot()
        {
            GameState state = DayState();
            state.Residents[0].Stress = 2;
            state.Residents[1].Stress = 2;
            TestHelpers.Assign(state, 0, AssignmentPlan.RestId);
            TestHelpers.Assign(state, 1, "well");

            PhaseSystem.NextPhase(state);

            Assert.AreEqual(1, state.Residents[0].Stress);
            Assert.AreEqual(2, state.Residents[1].Stress);
        }

        [Test]
        public void Campfire_LowersStressOfEveryoneAtHome()
        {
            GameState state = TestHelpers.MakeState(random: new FakeRandom());
            state.Phase = Phase.Day;
            state.SettlementEvents.Add(new SettlementEvent(state.Content.FindEvent("frost"), state.CurrentDay, 1));
            foreach (Resident resident in state.Residents)
                resident.Stress = 1;
            state.Residents[4].Stress = 0;
            TestHelpers.Assign(state, 0, "campfire");

            PhaseSystem.NextPhase(state);

            CollectionAssert.AreEqual(new[] { 0, 0, 0, 0, 0 }, Stress(state));
        }

        // Suma przyczyn, dopiero potem granice skali: głodny na dniu wolnym zostaje przy swoim także na końcach skali.
        [TestCase(0, 0)]
        [TestCase(1, 1)]
        [TestCase(3, 3)]
        public void ShortageOnDayOff_CancelsOut(int before, int expected)
        {
            GameState state = DayState(food: 0);
            state.Residents[0].Stress = before;
            TestHelpers.Assign(state, 0, AssignmentPlan.RestId);

            PhaseSystem.NextPhase(state);

            Assert.AreEqual(expected, state.Residents[0].Stress);
        }

        [Test]
        public void CompanionDeath_StressesEverySurvivor_UpToMax()
        {
            GameState state = DayState();
            state.Residents[1].Stress = 2;

            MortalitySystem.Kill(state, state.Residents[0], "test");

            CollectionAssert.AreEqual(new[] { 3, 2, 2, 2 }, Stress(state));
        }

        [TestCase(ThreatLevel.High, 1)]
        [TestCase(ThreatLevel.Medium, 0)]
        public void NightInLabyrinth_StressesOnlyInDangerousSector(ThreatLevel threat, int expected)
        {
            GameState state = DayState(labyrinth: TestHelpers.OpenLabyrinth(threat: threat));
            SendOvernight(state, threat);

            ExpeditionSystem.Evening(state);

            CollectionAssert.AreEqual(new[] { expected, expected, 0, 0, 0 }, Stress(state));
        }

        [Test]
        public void ExpeditionWithoutSupplies_StressesMembers()
        {
            GameState state = DayState(labyrinth: TestHelpers.OpenLabyrinth());
            SendOvernight(state, ThreatLevel.Low, food: 4); // starczy dla jednej osoby

            ExpeditionSystem.Evening(state);

            CollectionAssert.AreEqual(new[] { 0, 1, 0, 0, 0 }, Stress(state));
        }

        // ---------- Skutki ----------

        [TestCase(1, 0)]
        [TestCase(2, 1)]
        [TestCase(3, 1)]
        public void Stress_TakesPipFromEveryDie(int stress, int expected)
        {
            GameState state = DayState();
            state.Residents[0].Stress = stress;

            Assert.AreEqual(expected, StressRules.PipPenalty(state.Config, state.Residents[0]));
            Assert.AreEqual(TestHelpers.DefaultDieValue - expected, DiceRules.EffectiveValue(state, state.Residents[0], 0, "well"));
        }

        [Test]
        public void Stress_LowersProduction()
        {
            GameState state = DayState();
            TestHelpers.SetDice(state, 3);
            TestHelpers.Assign(state, 0, "well");
            int calm = ProductionRules.Produced(state, ResourceType.Water);

            state.Residents[0].Stress = 2;

            Assert.Less(ProductionRules.Produced(state, ResourceType.Water), calm);
        }

        [Test]
        public void Fear_AtMaxStress_BlocksExpeditionButNotWork()
        {
            GameState state = DayState();
            int tomorrow = state.CurrentDay + 1;
            state.Residents[0].Stress = 2;
            Assert.IsTrue(ExpeditionRules.CanJoin(state, 0, tomorrow, tomorrow));

            state.Residents[0].Stress = 3;

            Assert.IsFalse(ExpeditionRules.CanJoin(state, 0, tomorrow, tomorrow));
            Assert.IsTrue(AssignmentRules.CanAssignAny(state, 0, "well"));
        }

        // ---------- Konflikt ----------

        [Test]
        public void Conflict_TwoTenseResidentsAtHome_CannotShareAPosition()
        {
            GameState state = DayState();
            state.Phase = Phase.Evening;
            state.Residents[1].Stress = 2;
            state.Residents[2].Stress = 2;
            state.Residents[3].Stress = 3;

            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);
            TestHelpers.SetDice(state, TestHelpers.DefaultDieValue);

            // Najbardziej zestresowani: 3, potem 1 (niższy numer przy remisie).
            Assert.AreEqual("1", StatusRules.Find(state.Residents[3], StatusIds.Conflict).TargetId);
            Assert.AreEqual("3", StatusRules.Find(state.Residents[1], StatusIds.Conflict).TargetId);
            Assert.IsFalse(StatusRules.Has(state.Residents[2], StatusIds.Conflict), "jeden Konflikt naraz");

            TestHelpers.Assign(state, 3, "farm");
            Assert.AreEqual(AssignBlockReason.ConflictWithPartner, AssignmentRules.BlockReasonAny(state, 1, "farm"));
            Assert.AreEqual(AssignBlockReason.None, AssignmentRules.BlockReasonAny(state, 1, "well"));
            Assert.AreEqual(AssignBlockReason.None, AssignmentRules.BlockReasonAny(state, 1, AssignmentPlan.RestId));
            Assert.AreEqual(AssignBlockReason.None, AssignmentRules.BlockReasonAny(state, 2, "farm"));
        }

        [Test]
        public void Conflict_NeedsTwoTenseResidents_AndNoneOngoing()
        {
            GameState state = DayState();
            state.Residents[0].Stress = 3;
            state.Residents[1].Stress = 1;
            Assert.IsNull(ConflictRules.PairOn(state, state.CurrentDay));

            state.Residents[1].Stress = 2;
            state.Residents[2].Stress = 2;
            state.Residents[3].Stress = 2;
            Assert.IsNotNull(ConflictRules.PairOn(state, state.CurrentDay));

            ConflictSystem.Morning(state);
            Assert.IsNull(ConflictRules.PairOn(state, state.CurrentDay), "dwie wolne osoby czekaja, az spor minie");
        }

        [Test]
        public void Conflict_IgnoresResidentsOnExpedition()
        {
            GameState state = DayState(labyrinth: TestHelpers.OpenLabyrinth());
            state.Residents[0].Stress = 2;
            state.Residents[4].Stress = 2;
            Expedition expedition = SendOvernight(state, ThreatLevel.Low);

            Assert.IsNull(ConflictRules.PairOn(state, expedition.DepartureDay));
            Assert.IsNotNull(ConflictRules.PairOn(state, expedition.ReturnDay + 1));
        }

        // ---------- Przewidywanie, raport, zapis ----------

        // Podpowiedź na ekranie i wieczór liczą to samo, a zmiana trafia do raportu z powodami.
        [Test]
        public void EveningForecast_MatchesRealEvening_AndIsReported()
        {
            GameState state = DayState(food: 10);
            for (int i = 0; i < state.Residents.Count; i++)
                state.Residents[i].Stress = i % 4;
            TestHelpers.Assign(state, 0, AssignmentPlan.RestId);
            TestHelpers.Assign(state, 3, AssignmentPlan.RestId);
            EveningReport report = EveningPhaseSystem.CalculateReport(state);
            Dictionary<int, int> expected = state.Residents.ToDictionary(r => r.Id,
                r => StressRules.After(state.Config, r.Stress, StressRules.Evening(state, r, report)));
            Dictionary<int, int> before = state.Residents.ToDictionary(r => r.Id, r => r.Stress);

            PhaseSystem.NextPhase(state);

            foreach (Resident resident in state.Residents)
            {
                Assert.AreEqual(expected[resident.Id], resident.Stress, resident.Name);
                Assert.AreEqual(before[resident.Id] != resident.Stress,
                    state.RecentStressChanges.Any(c => c.ResidentId == resident.Id && c.Before == before[resident.Id] && c.After == resident.Stress),
                    resident.Name);
            }
            CollectionAssert.IsNotEmpty(state.RecentStressChanges);
        }

        [Test]
        public void RecentStressChanges_ClearedNextEvening()
        {
            GameState state = DayState();
            StressSystem.Apply(state, state.Residents[0], StressReason.Panic, 1);
            Assert.AreEqual(1, state.RecentStressChanges.Count);

            PhaseSystem.NextPhase(state);

            Assert.AreEqual(0, state.RecentStressChanges.Count);
        }

        [Test]
        public void Save_KeepsStressAndItsChanges()
        {
            GameState state = TestHelpers.MakeState(random: new SeededRandom(5));
            StressSystem.Apply(state, state.Residents[2], StressReason.CompanionDeath, 2);

            GameState loaded = SaveMapper.ToState(SaveMapper.ToData(state), GameContent.CreatePrototype());

            Assert.AreEqual(2, loaded.Residents[2].Stress);
            StressChange change = loaded.RecentStressChanges.Single();
            Assert.AreEqual((2, 0, 2), (change.ResidentId, change.Before, change.After));
            CollectionAssert.AreEqual(new[] { StressReason.CompanionDeath }, change.Reasons);
        }

        // ---------- Wygląd ----------

        // Czerwień tylko dla zagrożenia (Strach), żółty od progu gorszych kości.
        [Test]
        public void StressText_ColorFollowsThresholds()
        {
            GameConfig config = DayState().Config;

            StringAssert.Contains(UiColors.MutedHex, UiText.Stress(config, 1));
            StringAssert.Contains(UiColors.WarningHex, UiText.Stress(config, 2));
            StringAssert.Contains(UiColors.DangerHex, UiText.Stress(config, 3));
        }
    }
}
