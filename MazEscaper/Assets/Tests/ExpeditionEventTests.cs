using System.Collections.Generic;
using Core;
using NUnit.Framework;

namespace Tests
{
    // Zdarzenia w trakcie wyprawy (GDD 7). Labirynt otwarty, cel Near przy osadzie.
    // FakeRandom: NextInt daje minimum (1 zdarzenie, pierwszy kandydat, pierwszy członek ekipy),
    // NextIntReturnsMax daje 3 zdarzenia i ostatniego kandydata.
    public class ExpeditionEventTests
    {
        private const int Near = TestHelpers.Near;

        private static GameState EveningState(FakeRandom random = null, ThreatLevel threat = ThreatLevel.Low,
            TraitDefinition trait = null, params string[] events)
        {
            GameState state = TestHelpers.MakeState(random: random ?? new FakeRandom(), trait: trait,
                content: TestHelpers.WoundContent(events), labyrinth: TestHelpers.OpenLabyrinth(threat: threat));
            // Zagrożenia spotyka się tylko tam, gdzie są zapowiedziane.
            foreach (string id in events)
            {
                if (state.Content.FindExpeditionEvent(id) is ExpeditionEventDefinition definition && HazardRules.IsHazard(definition))
                    state.Labyrinth.Get(Near).HazardIds.Add(id);
            }
            state.Phase = Phase.Evening;
            return state;
        }

        // Wysyła wyprawę wieczorem i przechodzi do porannego wymarszu (dzień 2).
        private static Expedition SendAndDepart(GameState state, MissionType mission, params int[] members)
        {
            if (mission == MissionType.Gathering)
                state.Labyrinth.Get(Near).State = SectorState.Mapped;
            var command = new PlanExpeditionCommand(new ExpeditionPlan(mission, Near, members));
            command.Execute(state);
            PhaseSystem.NextPhase(state);
            return command.Expedition;
        }

        private static void Choose(GameState state, Expedition expedition, string optionId, params int[] dice)
        {
            new ResolveExpeditionEventCommand(expedition.Id, optionId, dice).Execute(state);
        }

        private static void ChooseBy(GameState state, Expedition expedition, string optionId, int memberId)
        {
            new ResolveExpeditionEventCommand(expedition.Id, optionId, null, memberId).Execute(state);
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
            GameState state = EveningState(new FakeRandom { NextIntReturnsMax = true }, events: new[] { "fork", "chest", "spring", "trap" });
            Expedition gathering = SendAndDepart(state, MissionType.Gathering, 0, 1);

            CollectionAssert.AreEqual(new[] { "spring", "chest", "trap" }, gathering.Events.ConvertAll(e => e.Definition.Id),
                "3 niespodzianki, ale przy zbieraniu pasuja tylko dwie; na koncu zapowiedziana pulapka");
        }

        [Test]
        public void ExtraDay_AddsNewEvent()
        {
            GameState state = EveningState(events: new[] { "fork", "spring" });
            Expedition expedition = SendAndDepart(state, MissionType.Mapping, 0, 1);
            Choose(state, expedition, "long");
            expedition.ReturnDay = 3;
            PhaseSystem.NextPhase(state);

            PhaseSystem.NextPhase(state); // rano dnia 3

            Assert.AreEqual(2, expedition.Events.Count);
            Assert.AreEqual("spring", expedition.PendingEvent.Definition.Id, "bez powtorki rozwidlenia");
        }

        [Test]
        public void ExtraDay_AfterTurningBack_NoNewEvents()
        {
            GameState state = EveningState();
            Expedition expedition = SendAndDepart(state, MissionType.Mapping, 0, 1);
            Choose(state, expedition, "back");
            expedition.ReturnDay = 3;
            for (int i = 0; i < 2; i++)
                PhaseSystem.NextPhase(state);

            Assert.AreEqual(1, expedition.Events.Count);
        }

