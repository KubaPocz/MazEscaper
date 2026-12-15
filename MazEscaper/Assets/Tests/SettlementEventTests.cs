using System.Linq;
using NUnit.Framework;
using Core;

namespace Tests
{
    // Wydarzenia w osadzie (GDD 4.9): losowanie i zapowiedzi, warunki, skutki, Ognisko, modyfikatory i prognoza.
    public class SettlementEventTests
    {
        private static GameState MorningState(FakeRandom random, int food = 80, int water = 80)
        {
            return TestHelpers.MakeState(food: food, water: water, random: random);
        }

        private static GameState DayState(FakeRandom random, int food = 80, int water = 80)
        {
            var state = MorningState(random, food, water);
            PhaseSystem.NextPhase(state);
            return state;
        }

        private static SettlementEventDefinition Event(GameState state, string id) => state.Content.FindEvent(id);

        // Z Dnia do następnego Dnia (wieczór, poranek z rzutem na wydarzenie).
        private static void NextDay(GameState state)
        {
            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);
        }

        private static bool Has(GameState state, int residentId, string statusId)
        {
            return StatusRules.Has(state.Residents[residentId], statusId);
        }

        // ---------- Losowanie i zapowiedzi ----------

        [Test]
        public void Morning_RollMissed_NoEvent()
        {
            var state = DayState(new FakeRandom { ChanceResult = false });

            NextDay(state);

            Assert.AreEqual(0, state.SettlementEvents.Count);
        }

        [Test]
        public void Morning_RollHit_UsesDailyChance_AndStartsAnEvent()
        {
            var random = new FakeRandom { ChanceResult = false };
            var state = DayState(random);
            PhaseSystem.NextPhase(state); // wieczór (rzuty ryzyka tylko przy punktach na uprawie: brak)
            random.ChanceResult = true;
            random.ChanceRequests.Clear();

            PhaseSystem.NextPhase(state); // poranek

            Assert.AreEqual(state.Config.DailyEventChance, random.ChanceRequests[0], 0.0001f);
            Assert.AreEqual(1, state.SettlementEvents.Count);
        }

        [Test]
        public void Schedule_Announced_StartsTomorrow()
        {
            var state = DayState(new FakeRandom());

            SettlementEvent frost = SettlementEventSystem.Schedule(state, Event(state, "frost"));

            Assert.AreEqual(state.CurrentDay + 1, frost.StartDay);
            Assert.AreEqual(0, SettlementEventRules.ActiveToday(state).Count);
            Assert.AreEqual(1, SettlementEventRules.Announced(state).Count);

            NextDay(state);

            Assert.AreEqual("frost", SettlementEventRules.ActiveToday(state).Single().Definition.Id);
        }

        // Zapowiedziane zajmuje wydarzenie swojego dnia: tego ranka nie ma rzutu.
        [Test]
        public void Morning_AnnouncedForToday_NoRoll()
        {
            var random = new FakeRandom { ChanceResult = false };
            var state = DayState(random);
            SettlementEventSystem.Schedule(state, Event(state, "drought"));
            PhaseSystem.NextPhase(state); // wieczór
            random.ChanceRequests.Clear();

            PhaseSystem.NextPhase(state); // poranek

            CollectionAssert.IsEmpty(random.ChanceRequests);
        }

        [Test]
        public void Schedule_DurationRange_RolledUpFront()
        {
            var state = DayState(new FakeRandom { NextIntReturnsMax = true });

            SettlementEvent drought = SettlementEventSystem.Schedule(state, Event(state, "drought"));

            Assert.AreEqual(3, drought.DurationDays);
        }

        [TestCase(0, "frost")]
        [TestCase(2, "frost")]
        [TestCase(3, "drought")]
        [TestCase(5, "harvest")]
        public void PickWeighted_RollMapsToWeightRanges(int roll, string expected)
        {
            var content = GameContent.CreatePrototype();
            var candidates = new[] { content.FindEvent("frost"), content.FindEvent("drought"), content.FindEvent("harvest") };

            Assert.AreEqual(6, SettlementEventRules.TotalWeight(candidates));
            Assert.AreEqual(expected, SettlementEventRules.PickWeighted(candidates, roll).Id);
        }

        // ---------- Reguły losowania ----------

        // Wczoraj Szczury: dziś żadne negatywne nie może się zacząć (Zatrucie ma spełniony warunek, a i tak odpada).
        // Pogoda wylosowana dziś zacznie się dopiero jutro, więc jest dozwolona; pozytywne też.
        [Test]
        public void Candidates_NoTwoNegativesDayAfterDay()
        {
            var state = DayState(new FakeRandom(), food: 400);
            SettlementEventSystem.Schedule(state, Event(state, "rats"));
            NextDay(state); // wieczorem zepsuło się >= 15 żywności: warunek Zatrucia spełniony

            var ids = SettlementEventRules.Candidates(state).Select(e => e.Id).ToList();

            Assert.IsTrue(SettlementEventRules.IsConditionMet(state, Event(state, "poisoning")));
            CollectionAssert.DoesNotContain(ids, "poisoning");
            CollectionAssert.DoesNotContain(ids, "rats");
            CollectionAssert.Contains(ids, "frost");
            CollectionAssert.Contains(ids, "harvest");
        }

