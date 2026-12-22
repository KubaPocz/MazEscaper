using System.Collections.Generic;
using Core;
using NUnit.Framework;

namespace Tests
{
    // Zdarzenia w trakcie wyprawy (GDD 7). Labirynt otwarty: baza C3, sąsiad na północ C2.
    // FakeRandom: NextInt daje minimum (1 zdarzenie, pierwszy kandydat, pierwszy członek ekipy, kości po 1 oczku),
    // NextIntReturnsMax daje 3 zdarzenia i ostatniego kandydata. Kości ekipy test ustawia wprost (SetPool).
    public class ExpeditionEventTests
    {
        private static readonly GridPosition North = new GridPosition(2, 1);

        private static GameState EveningState(FakeRandom random = null, ThreatLevel threat = ThreatLevel.Low,
            TraitDefinition trait = null, params string[] events)
        {
            GameState state = TestHelpers.MakeState(random: random ?? new FakeRandom(), trait: trait,
                content: TestHelpers.WoundContent(events), labyrinth: TestHelpers.OpenLabyrinth(threat: threat));
            state.Phase = Phase.Evening;
            return state;
        }

        // Wysyła wyprawę wieczorem i przechodzi do porannego wymarszu (faza Poranek dnia 2).
        private static Expedition SendAndDepart(GameState state, MissionType mission, params int[] members)
        {
            if (mission == MissionType.Gathering)
                state.Labyrinth.Get(North).State = SectorState.Mapped;
            var command = new PlanExpeditionCommand(new ExpeditionPlan(mission, North, members));
            command.Execute(state);
            PhaseSystem.NextPhase(state);
            return command.Expedition;
        }

        private static void Choose(GameState state, Expedition expedition, string optionId, params int[] dice)
        {
            new ResolveExpeditionEventCommand(expedition.Id, optionId, dice).Execute(state);
        }

        private static ExpeditionOptionDefinition Option(Expedition expedition, string id)
        {
            return expedition.PendingEvent.Definition.FindOption(id);
        }

        // ---------- losowanie ----------

        [Test]
        public void Departure_OneEventAtMinimum_MatchingMission()
        {
            GameState state = EveningState();
            Expedition mapping = SendAndDepart(state, MissionType.Mapping, 0, 1);

            Assert.AreEqual(1, mapping.Events.Count);
            Assert.AreEqual("fork", mapping.PendingEvent.Definition.Id, "rozwidlenie tylko przy mapowaniu");
            Assert.AreEqual(2, mapping.PendingEvent.Day);
        }

        [Test]
        public void Departure_UpToThreeEvents_NoRepeats_LimitedByCandidates()
        {
            GameState state = EveningState(new FakeRandom { NextIntReturnsMax = true });
            Expedition gathering = SendAndDepart(state, MissionType.Gathering, 0, 1);

            Assert.AreEqual(2, gathering.Events.Count, "3 wylosowane, ale przy zbieraniu pasuja tylko pulapka i skrzynia");
            Assert.AreEqual("chest", gathering.Events[0].Definition.Id);
            Assert.AreEqual("trap", gathering.Events[1].Definition.Id);
        }

        [Test]
        public void ExtraDay_AddsNewEvent_AndNewPool()
        {
            GameState state = EveningState();
            Expedition expedition = SendAndDepart(state, MissionType.Mapping, 0, 1);
            Choose(state, expedition, "long");
            expedition.ReturnDay = 3;
            TestHelpers.SetPool(expedition, 6);
            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);

            PhaseSystem.NextPhase(state); // rano dnia 3

            Assert.AreEqual(2, expedition.Events.Count);
            Assert.AreEqual("trap", expedition.PendingEvent.Definition.Id, "bez powtorki rozwidlenia");
            Assert.AreEqual(4, expedition.Dice.Dice.Count, "po noclegu Zmeczenie: 2 kosci na osobe");
        }

        [Test]
        public void ExtraDay_AfterTurningBack_NoNewEvents()
        {
            GameState state = EveningState();
            Expedition expedition = SendAndDepart(state, MissionType.Mapping, 0, 1);
            Choose(state, expedition, "back");
            expedition.ReturnDay = 3;
            for (int i = 0; i < 3; i++)
                PhaseSystem.NextPhase(state);

            Assert.AreEqual(1, expedition.Events.Count);
        }