        [Test]
        public void TurningBack_DropsEventsAhead()
        {
            GameState state = EveningState();
            Expedition expedition = SendAndDepart(state, MissionType.Mapping, 0, 1);
            expedition.Events.Add(new ExpeditionEventInstance(expedition.PendingEvent.Definition, state.CurrentDay));

            Choose(state, expedition, "back");

            Assert.IsNull(expedition.PendingEvent);
            Assert.AreEqual(1, expedition.Events.Count);
        }

        [Test]
        public void Weight_ThreatMakesTrapsMoreLikely()
        {
            ExpeditionEventDefinition trap = Find("trap");

            Assert.AreEqual(2, ExpeditionEventRules.Weight(trap, ThreatLevel.Low));
            Assert.AreEqual(4, ExpeditionEventRules.Weight(trap, ThreatLevel.High));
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

            Assert.AreEqual(PhaseBlockReason.ExpeditionDecisionPending, PhaseRules.BlockReason(state));
            Assert.Throws<System.InvalidOperationException>(() => new AdvancePhaseCommand().Execute(state));

            Choose(state, expedition, "long");

            Assert.AreEqual(PhaseBlockReason.None, PhaseRules.BlockReason(state));
        }

        // ---------- wybór ----------

        [Test]
        public void FreeOption_AppliesTimeCost()
        {
            GameState state = EveningState();
            Expedition expedition = SendAndDepart(state, MissionType.Mapping, 0, 1);

            Choose(state, expedition, "long");

            Assert.AreEqual(5, expedition.TimeSpent, "3 + 2");
            Assert.IsTrue(expedition.Events[0].IsResolved);
        }

        private static Expedition AtChamber(GameState state)
        {
            Sector chamber = state.Labyrinth.Get(Near);
            chamber.Location = SectorLocation.MechanismChamber;
            chamber.HasEscapeElement = true;
            return SendAndDepart(state, MissionType.Mapping, 0, 1);
        }

        [Test]
        public void DiceOption_SpendsDice_EffectIsCertain()
        {
            var random = new FakeRandom();
            GameState state = EveningState(random, events: "none");
            Expedition expedition = AtChamber(state);
            TestHelpers.SetPool(expedition, 6, 6, 6, 6, 2);
            int chances = random.ChanceRequests.Count;

            Choose(state, expedition, "skill", 0, 1, 2, 3);

            Assert.IsTrue(expedition.CarriesElement);
            Assert.AreEqual(chances, random.ChanceRequests.Count, "zadnego rzutu na powodzenie");
            Assert.IsTrue(expedition.Dice.Dice[1].Spent);
            Assert.AreEqual(1, expedition.Dice.FreeCount);
        }

        [Test]
        public void DiceOption_TooWeakOrSpentOrRepeatedDice_Blocked()
        {
            GameState state = EveningState(events: "none");
            Expedition expedition = AtChamber(state);
            TestHelpers.SetPool(expedition, 6, 6, 6, 6, 6);
            ExpeditionDiceSystem.Spend(expedition, new[] { 4 });
            ExpeditionChoiceBlockReason Reason(string option, params int[] dice) =>
                ExpeditionEventRules.BlockReason(state, expedition.Id, option, dice);

            Assert.AreEqual(ExpeditionChoiceBlockReason.DiceNotEnough, Reason("skill", 0, 1, 2));
            Assert.AreEqual(ExpeditionChoiceBlockReason.DiceNotEnough, Reason("skill"));
            Assert.AreEqual(ExpeditionChoiceBlockReason.InvalidDice, Reason("skill", 0, 1, 2, 4), "wydana");
            Assert.AreEqual(ExpeditionChoiceBlockReason.InvalidDice, Reason("skill", 0, 1, 1, 2));
            Assert.AreEqual(ExpeditionChoiceBlockReason.DiceNotEnough, Reason("take", 0), "opcja bez kosci nie bierze kosci");
            Assert.AreEqual(ExpeditionChoiceBlockReason.None, Reason("skill", 0, 1, 2, 3));
        }

        // ---------- osoby ----------