        // Zapowiadane negatywne zaczyna się jutro, więc dziś nie może trwać inne negatywne.
        [Test]
        public void Candidates_AnnouncedNegative_BlockedByNegativeToday()
        {
            var state = DayState(new FakeRandom(), food: 400);
            SettlementEventSystem.Schedule(state, Event(state, "rats"));

            CollectionAssert.DoesNotContain(SettlementEventRules.Candidates(state).Select(e => e.Id).ToList(), "frost");
        }

        [Test]
        public void Rats_OnlyWithNearlyFullFoodStorage_AndEatTwentyPercent()
        {
            var low = DayState(new FakeRandom(), food: 299);
            CollectionAssert.DoesNotContain(SettlementEventRules.Candidates(low).Select(e => e.Id).ToList(), "rats");

            var full = DayState(new FakeRandom(), food: 300); // 75% z 400
            CollectionAssert.Contains(SettlementEventRules.Candidates(full).Select(e => e.Id).ToList(), "rats");
            CollectionAssert.Contains(SettlementEventRules.Risks(full).Select(e => e.Id).ToList(), "rats");

            SettlementEventSystem.Schedule(full, Event(full, "rats"));

            Assert.AreEqual(240, full.Storehouse.Food.CurrentAmount);
        }

        [Test]
        public void Poisoning_AfterBigSpoilage_GivesSicknessToTwo()
        {
            var state = DayState(new FakeRandom(), food: 400);
            Assert.IsFalse(SettlementEventRules.IsConditionMet(state, Event(state, "poisoning")));
            NextDay(state); // 400 - 20 zjedzone, 5% z 380 = 19 zepsute

            Assert.IsTrue(SettlementEventRules.IsConditionMet(state, Event(state, "poisoning")));
            SettlementEventSystem.Schedule(state, Event(state, "poisoning"));

            Assert.AreEqual(2, state.Residents.Count(r => StatusRules.Has(r, "sickness")));
        }

        // ---------- Modyfikatory ----------

        [Test]
        public void Drought_HalvesWaterProduction_AndRaisesWaterNeed()
        {
            var state = DayState(new FakeRandom());
            new AssignPointCommand(0, "well").Execute(state);
            int normalNeed = ConsumptionRules.NeededWater(state);

            state.SettlementEvents.Add(new SettlementEvent(Event(state, "drought"), state.CurrentDay, 2));

            ProductionBreakdown breakdown = ProductionRules.Breakdown(state, 0, "well");
            Assert.AreEqual(8, breakdown.Base);
            Assert.AreEqual(-4, breakdown.EventBonus);
            Assert.AreEqual(4, breakdown.Total);
            Assert.AreEqual(normalNeed * 3 / 2, ConsumptionRules.NeededWater(state));
        }

        [Test]
        public void Harvest_AddsQuarterToFood()
        {
            var state = DayState(new FakeRandom());
            new AssignPointCommand(0, "farm").Execute(state);
            SettlementEventSystem.Schedule(state, Event(state, "harvest"));

            Assert.AreEqual(10, ProductionRules.Breakdown(state, 0, "farm").Total);
        }

        // Prognoza liczy kolejne dni z ich wydarzeniami: zapowiedziana Susza zmienia "starczy na", a nie "jutro".
        [Test]
        public void Forecast_IncludesAnnouncedDrought()
        {
            var state = DayState(new FakeRandom(), water: 100);
            ResourceForecast before = ResourceForecastSystem.ForecastWater(state);

            SettlementEventSystem.Schedule(state, Event(state, "drought"));
            ResourceForecast after = ResourceForecastSystem.ForecastWater(state);

            Assert.AreEqual(before.TomorrowAmount, after.TomorrowAmount);
            Assert.Less(after.DaysToEmpty.Value, before.DaysToEmpty.Value);
        }

        // ---------- Mroźna noc i Ognisko ----------

        [Test]
        public void Frost_WithoutCampfire_ColdsAtNight()
        {
            var state = DayState(new FakeRandom { ChanceResult = true });
            state.SettlementEvents.Add(new SettlementEvent(Event(state, "frost"), state.CurrentDay, 1));

            PhaseSystem.NextPhase(state); // wieczór

            Assert.IsTrue(state.Residents.All(r => StatusRules.Has(r, "cold")));
        }