        [Test]
        public void Weight_ThreatMakesTrapsMoreLikely()
        {
            ExpeditionEventDefinition trap = Find("trap");

            Assert.AreEqual(2, ExpeditionEventRules.Weight(trap, ThreatLevel.Low));
            Assert.AreEqual(6, ExpeditionEventRules.Weight(trap, ThreatLevel.High));
        }

        // Zamiast ukrytego rzutu na zgubienie drogi: zdarzenie, w każdej misji, częstsze w groźnych sektorach.
        [Test]
        public void Lost_AnyMission_MoreLikelyWithThreat()
        {
            ExpeditionEventDefinition lost = Find("lost");

            Assert.AreEqual(ExpeditionEventCondition.Any, lost.Condition);
            Assert.Greater(ExpeditionEventRules.Weight(lost, ThreatLevel.High), ExpeditionEventRules.Weight(lost, ThreatLevel.Low));
        }

        [Test]
        public void PendingDecision_BlocksEndOfDay()
        {
            GameState state = EveningState();
            Expedition expedition = SendAndDepart(state, MissionType.Mapping, 0, 1);
            PhaseSystem.NextPhase(state); // Dzień

            Assert.AreEqual(PhaseBlockReason.ExpeditionDecisionPending, PhaseRules.BlockReason(state));
            Assert.Throws<System.InvalidOperationException>(() => new AdvancePhaseCommand().Execute(state));

            Choose(state, expedition, "long");

            Assert.AreEqual(PhaseBlockReason.None, PhaseRules.BlockReason(state));
        }

        // ---------- wybór ----------

        [Test]
        public void FreeOption_AppliesTimeCost_KeepsDice()
        {
            GameState state = EveningState();
            Expedition expedition = SendAndDepart(state, MissionType.Mapping, 0, 1);

            Choose(state, expedition, "long");

            Assert.AreEqual(5, expedition.TimeSpent, "3 + 2");
            Assert.IsTrue(expedition.Events[0].IsResolved);
            Assert.AreEqual(6, expedition.Dice.FreeCount);
        }

        [Test]
        public void DiceOption_SpendsDice_EffectIsCertain()
        {
            var random = new FakeRandom();
            GameState state = EveningState(random);
            Expedition expedition = SendAndDepart(state, MissionType.Mapping, 0, 1);
            TestHelpers.SetPool(expedition, 2, 5, 6);
            int chances = random.ChanceRequests.Count;

            Choose(state, expedition, "shortcut", 1);

            Assert.AreEqual(2, expedition.TimeSpent, "3 - 1");
            Assert.AreEqual(chances, random.ChanceRequests.Count, "zadnego rzutu na powodzenie");
            Assert.IsTrue(expedition.Dice.Dice[1].Spent);
            Assert.AreEqual(2, expedition.Dice.FreeCount);
        }

        [Test]
        public void DiceOption_TooWeakOrSpentOrRepeatedDice_Blocked()
        {
            GameState state = EveningState();
            Expedition expedition = SendAndDepart(state, MissionType.Mapping, 0, 1);
            TestHelpers.SetPool(expedition, 4, 5, 6);
            ExpeditionDiceSystem.Spend(expedition, new[] { 2 });

            Assert.AreEqual(ExpeditionChoiceBlockReason.DiceNotEnough,
                ExpeditionEventRules.BlockReason(state, expedition.Id, "shortcut", new[] { 0 }));
            Assert.AreEqual(ExpeditionChoiceBlockReason.DiceNotEnough,
                ExpeditionEventRules.BlockReason(state, expedition.Id, "shortcut"));
            Assert.AreEqual(ExpeditionChoiceBlockReason.InvalidDice,
                ExpeditionEventRules.BlockReason(state, expedition.Id, "shortcut", new[] { 2 }), "wydana");
            Assert.AreEqual(ExpeditionChoiceBlockReason.InvalidDice,
                ExpeditionEventRules.BlockReason(state, expedition.Id, "shortcut", new[] { 1, 1 }));
            Assert.AreEqual(ExpeditionChoiceBlockReason.DiceNotEnough,
                ExpeditionEventRules.BlockReason(state, expedition.Id, "long", new[] { 1 }), "opcja bez kosci nie bierze kosci");
            Assert.AreEqual(ExpeditionChoiceBlockReason.None,
                ExpeditionEventRules.BlockReason(state, expedition.Id, "shortcut", new[] { 1 }));
        }

