using Core;
using NUnit.Framework;

namespace Tests
{
    // Zdarzenia w trakcie wyprawy (GDD 7). Labirynt otwarty: baza C3, sąsiad na północ C2.
    // FakeRandom: NextInt daje minimum (1 zdarzenie, pierwszy kandydat, pierwszy członek ekipy),
    // NextIntReturnsMax daje 3 zdarzenia i ostatniego kandydata; ChanceResult rozstrzyga rzuty (także wypadek).
    public class ExpeditionEventTests
    {
        private static readonly GridPosition North = new GridPosition(2, 1);

        private static GameState EveningState(FakeRandom random, ThreatLevel threat = ThreatLevel.Low, TraitDefinition trait = null)
        {
            GameState state = TestHelpers.MakeState(random: random, trait: trait, content: TestHelpers.WoundContent(),
                labyrinth: TestHelpers.OpenLabyrinth(threat: threat));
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

        private static void Choose(GameState state, Expedition expedition, string optionId)
        {
            new ResolveExpeditionEventCommand(expedition.Id, optionId).Execute(state);
        }

        // ---------- losowanie ----------

        [Test]
        public void Departure_OneEventAtMinimum_MatchingMission()
        {
            GameState state = EveningState(new FakeRandom());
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
        public void Weight_ThreatMakesTrapsMoreLikely()
        {
            ExpeditionEventDefinition trap = null;
            foreach (ExpeditionEventDefinition definition in GameContent.CreatePrototype().ExpeditionEvents)
            {
                if (definition.Id == "trap")
                    trap = definition;
            }

            Assert.AreEqual(2, ExpeditionEventRules.Weight(trap, ThreatLevel.Low));
            Assert.AreEqual(6, ExpeditionEventRules.Weight(trap, ThreatLevel.High));
        }

        [Test]
        public void PendingDecision_BlocksEndOfDay()
        {
            GameState state = EveningState(new FakeRandom());
            Expedition expedition = SendAndDepart(state, MissionType.Mapping, 0, 1);
            PhaseSystem.NextPhase(state); // Dzień

            Assert.AreEqual(PhaseBlockReason.ExpeditionDecisionPending, PhaseRules.BlockReason(state));
            Assert.Throws<System.InvalidOperationException>(() => new AdvancePhaseCommand().Execute(state));

            Choose(state, expedition, "long");

            Assert.AreEqual(PhaseBlockReason.None, PhaseRules.BlockReason(state));
        }

        // ---------- wybór ----------

        [Test]
        public void SureOption_AppliesTimeCostWithoutRoll()
        {
            var random = new FakeRandom();
            GameState state = EveningState(random);
            Expedition expedition = SendAndDepart(state, MissionType.Mapping, 0, 1);
            int rollsBefore = random.ChanceRequests.Count;

            Choose(state, expedition, "long");

            Assert.AreEqual(rollsBefore, random.ChanceRequests.Count, "opcja pewna bez rzutu");
            Assert.AreEqual(4, expedition.TimeSpent, "3 + 1");
            Assert.IsTrue(expedition.Events[0].IsResolved);
            Assert.IsTrue(expedition.Events[0].Succeeded);
        }

        [Test]
        public void ChanceOption_Success_SavesTime()
        {
            GameState state = EveningState(new FakeRandom { ChanceResult = true });
            Expedition expedition = SendAndDepart(state, MissionType.Mapping, 0, 1);
            int before = expedition.TimeSpent; // z wypadkiem (ChanceResult = true)

            Choose(state, expedition, "shortcut");

            Assert.AreEqual(before - 1, expedition.TimeSpent);
        }

        [Test]
        public void ChanceOption_Failure_WoundsMember_ThenWoundedDecision()
        {
            GameState state = EveningState(new FakeRandom());
            Expedition expedition = SendAndDepart(state, MissionType.Mapping, 0, 1);

            Choose(state, expedition, "shortcut");

            Resident victim = state.Residents[0];
            Assert.IsTrue(StatusRules.Has(victim, StatusIds.Wounded));
            Assert.AreEqual(victim.Id, expedition.Events[0].WoundedId);
            StringAssert.Contains(victim.Name, expedition.Events[0].Outcome);
            Assert.AreEqual("wounded", expedition.PendingEvent.Definition.Id);
            Assert.AreEqual(victim.Id, expedition.PendingEvent.SubjectId);
        }

        [Test]
        public void Wounded_ContinueFails_WoundBecomesSevere()
        {
            GameState state = EveningState(new FakeRandom());
            Expedition expedition = SendAndDepart(state, MissionType.Mapping, 0, 1);
            Choose(state, expedition, "shortcut");

            Choose(state, expedition, "continue");

            Assert.IsFalse(StatusRules.Has(state.Residents[0], StatusIds.Wounded));
            Assert.IsTrue(StatusRules.Has(state.Residents[0], StatusIds.SevereWound));
            Assert.IsNull(expedition.PendingEvent);
        }

        [Test]
        public void Wounded_TurnBack_MissionAborted_NoMap()
        {
            GameState state = EveningState(new FakeRandom());
            Expedition expedition = SendAndDepart(state, MissionType.Mapping, 0, 1);
            Choose(state, expedition, "shortcut");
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
            Assert.AreEqual(8, expedition.TimeSpent, "4 + 2 + 2");
        }

        // ---------- szansa ----------

        [Test]
        public void SuccessChance_TraitInTeamRaisesLevel()
        {
            GameState plain = EveningState(new FakeRandom());
            Expedition withoutTracker = SendAndDepart(plain, MissionType.Mapping, 0, 1);
            ExpeditionOptionDefinition shortcut = withoutTracker.PendingEvent.Definition.FindOption("shortcut");

            float chance = ExpeditionEventRules.SuccessChance(plain, withoutTracker, shortcut).Value;
            Assert.AreEqual(0.5f, chance, 1e-6f);
            Assert.AreEqual(ChanceLevel.Medium, ExpeditionEventRules.Level(plain.Config, chance));

            GameState tracked = EveningState(new FakeRandom(), trait: TestHelpers.Trait("tracker"));
            Expedition withTracker = SendAndDepart(tracked, MissionType.Mapping, 0, 1);
            float bonus = ExpeditionEventRules.SuccessChance(tracked, withTracker, shortcut).Value;
            Assert.AreEqual(0.75f, bonus, 1e-6f);
            Assert.AreEqual(ChanceLevel.High, ExpeditionEventRules.Level(tracked.Config, bonus));

            Assert.AreEqual(ChanceLevel.Low, ExpeditionEventRules.Level(plain.Config, 0.3f));
            Assert.IsNull(ExpeditionEventRules.SuccessChance(plain, withoutTracker,
                withoutTracker.PendingEvent.Definition.FindOption("long")), "opcja pewna");
        }

        // ---------- zapada noc ----------

        [Test]
        public void Nightfall_OverBudget_CampReturnsNextDay()
        {
            GameState state = EveningState(new FakeRandom { ChanceResult = true });
            state.Config.TravelTimePerSector = 4; // 9, z wypadkiem 12 > 10
            Expedition expedition = SendAndDepart(state, MissionType.Mapping, 0, 1);
            Choose(state, expedition, "long");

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
        public void Nightfall_DarkSucceeds_ReturnsToday()
        {
            GameState state = EveningState(new FakeRandom { ChanceResult = true });
            state.Config.TravelTimePerSector = 4;
            Expedition expedition = SendAndDepart(state, MissionType.Mapping, 0, 1);
            Choose(state, expedition, "long");
            Choose(state, expedition, "dark");
            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);

            Assert.IsTrue(expedition.IsFinished);
            Assert.AreEqual(0, expedition.Result.Nights);
            Assert.IsTrue(expedition.Result.Mapped);
        }

        [Test]
        public void Nightfall_DarkFails_WoundsWithoutWoundedDecision()
        {
            var random = new FakeRandom { ChanceResult = true };
            GameState state = EveningState(random);
            state.Config.TravelTimePerSector = 4;
            Expedition expedition = SendAndDepart(state, MissionType.Mapping, 0, 1);
            Choose(state, expedition, "long");
            random.ChanceResult = false;

            Choose(state, expedition, "dark");

            Assert.IsTrue(StatusRules.Has(state.Residents[0], StatusIds.Wounded));
            Assert.IsNull(expedition.PendingEvent, "rana w drodze powrotnej: misja i tak skonczona");
            Assert.AreEqual(2, expedition.ReturnDay);
        }

        // ---------- komenda ----------

        [Test]
        public void Command_BlockReasons()
        {
            GameState state = EveningState(new FakeRandom());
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
            var events = new System.Collections.Generic.List<ExpeditionEventDefinition>(prototype.ExpeditionEvents);
            events.Add(new ExpeditionEventDefinition("night2", "Noc", "", ExpeditionEventKind.Nightfall,
                new[] { new ExpeditionOptionDefinition("camp", "Nocowac", "", new ExpeditionEffect("")) }));

            Assert.Throws<System.ArgumentException>(() => new GameContent(prototype.Traits, prototype.Positions,
                prototype.ResidentNames, prototype.Statuses, prototype.Actions, prototype.Events, events));
        }
    }
}
