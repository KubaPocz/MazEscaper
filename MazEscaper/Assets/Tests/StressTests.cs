using System.Collections.Generic;
using System.Linq;
using Core;
using NUnit.Framework;
using UI;

namespace Tests
{
    // Stres osadnika w procentach: źródła, ulga, skutki progów i Konflikt. Nic tu nie losuje.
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

            CollectionAssert.AreEqual(new[] { 20, 20, 20, 20, 20 }, Stress(state));
        }

        [Test]
        public void QuietNight_LowersALittle_DayOffMuchMore()
        {
            GameState state = DayState();
            state.Residents[0].Stress = 60;
            state.Residents[1].Stress = 60;
            TestHelpers.Assign(state, 0, AssignmentPlan.RestId);
            TestHelpers.Assign(state, 1, "well");

            PhaseSystem.NextPhase(state);

            Assert.AreEqual(60 - 5 - 30, state.Residents[0].Stress);
            Assert.AreEqual(60 - 5, state.Residents[1].Stress);
        }

        // Ognisko jest zawsze dostępne (nie tylko w Mroźną noc).
        [Test]
        public void Campfire_LowersStressOfEveryoneAtHome()
        {
            GameState state = TestHelpers.MakeState(random: new FakeRandom());
            state.Phase = Phase.Day;
            foreach (Resident resident in state.Residents)
                resident.Stress = 50;
            state.Residents[4].Stress = 0;
            TestHelpers.Assign(state, 0, "campfire");

            PhaseSystem.NextPhase(state);

            CollectionAssert.AreEqual(new[] { 30, 30, 30, 30, 0 }, Stress(state));
        }

        [Test]
        public void Talk_CalmsMostStressedOtherPerson_NeedsDieFourPlus()
        {
            GameState state = TestHelpers.MakeState(random: new FakeRandom());
            state.Phase = Phase.Day;
            Assert.IsFalse(AssignmentRules.CanAssignAny(state, 0, "talk"), "nikt nie ma stresu");
            state.Residents[0].Stress = 70;
            Assert.IsFalse(AssignmentRules.CanAssignAny(state, 0, "talk"), "nie ze soba");
            state.Residents[2].Stress = 40;
            state.Residents[3].Stress = 60;

            state.Dice.Set(0, new[] { 3 });
            Assert.IsFalse(AssignmentRules.CanAssignAny(state, 0, "talk"), "za niska kosc");
            TestHelpers.SetTrait(state, 0, "caretaker");
            Assert.IsTrue(AssignmentRules.CanAssignAny(state, 0, "talk"), "Opiekun: 3 + 1");
            TestHelpers.Assign(state, 0, "talk");
            PhaseSystem.NextPhase(state);

            CollectionAssert.AreEqual(new[] { 0, 0, 35, 35, 0 }, Stress(state));
        }

        // Suma przyczyn, dopiero potem granice skali: głodny na dniu wolnym (+20 -30) także przy pełnym stresie.
        [TestCase(0, 0)]
        [TestCase(50, 40)]
        [TestCase(100, 90)]
        public void ShortageOnDayOff_SumsBeforeClamping(int before, int expected)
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
            state.Residents[1].Stress = 70;

            MortalitySystem.Kill(state, state.Residents[0], "test");

            CollectionAssert.AreEqual(new[] { 100, 40, 40, 40 }, Stress(state));
        }

        [TestCase(ThreatLevel.High, 15 + 20)]
        [TestCase(ThreatLevel.Medium, 15 + 10)]
        public void NightInLabyrinth_AddsToTheDay_MoreInDangerousSector(ThreatLevel threat, int expected)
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

            CollectionAssert.AreEqual(new[] { 25, 45, 0, 0, 0 }, Stress(state));
        }

        // Większa ekipa: każdemu lżej.
        [TestCase(2, 15)]
        [TestCase(3, 10)]
        [TestCase(4, 5)]
        public void LabyrinthDay_LessStressInLargerCrew(int crew, int expected)
        {
            Assert.AreEqual(expected, StressRules.LabyrinthDay(TestHelpers.MakeState().Config, crew));
        }

        // ---------- Skutki ----------

        [TestCase(49, 0)]
        [TestCase(50, 1)]
        [TestCase(100, 1)]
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

            state.Residents[0].Stress = 50;

            Assert.Less(ProductionRules.Produced(state, ResourceType.Water), calm);
        }

        [Test]
        public void Fear_FromThreshold_BlocksExpeditionButNotWork()
        {
            GameState state = DayState();
            int tomorrow = state.CurrentDay + 1;
            state.Residents[0].Stress = 79;
            Assert.IsTrue(ExpeditionRules.CanJoin(state, 0, tomorrow, tomorrow));

            state.Residents[0].Stress = 80;

            Assert.IsFalse(ExpeditionRules.CanJoin(state, 0, tomorrow, tomorrow));
            Assert.IsTrue(AssignmentRules.CanAssignAny(state, 0, "well"));
        }

        // ---------- Konflikt ----------

        [Test]
        public void Conflict_TwoTenseResidentsAtHome_CannotShareAPosition()
        {
            GameState state = DayState();
            state.Phase = Phase.Evening;
            state.Residents[1].Stress = 70;
            state.Residents[2].Stress = 70;
            state.Residents[3].Stress = 90;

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
            state.Residents[0].Stress = 90;
            state.Residents[1].Stress = 50;
            Assert.IsNull(ConflictRules.PairOn(state, state.CurrentDay));

            state.Residents[1].Stress = 70;
            state.Residents[2].Stress = 70;
            state.Residents[3].Stress = 70;
            Assert.IsNotNull(ConflictRules.PairOn(state, state.CurrentDay));

            ConflictSystem.Morning(state);
            Assert.IsNull(ConflictRules.PairOn(state, state.CurrentDay), "dwie wolne osoby czekaja, az spor minie");
        }

        [Test]
        public void Conflict_IgnoresResidentsOnExpedition()
        {
            GameState state = DayState(labyrinth: TestHelpers.OpenLabyrinth());
            state.Residents[0].Stress = 70;
            state.Residents[4].Stress = 70;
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
                state.Residents[i].Stress = i % 4 * 30;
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
            StressSystem.Apply(state, state.Residents[0], StressReason.LabyrinthEvent, 20);
            Assert.AreEqual(1, state.RecentStressChanges.Count);

            state.Residents[0].Stress = 0;

            PhaseSystem.NextPhase(state);

            Assert.AreEqual(0, state.RecentStressChanges.Count, "spokojna noc nie zmienia zera");
        }

        [Test]
        public void Save_KeepsStressAndItsChanges()
        {
            GameState state = TestHelpers.MakeState(random: new SeededRandom(5));
            StressSystem.Apply(state, state.Residents[2], StressReason.CompanionDeath, 40);

            GameState loaded = SaveMapper.ToState(SaveMapper.ToData(state), GameContent.CreatePrototype());

            Assert.AreEqual(40, loaded.Residents[2].Stress);
            StressChange change = loaded.RecentStressChanges.Single();
            Assert.AreEqual((2, 0, 40), (change.ResidentId, change.Before, change.After));
            CollectionAssert.AreEqual(new[] { StressReason.CompanionDeath }, change.Reasons);
        }

        // ---------- Wygląd ----------

        // Czerwień tylko dla zagrożenia (Strach), żółty od progu gorszych kości.
        [Test]
        public void StressText_ColorFollowsThresholds()
        {
            GameConfig config = DayState().Config;

            StringAssert.Contains(UiColors.MutedHex, UiText.Stress(config, 49));
            StringAssert.Contains(UiColors.WarningHex, UiText.Stress(config, 50));
            StringAssert.Contains(UiColors.DangerHex, UiText.Stress(config, 80));
        }
    }
}