        [Test]
        public void Trait_InTeam_LowersRequirement()
        {
            GameState plain = EveningState();
            Expedition without = SendAndDepart(plain, MissionType.Mapping, 0, 1);
            Assert.AreEqual(5, ExpeditionDiceRules.Requirement(plain, without, Option(without, "shortcut")).Value);

            GameState tracked = EveningState();
            TestHelpers.SetTrait(tracked, 1, "tracker");
            Expedition with = SendAndDepart(tracked, MissionType.Mapping, 0, 1);
            Assert.AreEqual(3, ExpeditionDiceRules.Requirement(tracked, with, Option(with, "shortcut")).Value);

            GameState atHome = EveningState();
            TestHelpers.SetTrait(atHome, 4, "tracker");
            Expedition other = SendAndDepart(atHome, MissionType.Mapping, 0, 1);
            Assert.AreEqual(5, ExpeditionDiceRules.Requirement(atHome, other, Option(other, "shortcut")).Value, "Tropiciel w osadzie nie pomaga");
        }

        [Test]
        public void MinCrew_OptionOnlyForThree()
        {
            GameState two = EveningState(events: "chest");
            Expedition small = SendAndDepart(two, MissionType.Gathering, 0, 1);
            Assert.AreEqual(ExpeditionChoiceBlockReason.CrewTooSmall, ExpeditionEventRules.BlockReason(two, small.Id, "together"));

            GameState three = EveningState(events: "chest");
            Expedition large = SendAndDepart(three, MissionType.Gathering, 0, 1, 2);
            Assert.AreEqual(ExpeditionChoiceBlockReason.None, ExpeditionEventRules.BlockReason(three, large.Id, "together"));
            Choose(three, large, "together");
            Assert.AreEqual(25, large.BonusLootPercent);
        }

        // ---------- rany ----------

        private static Expedition Wounded(GameState state)
        {
            Expedition expedition = SendAndDepart(state, MissionType.Mapping, 0, 1);
            Choose(state, expedition, "push");
            return expedition;
        }

        [Test]
        public void WoundingOption_WoundsMember_ThenWoundedDecision()
        {
            GameState state = EveningState(threat: ThreatLevel.High, events: "creature");
            Expedition expedition = Wounded(state);

            Resident victim = state.Residents[0];
            Assert.IsTrue(StatusRules.Has(victim, StatusIds.Wounded));
            Assert.AreEqual(victim.Id, expedition.Events[0].WoundedId);
            StringAssert.Contains(victim.Name, expedition.Events[0].Outcome);
            Assert.AreEqual("wounded", expedition.PendingEvent.Definition.Id);
            Assert.AreEqual(victim.Id, expedition.PendingEvent.SubjectId);
        }

        [Test]
        public void Wounded_Continue_WoundBecomesSevere()
        {
            GameState state = EveningState(threat: ThreatLevel.High, events: "creature");
            Expedition expedition = Wounded(state);

            Choose(state, expedition, "continue");

            Assert.IsFalse(StatusRules.Has(state.Residents[0], StatusIds.Wounded));
            Assert.IsTrue(StatusRules.Has(state.Residents[0], StatusIds.SevereWound));
            Assert.IsNull(expedition.PendingEvent);
        }

        [Test]
        public void Wounded_TurnBack_MissionAborted_NoMap()
        {
            GameState state = EveningState(threat: ThreatLevel.High, events: "creature");
            Expedition expedition = Wounded(state);
            Choose(state, expedition, "back");
            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);