        [Test]
        public void MemberOption_StressesTheActor_ExpertDoesItCalmly()
        {
            GameState state = EveningState();
            TestHelpers.SetTrait(state, 1, "farmer", "tracker");
            Expedition expedition = SendAndDepart(state, MissionType.Mapping, 0, 1);
            Assert.AreEqual(1, ExpeditionEventRules.SuggestMember(state, expedition, Option(expedition, "shortcut")).Id, "Tropiciel");

            ChooseBy(state, expedition, "shortcut", 1);
            Assert.AreEqual(2, expedition.TimeSpent, "3 - 1");
            Assert.AreEqual(0, state.Residents[1].Stress);
            Assert.AreEqual(1, expedition.Events[0].ActorId);

            GameState plain = EveningState();
            Expedition other = SendAndDepart(plain, MissionType.Mapping, 0, 1);
            ChooseBy(plain, other, "shortcut", 0);
            Assert.AreEqual(15, plain.Residents[0].Stress);
            Assert.AreEqual(0, plain.Residents[1].Stress);
        }

        // Sedno wyboru ekipy: dwie osoby to najwyżej dwa zdarzenia bez straty czasu.
        [Test]
        public void Member_ActsOncePerExpedition()
        {
            GameState state = EveningState(events: new[] { "chest", "trap" });
            Expedition expedition = SendAndDepart(state, MissionType.Gathering, 0, 1);
            Assert.AreEqual(2, expedition.Events.Count);
            ChooseBy(state, expedition, "pick", 0);

            Assert.IsTrue(expedition.HasActed(0));
            Assert.AreEqual(ExpeditionChoiceBlockReason.MemberCannotDoIt,
                ExpeditionEventRules.BlockReason(state, expedition.Id, "run", null, 0));
            Assert.AreEqual(ExpeditionChoiceBlockReason.None,
                ExpeditionEventRules.BlockReason(state, expedition.Id, "run", null, 1));
        }

        [Test]
        public void MemberOption_BlockReasons()
        {
            GameState state = EveningState(events: "trap");
            Expedition expedition = SendAndDepart(state, MissionType.Mapping, 0, 1);
            ExpeditionChoiceBlockReason Reason(string option, int? member) =>
                ExpeditionEventRules.BlockReason(state, expedition.Id, option, null, member);

            Assert.AreEqual(ExpeditionChoiceBlockReason.MemberNotChosen, Reason("run", null));
            Assert.AreEqual(ExpeditionChoiceBlockReason.MemberCannotDoIt, Reason("run", 4), "zostal w osadzie");
            Assert.AreEqual(ExpeditionChoiceBlockReason.NobodyCanDoIt, Reason("disarm", 0), "nie ma Sapera");
            Assert.AreEqual(ExpeditionChoiceBlockReason.MemberCannotDoIt, Reason("around", 0), "opcja za czas nie bierze osoby");
            Assert.AreEqual(ExpeditionChoiceBlockReason.None, Reason("run", 0));
        }

        [Test]
        public void WoundedPerson_CannotBandageThemselves()
        {
            GameState state = EveningState(threat: ThreatLevel.High, events: "creature");
            Expedition expedition = Wounded(state);

            CollectionAssert.AreEqual(new[] { state.Residents[1] },
                ExpeditionEventRules.AbleMembers(state, expedition, Option(expedition, "bandage")));
        }

        [Test]
        public void ActorSurvivesSaveAndLoad()
        {
            GameState state = TestHelpers.MakeState(random: new SeededRandom(5), content: TestHelpers.WoundContent("trap"),
                labyrinth: TestHelpers.OpenLabyrinth());
            state.Labyrinth.Get(Near).HazardIds.Add("trap");
            state.Phase = Phase.Evening;
            Expedition expedition = SendAndDepart(state, MissionType.Mapping, 0, 1);
            ChooseBy(state, expedition, "run", 1);

            GameState loaded = SaveMapper.ToState(SaveMapper.ToData(state), state.Content);

            Assert.IsTrue(ExpeditionRules.FindActive(loaded).HasActed(1));
            Assert.IsFalse(ExpeditionRules.FindActive(loaded).HasActed(0));
        }

