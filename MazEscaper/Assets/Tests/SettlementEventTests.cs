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

        // Wczoraj Szczury: dziś żadne natychmiastowe negatywne nie może się zacząć (Zatrucie ma spełniony warunek, a i tak odpada).
        // Pogoda wylosowana dziś zacznie się dopiero jutro, więc jest dozwolona; pozytywne też.
        [Test]
        public void Candidates_NoTwoNegativesDayAfterDay()
        {
            var state = DayState(new FakeRandom(), food: 400);
            SettlementEventSystem.Schedule(state, Event(state, "rats"));
            state.Config.PoisoningSpoiledFoodThreshold = 5;
            NextDay(state); // Szczury
            NextDay(state); // wieczorem zepsuło się co najmniej 5 żywności: warunek Zatrucia spełniony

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
            NextDay(state);
            CollectionAssert.DoesNotContain(SettlementEventRules.Candidates(state).Select(e => e.Id).ToList(), "frost", "Szczury trwaja dzisiaj");
        }

        [Test]
        public void Rats_OnlyWithLargeFoodStock_AnnouncedForTomorrow()
        {
            var low = DayState(new FakeRandom(), food: 299);
            CollectionAssert.DoesNotContain(SettlementEventRules.Candidates(low).Select(e => e.Id).ToList(), "rats");

            var full = DayState(new FakeRandom(), food: 300);
            CollectionAssert.Contains(SettlementEventRules.Candidates(full).Select(e => e.Id).ToList(), "rats");
            CollectionAssert.Contains(SettlementEventRules.Risks(full).Select(e => e.Id).ToList(), "rats");

            SettlementEvent rats = SettlementEventSystem.Schedule(full, Event(full, "rats"));

            Assert.AreEqual(full.CurrentDay + 1, rats.StartDay);
            Assert.AreEqual(300, full.Storehouse.Food.CurrentAmount, "strata dopiero wieczorem");
        }

        // 5 osób zjada 20, z 280 przepada 20% (56) albo 10% (28), a psuje się 5% reszty.
        [TestCase(false, 56, 213)]
        [TestCase(true, 28, 240)]
        public void Rats_EveningLoss_HalvedByCatching(bool catching, int lost, int left)
        {
            var state = DayState(new FakeRandom { ChanceResult = false }, food: 300);
            state.SettlementEvents.Add(new SettlementEvent(Event(state, "rats"), state.CurrentDay, 1));
            if (catching)
                TestHelpers.Assign(state, 0, "catch_rats");
            int forecast = ResourceForecastSystem.ForecastFood(state).TomorrowAmount;

            PhaseSystem.NextPhase(state); // wieczór

            Assert.AreEqual(lost, state.EveningReport.EventLostFood);
            Assert.AreEqual(left, state.Storehouse.Food.CurrentAmount);
            Assert.AreEqual(left, forecast, "prognoza liczy tak samo");
        }

        // Spichlerz: szczury niczego nie zabierają, nie ma na co odpowiadać, a psuje się o połowę mniej.
        [Test]
        public void Granary_ProtectsFromRatsAndSlowsSpoilage()
        {
            var state = DayState(new FakeRandom { ChanceResult = false }, food: 300);
            state.SettlementUpgrades.Add("granary");
            state.SettlementEvents.Add(new SettlementEvent(Event(state, "rats"), state.CurrentDay, 1));

            Assert.IsFalse(ActionRules.IsAvailable(state, state.Content.FindAction("catch_rats")));
            CollectionAssert.IsEmpty(SettlementEventRules.Risks(state));
            PhaseSystem.NextPhase(state);

            Assert.AreEqual((0, 7), (state.EveningReport.EventLostFood, state.EveningReport.SpoiledFood));
        }

        [Test]
        public void Poisoning_AfterBigSpoilage_GivesSicknessToTwoInTheEvening()
        {
            var state = DayState(new FakeRandom { ChanceResult = false }, food: 400);
            Assert.IsFalse(SettlementEventRules.IsConditionMet(state, Event(state, "poisoning")));
            NextDay(state); // 400 - 20 zjedzone, 5% z 380 = 19 zepsute

            Assert.IsTrue(SettlementEventRules.IsConditionMet(state, Event(state, "poisoning")));
            SettlementEventSystem.Schedule(state, Event(state, "poisoning"));
            Assert.AreEqual(0, state.Residents.Count(r => StatusRules.Has(r, "sickness")), "w dzien mozna jeszcze odpowiedziec");
            PhaseSystem.NextPhase(state);

            Assert.AreEqual(2, state.Residents.Count(r => StatusRules.Has(r, "sickness")));
        }

        [Test]
        public void Poisoning_Boiling_OnlyOneSick_CostsWood()
        {
            var state = DayState(new FakeRandom { ChanceResult = false });
            Assert.AreEqual(AssignBlockReason.ActionUnavailable, AssignmentRules.BlockReasonAny(state, 0, "boil"));
            state.SettlementEvents.Add(new SettlementEvent(Event(state, "poisoning"), state.CurrentDay, 1));
            TestHelpers.Assign(state, 0, "boil");

            PhaseSystem.NextPhase(state);

            Assert.AreEqual(1, state.Residents.Count(r => StatusRules.Has(r, "sickness")));
            Assert.AreEqual(37, state.Storehouse.Wood.CurrentAmount);
        }

        // ---------- Modyfikatory ----------

        [Test]
        public void Drought_HalvesWaterProduction_AndRaisesWaterNeed()
        {
            var state = DayState(new FakeRandom());
            TestHelpers.Assign(state, 0, "well");
            int normalNeed = ConsumptionRules.NeededWater(state);

            state.SettlementEvents.Add(new SettlementEvent(Event(state, "drought"), state.CurrentDay, 2));

            StationYield well = ProductionRules.Station(state, "well");
            Assert.AreEqual((4, -4, 4), (well.Pips, well.EventBonus, well.Total));
            Assert.AreEqual(normalNeed * 3 / 2, ConsumptionRules.NeededWater(state));
        }

        // Racjonowanie: tego dnia zużycie nie rośnie, produkcja dalej jest mniejsza; kość co najmniej 4.
        [Test]
        public void Drought_Rationing_KeepsNormalWaterNeed()
        {
            var state = DayState(new FakeRandom());
            int normalNeed = ConsumptionRules.NeededWater(state);
            state.SettlementEvents.Add(new SettlementEvent(Event(state, "drought"), state.CurrentDay, 2));
            state.Dice.Set(1, new[] { 3 });
            Assert.AreEqual(AssignBlockReason.DieTooLow, AssignmentRules.BlockReasonAny(state, 1, "ration_water"));
            TestHelpers.Assign(state, 0, "ration_water");

            Assert.AreEqual(normalNeed, ConsumptionRules.NeededWater(state));
            Assert.AreEqual(-50, SettlementEventRules.ProductionPercent(state, ResourceType.Water));
        }

        [Test]
        public void Drought_Cistern_HalvesProductionPenalty()
        {
            var state = DayState(new FakeRandom());
            state.SettlementUpgrades.Add("cistern");
            state.SettlementEvents.Add(new SettlementEvent(Event(state, "drought"), state.CurrentDay, 2));

            Assert.AreEqual(-25, SettlementEventRules.ProductionPercent(state, ResourceType.Water));
        }

        [Test]
        public void Harvest_AddsQuarterToFood()
        {
            var state = DayState(new FakeRandom());
            TestHelpers.Assign(state, 0, "farm");
            SettlementEventSystem.Schedule(state, Event(state, "harvest"));

            Assert.AreEqual((4, 2, 10), (ProductionRules.Station(state, "farm").Pips, ProductionRules.Station(state, "farm").EventBonus,
                ProductionRules.Produced(state, ResourceType.Food)));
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
        public void Frost_WithoutCampfire_SicknessAtNight()
        {
            var state = DayState(new FakeRandom { ChanceResult = true });
            state.SettlementEvents.Add(new SettlementEvent(Event(state, "frost"), state.CurrentDay, 1));

            PhaseSystem.NextPhase(state); // wieczór

            Assert.IsTrue(state.Residents.All(r => StatusRules.Has(r, "sickness")));
        }

        [Test]
        public void Frost_WithStove_NoSickness()
        {
            var state = DayState(new FakeRandom { ChanceResult = true });
            state.SettlementUpgrades.Add("stove");
            state.SettlementEvents.Add(new SettlementEvent(Event(state, "frost"), state.CurrentDay, 1));

            PhaseSystem.NextPhase(state);

            Assert.IsFalse(state.Residents.Any(r => StatusRules.Has(r, "sickness")));
        }

        // Od LateEventsFromDay Mroźna noc ma dwa razy większą wagę.
        [Test]
        public void Frost_TwiceAsLikelyLate()
        {
            var content = GameContent.CreatePrototype();
            var candidates = new[] { content.FindEvent("frost"), content.FindEvent("harvest") };

            Assert.AreEqual(4, SettlementEventRules.TotalWeight(candidates));
            Assert.AreEqual(7, SettlementEventRules.TotalWeight(candidates, late: true));
            Assert.AreEqual("frost", SettlementEventRules.PickWeighted(candidates, 5, late: true).Id);

            var state = DayState(new FakeRandom());
            state.CurrentDay = state.Config.LateEventsFromDay - 1;
            Assert.IsFalse(SettlementEventRules.IsLate(state));
            state.CurrentDay++;
            Assert.IsTrue(SettlementEventRules.IsLate(state));
        }

        [Test]
        public void Frost_WithCampfire_NoSickness_AndWoodPaid()
        {
            var state = DayState(new FakeRandom { ChanceResult = true });
            state.SettlementEvents.Add(new SettlementEvent(Event(state, "frost"), state.CurrentDay, 1));
            TestHelpers.Assign(state, 0, "campfire");

            PhaseSystem.NextPhase(state); // wieczór

            Assert.IsFalse(state.Residents.Any(r => StatusRules.Has(r, "sickness")));
            Assert.AreEqual(36, state.Storehouse.Wood.CurrentAmount);
        }

        [Test]
        public void Campfire_OnePerSettlement_NeedsWood()
        {
            var state = DayState(new FakeRandom());
            Assert.AreEqual(AssignBlockReason.None, AssignmentRules.BlockReasonAny(state, 0, "campfire"));

            TestHelpers.Assign(state, 0, "campfire");
            Assert.AreEqual(AssignBlockReason.PositionFull, AssignmentRules.BlockReasonAny(state, 1, "campfire"));

            TestHelpers.Unassign(state, 0, "campfire");
            state.Storehouse.Wood.RemoveResource(state.Storehouse.Wood.CurrentAmount - 3);
            Assert.AreEqual(AssignBlockReason.NotEnoughResources, AssignmentRules.BlockReasonAny(state, 0, "campfire"));
        }

        [Test]
        public void TargetsToday_TalkColumnOnlyWhenSomeoneIsStressed()
        {
            var state = DayState(new FakeRandom());
            CollectionAssert.AreEqual(new[] { "farm", "well", "lumber", "quarry", "campfire", AssignmentPlan.RestId }, AssignmentRules.TargetsToday(state));

            state.Residents[2].Stress = 10;

            CollectionAssert.AreEqual(new[] { "farm", "well", "lumber", "quarry", "campfire", "talk", AssignmentPlan.RestId }, AssignmentRules.TargetsToday(state));
        }

        // Choroba (Przeziębienie z GDD wchłonięte): 3 dni, dzień z odpoczynkiem skraca o 1.
        [Test]
        public void Sickness_RestShortensByOneDay()
        {
            var state = DayState(new FakeRandom());
            var resident = state.Residents[0];
            StatusSystem.Grant(state, resident, state.Content.FindStatus("sickness"), false);
            TestHelpers.Assign(state, 0, AssignmentPlan.RestId);

            PhaseSystem.NextPhase(state); // wieczór: 3 -> 2 (czas) -> 1 (odpoczynek)

            Assert.AreEqual(1, resident.Statuses.First(s => s.Definition.Id == "sickness").DaysLeft);
        }

        [Test]
        public void Sickness_WithoutRestOrCare_LastsThreeEvenings()
        {
            var state = DayState(new FakeRandom());
            StatusSystem.Grant(state, state.Residents[0], state.Content.FindStatus("sickness"), false);

            NextDay(state);
            NextDay(state);
            Assert.IsTrue(Has(state, 0, "sickness"));
            NextDay(state);
            Assert.IsFalse(Has(state, 0, "sickness"));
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