            Assert.IsTrue(expedition.IsFinished);
            Assert.IsTrue(expedition.Result.TurnedBack);
            Assert.IsFalse(expedition.Result.Mapped);
            Assert.AreEqual(SectorState.Unknown, state.Labyrinth.Get(North).State);
        }

        [Test]
        public void Chest_BonusLootOnTopOfSector()
        {
            GameState state = EveningState(new FakeRandom { NextIntReturnsMax = true });
            Expedition expedition = SendAndDepart(state, MissionType.Gathering, 0, 1);
            Choose(state, expedition, "careful");
            Choose(state, expedition, "around");
            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);

            Assert.AreEqual(25, expedition.Result.LootFound, "2 x 10 + 25%");
            Assert.AreEqual(5, expedition.Result.LootBonus);
            Assert.AreEqual(20, state.Labyrinth.Get(North).LootRemaining, "dodatek nie zuzywa sektora");
            Assert.AreEqual(9, expedition.TimeSpent, "4 + 2 + 3");
        }

        // ---------- zapada noc ----------

        // 4 + 1 + 4 = 9 i dłuższa droga +2 = 11 > 10.
        private static Expedition LateExpedition(GameState state)
        {
            state.Config.TravelTimePerSector = 4;
            Expedition expedition = SendAndDepart(state, MissionType.Mapping, 0, 1);
            Choose(state, expedition, "long");
            return expedition;
        }

        [Test]
        public void Nightfall_OverBudget_CampReturnsNextDay()
        {
            GameState state = EveningState();
            Expedition expedition = LateExpedition(state);

            Assert.AreEqual("nightfall", expedition.PendingEvent.Definition.Id);
            Choose(state, expedition, "camp");

            Assert.AreEqual(3, expedition.ReturnDay);
            Assert.IsNull(expedition.PendingEvent, "nocleg starcza czasu: nie pyta drugi raz");
            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);
            Assert.IsTrue(StatusRules.Has(state.Residents[0], StatusIds.Fatigue));
            Assert.IsFalse(expedition.IsFinished);
        }

        [Test]
        public void Nightfall_DarkWithDice_ReturnsToday()
        {
            GameState state = EveningState();
            Expedition expedition = LateExpedition(state);
            TestHelpers.SetPool(expedition, 5, 5, 4);
            Choose(state, expedition, "dark", 0, 1, 2);
            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);

            Assert.IsTrue(expedition.IsFinished);
            Assert.AreEqual(0, expedition.Result.Nights);
            Assert.IsTrue(expedition.Result.Mapped);
        }

        [Test]
        public void Nightfall_Blind_WoundsWithoutWoundedDecision()
        {
            GameState state = EveningState();
            Expedition expedition = LateExpedition(state);

            Choose(state, expedition, "blind");

            Assert.IsTrue(StatusRules.Has(state.Residents[0], StatusIds.Wounded));
            Assert.IsNull(expedition.PendingEvent, "rana w drodze powrotnej: misja i tak skonczona");
            Assert.AreEqual(2, expedition.ReturnDay);
        }

        // ---------- komenda i treść ----------

        [Test]
        public void Command_BlockReasons()
        {
            GameState state = EveningState();
            Expedition expedition = SendAndDepart(state, MissionType.Mapping, 0, 1);

            Assert.AreEqual(ExpeditionChoiceBlockReason.UnknownExpedition, ExpeditionEventRules.BlockReason(state, 99, "long"));
            Assert.AreEqual(ExpeditionChoiceBlockReason.UnknownOption, ExpeditionEventRules.BlockReason(state, expedition.Id, "fly"));
            Assert.AreEqual(ExpeditionChoiceBlockReason.None, ExpeditionEventRules.BlockReason(state, expedition.Id, "long"));
            Choose(state, expedition, "long");
            Assert.AreEqual(ExpeditionChoiceBlockReason.NoPendingDecision, ExpeditionEventRules.BlockReason(state, expedition.Id, "long"));
            Assert.Throws<System.InvalidOperationException>(() => Choose(state, expedition, "long"));
        }

        [Test]
        public void Content_RejectsSecondSystemEventOfSameKind()
        {
            GameContent prototype = GameContent.CreatePrototype();
            var events = new List<ExpeditionEventDefinition>(prototype.ExpeditionEvents);
            events.Add(new ExpeditionEventDefinition("night2", "Noc", "", ExpeditionEventKind.Nightfall,
                new[] { new ExpeditionOptionDefinition("camp", "Nocowac", "", new ExpeditionEffect("")) }));

            Assert.Throws<System.ArgumentException>(() => new GameContent(prototype.Traits, prototype.Positions,
                prototype.ResidentNames, prototype.Statuses, prototype.Actions, prototype.Events, events));
        }

        // Pusta pula nie może zablokować gry: każde zdarzenie ma opcję bez kości dla każdej ekipy.
        [Test]
        public void Definition_RequiresFreeOption()
        {
            var effect = new ExpeditionEffect("");
            Assert.Throws<System.ArgumentException>(() => new ExpeditionEventDefinition("e", "E", "", ExpeditionEventKind.Random, new[]
            {
                new ExpeditionOptionDefinition("dice", "Kosci", "", effect, DiceRequirement.Single(4)),
                new ExpeditionOptionDefinition("crew", "Razem", "", effect, minCrew: 3)
            }));
        }

        private static ExpeditionEventDefinition Find(string id)
        {
            foreach (ExpeditionEventDefinition definition in GameContent.CreatePrototype().ExpeditionEvents)
            {
                if (definition.Id == id)
                    return definition;
            }
            Assert.Fail("Brak zdarzenia " + id);
            return null;
        }
    }
}