        [Test]
        public void Option_PaysWithOneThingOnly()
        {
            var effect = new ExpeditionEffect("");
            Assert.Throws<System.ArgumentException>(() =>
                new ExpeditionOptionDefinition("o", "O", "", effect, DiceRequirement.Single(4), needsMember: true));
            Assert.Throws<System.ArgumentException>(() =>
                new ExpeditionOptionDefinition("o", "O", "", effect, needsMember: true, equipmentIds: new[] { "rope" }));
            Assert.Throws<System.ArgumentException>(() => new ExpeditionOptionDefinition("o", "O", "", effect, stress: 10));
            Assert.Throws<System.ArgumentException>(() =>
                new ExpeditionOptionDefinition("o", "O", "", effect, needsMember: true, expertOnly: true));
        }

        [Test]
        public void Trait_InTeam_LowersDiceRequirement()
        {
            int Needed(int residentWithTrait)
            {
                GameState state = EveningState(events: "none");
                if (residentWithTrait >= 0)
                    TestHelpers.SetTrait(state, residentWithTrait, "sapper");
                Expedition expedition = AtChamber(state);
                return ExpeditionDiceRules.Requirement(state, expedition, Option(expedition, "skill")).Value;
            }

            Assert.AreEqual(24, Needed(-1));
            Assert.AreEqual(18, Needed(1));
            Assert.AreEqual(24, Needed(4), "Saper w osadzie nie pomaga");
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

            Assert.IsTrue(expedition.IsFinished);
            Assert.IsTrue(expedition.Result.TurnedBack);
            Assert.IsFalse(expedition.Result.Mapped);
            Assert.AreEqual(SectorState.Unknown, state.Labyrinth.Get(Near).State);
        }

        [Test]
        public void Chest_BonusLootOnTopOfSector()
        {
            GameState state = EveningState(new FakeRandom { NextIntReturnsMax = true }, events: new[] { "chest", "trap" });
            Expedition expedition = SendAndDepart(state, MissionType.Gathering, 0, 1);
            Choose(state, expedition, "careful");
            Choose(state, expedition, "around");
            PhaseSystem.NextPhase(state);

            Assert.AreEqual(25, expedition.Result.LootFound, "2 x 10 + 25%");
            Assert.AreEqual(5, expedition.Result.LootBonus);
            Assert.AreEqual(20, state.Labyrinth.Get(Near).LootRemaining, "dodatek nie zuzywa sektora");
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
            Assert.IsTrue(StatusRules.Has(state.Residents[0], StatusIds.Fatigue));
            Assert.IsFalse(expedition.IsFinished);
        }

        [Test]
        public void Nightfall_LedInTheDark_ReturnsToday()
        {
            GameState state = EveningState();
            Expedition expedition = LateExpedition(state);
            ChooseBy(state, expedition, "dark", 0);
            PhaseSystem.NextPhase(state);

            Assert.IsTrue(expedition.IsFinished);
            Assert.AreEqual(0, expedition.Result.Nights);
            Assert.IsTrue(expedition.Result.Mapped);
            Assert.AreEqual(30 + 15, state.Residents[0].Stress, "prowadzenie i dzien w labiryncie");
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

        // Nic nie może zablokować gry: każde zdarzenie ma opcję bez kości, osoby i przedmiotu.
        [Test]
        public void Definition_RequiresFreeOption()
        {
            var effect = new ExpeditionEffect("");
            Assert.Throws<System.ArgumentException>(() => new ExpeditionEventDefinition("e", "E", "", ExpeditionEventKind.Random, new[]
            {
                new ExpeditionOptionDefinition("dice", "Kosci", "", effect, DiceRequirement.Single(4)),
                new ExpeditionOptionDefinition("crew", "Razem", "", effect, minCrew: 3),
                new ExpeditionOptionDefinition("member", "Osoba", "", effect, needsMember: true),
                new ExpeditionOptionDefinition("item", "Lina", "", effect, equipmentIds: new[] { "rope" })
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