        [Test]
        public void Frost_WithCampfire_NoColds_AndWoodPaid()
        {
            var state = DayState(new FakeRandom { ChanceResult = true });
            state.SettlementEvents.Add(new SettlementEvent(Event(state, "frost"), state.CurrentDay, 1));
            new AssignPointCommand(0, "campfire").Execute(state);

            PhaseSystem.NextPhase(state); // wieczór

            Assert.IsFalse(state.Residents.Any(r => StatusRules.Has(r, "cold")));
            Assert.AreEqual(36, state.Storehouse.Wood.CurrentAmount);
        }

        [Test]
        public void Campfire_OnlyDuringFrost_OnePerSettlement_NeedsWood()
        {
            var state = DayState(new FakeRandom());
            Assert.AreEqual(AssignBlockReason.ActionUnavailable, AssignmentRules.BlockReason(state, 0, "campfire"));

            state.SettlementEvents.Add(new SettlementEvent(Event(state, "frost"), state.CurrentDay, 1));
            Assert.AreEqual(AssignBlockReason.None, AssignmentRules.BlockReason(state, 0, "campfire"));

            new AssignPointCommand(0, "campfire").Execute(state);
            Assert.AreEqual(AssignBlockReason.PositionFull, AssignmentRules.BlockReason(state, 1, "campfire"));

            new RemovePointCommand(0, "campfire").Execute(state);
            state.Storehouse.Wood.RemoveResource(state.Storehouse.Wood.CurrentAmount - 3);
            Assert.AreEqual(AssignBlockReason.NotEnoughResources, AssignmentRules.BlockReason(state, 0, "campfire"));
        }

        [Test]
        public void TargetsToday_CampfireColumnOnlyDuringFrost()
        {
            var state = DayState(new FakeRandom());
            CollectionAssert.AreEqual(new[] { "farm", "well", AssignmentPlan.RestId }, AssignmentRules.TargetsToday(state));

            state.SettlementEvents.Add(new SettlementEvent(Event(state, "frost"), state.CurrentDay, 1));

            CollectionAssert.AreEqual(new[] { "farm", "well", "campfire", AssignmentPlan.RestId }, AssignmentRules.TargetsToday(state));
        }

        // Przeziębienie: 2 dni, każdy dzień z odpoczynkiem skraca o 1 (GDD 5.8).
        [Test]
        public void Cold_RestShortensByOneDay_AndForecastShowsIt()
        {
            var state = DayState(new FakeRandom());
            var resident = state.Residents[0];
            StatusSystem.Grant(state, resident, state.Content.FindStatus("cold"), false);
            new AssignPointCommand(0, AssignmentPlan.RestId).Execute(state);

            Assert.IsTrue(ActivityRules.ForecastTonight(state, resident).Any(f => f.Status.Id == "cold" && f.Removes));

            PhaseSystem.NextPhase(state); // wieczór: 2 -> 1 (czas) -> 0 (odpoczynek)

            Assert.IsFalse(StatusRules.Has(resident, "cold"));
        }

        [Test]
        public void Cold_WithoutRest_LastsTwoEvenings()
        {
            var state = DayState(new FakeRandom());
            StatusSystem.Grant(state, state.Residents[0], state.Content.FindStatus("cold"), false);

            NextDay(state);
            Assert.IsTrue(Has(state, 0, "cold"));
            NextDay(state);
            Assert.IsFalse(Has(state, 0, "cold"));
        }

        // ---------- Treść ----------

        [Test]
        public void GameContent_UnknownEventReferences_Throw()
        {
            var p = GameContent.CreatePrototype();
            var badEvent = new SettlementEventDefinition("x", "X", true, EventTiming.Immediate, 1, counterActionId: "nope");
            var badAction = new ActionDefinition("y", "Y", 1, availableDuringEventId: "nope");
            var clash = new ActionDefinition("farm", "Z", 1);

            Assert.Throws<System.ArgumentException>(() => new GameContent(p.Traits, p.Positions, p.ResidentNames, p.Statuses, null, new[] { badEvent }));
            Assert.Throws<System.ArgumentException>(() => new GameContent(p.Traits, p.Positions, p.ResidentNames, p.Statuses, new[] { badAction }));
            Assert.Throws<System.ArgumentException>(() => new GameContent(p.Traits, p.Positions, p.ResidentNames, p.Statuses, new[] { clash }));
        }

        [Test]
        public void SettlementEvent_DaysLeft()
        {
            var e = new SettlementEvent(GameContent.CreatePrototype().FindEvent("drought"), 5, 3);

            Assert.IsFalse(e.IsActiveOn(4));
            Assert.IsTrue(e.IsActiveOn(7));
            Assert.AreEqual(3, e.DaysLeftOn(5));
            Assert.AreEqual(1, e.DaysLeftOn(7));
            Assert.AreEqual(0, e.DaysLeftOn(8));
        }
    }
}
