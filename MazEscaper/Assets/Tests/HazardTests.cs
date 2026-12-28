using System.Linq;
using Core;
using NUnit.Framework;
using UI;

namespace Tests
{
    // Zapowiedziane zagrożenia sektorów: znane przed wymarszem i na pewno na drodze ekipy.
    public class HazardTests
    {
        private static readonly GridPosition North = new GridPosition(2, 1);

        private static GameState EveningState(IRandom random = null)
        {
            GameState state = TestHelpers.MakeState(random: random ?? new FakeRandom(),
                content: TestHelpers.WoundContent("fork", "trap", "lost", "creature", "collapse"), labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Evening;
            return state;
        }

        [Test]
        public void NewGame_EverySectorHasHazardsByThreat_NoRepeats()
        {
            var state = new GameState(new GameConfig(), new SeededRandom(4));

            foreach (Sector sector in state.Labyrinth.All)
            {
                int expected = sector.IsBase ? 0 : HazardRules.Count(state.Config, sector.Threat);
                Assert.AreEqual(expected, sector.HazardIds.Count, sector.Label);
                CollectionAssert.AllItemsAreUnique(sector.HazardIds);
                foreach (ExpeditionEventDefinition hazard in HazardRules.Of(state.Content, sector))
                    Assert.IsTrue(HazardRules.IsHazard(hazard) && ExpeditionEventRules.Weight(hazard, sector.Threat) > 0, hazard.Id);
            }
        }

        // Na każde zagrożenie jest cecha, a każda cecha labiryntowa przydaje się przy jakimś zagrożeniu.
        [Test]
        public void Prototype_EveryLabyrinthTraitAnswersSomeHazard()
        {
            GameContent content = GameContent.CreatePrototype();
            var answered = content.ExpeditionEvents.Where(HazardRules.IsHazard).SelectMany(HazardRules.ExpertTraitIds).Distinct();
            CollectionAssert.AreEquivalent(content.Traits.Where(t => t.Kind == TraitKind.Labyrinth).Select(t => t.Id), answered);
        }

        [Test]
        public void Departure_HazardsAlwaysHappen_AfterSurprises()
        {
            GameState state = EveningState();
            state.Labyrinth.Get(North).HazardIds.Add("lost");
            var command = new PlanExpeditionCommand(new ExpeditionPlan(MissionType.Mapping, North, new[] { 0, 1 }));
            command.Execute(state);
            PhaseSystem.NextPhase(state);

            CollectionAssert.AreEqual(new[] { "fork", "lost" }, command.Expedition.Events.Select(e => e.Definition.Id));
        }

        // Każda cecha ma jedno zagrożenie spotykane wszędzie i jedno dopiero od średniego zagrożenia.
        [Test]
        public void Prototype_TwoHazardsPerTrait_OneInLowThreat()
        {
            GameContent content = GameContent.CreatePrototype();
            foreach (TraitDefinition trait in content.Traits.Where(t => t.Kind == TraitKind.Labyrinth))
            {
                var hazards = content.ExpeditionEvents.Where(HazardRules.IsHazard)
                    .Where(e => HazardRules.ExpertTraitIds(e).Contains(trait.Id)).ToList();
                Assert.AreEqual(2, hazards.Count, trait.Id);
                Assert.AreEqual(1, hazards.Count(e => ExpeditionEventRules.Weight(e, ThreatLevel.Low) > 0), trait.Id);
            }
        }

        [Test]
        public void Surprises_NeverIncludeHazards()
        {
            GameContent content = GameContent.CreatePrototype();
            foreach (MissionType mission in new[] { MissionType.Mapping, MissionType.Gathering, MissionType.Escape })
            {
                Assert.IsFalse(ExpeditionEventRules.Surprises(content, mission).Exists(HazardRules.IsHazard), mission.ToString());
                Assert.IsNotEmpty(ExpeditionEventRules.Surprises(content, mission), mission.ToString());
            }
        }

        // ---------- rana osoby nie w formie ----------

        private static Expedition AtTrap(GameState state)
        {
            state.Labyrinth.Get(North).HazardIds.Add("trap");
            var command = new PlanExpeditionCommand(new ExpeditionPlan(MissionType.Mapping, North, new[] { 0, 1 }));
            command.Execute(state);
            PhaseSystem.NextPhase(state);
            new ResolveExpeditionEventCommand(command.Expedition.Id, "long").Execute(state);
            Assert.AreEqual("trap", command.Expedition.PendingEvent.Definition.Id);
            return command.Expedition;
        }

        private static void Tire(GameState state, int id)
        {
            StatusSystem.Grant(state, state.Residents[id], state.Content.FindStatus(StatusIds.Fatigue), false);
        }

        [TestCase(true, 0, true)]
        [TestCase(false, 50, true)]
        [TestCase(false, 49, false)]
        public void Strained_TakingHazard_IsWounded(bool tired, int stress, bool wounded)
        {
            GameState state = EveningState();
            Expedition expedition = AtTrap(state);
            Resident actor = state.Residents[0];
            actor.Stress = stress;
            if (tired)
                Tire(state, 0);
            ExpeditionEventInstance trap = expedition.PendingEvent;
            ExpeditionOptionDefinition run = trap.Definition.FindOption("run");
            Assert.AreEqual(wounded, ExpeditionEventRules.WoundsActor(state, trap.Definition, run, actor), "znane przed wyborem");

            new ResolveExpeditionEventCommand(expedition.Id, "run", null, 0).Execute(state);

            Assert.AreEqual(wounded, StatusRules.Has(actor, StatusIds.Wounded));
            Assert.AreEqual(wounded ? 0 : (int?)null, trap.WoundedId);
            Assert.AreEqual(wounded ? "wounded" : null, expedition.PendingEvent?.Definition.Id);
        }

        [Test]
        public void Strained_ExpertOrSurprise_NoWound()
        {
            GameState state = EveningState();
            TestHelpers.SetTrait(state, 0, "sapper");
            Tire(state, 0);
            ExpeditionEventDefinition trap = state.Content.FindExpeditionEvent("trap");
            ExpeditionEventDefinition fork = state.Content.FindExpeditionEvent("fork");

            Assert.IsFalse(ExpeditionEventRules.WoundsActor(state, trap, trap.FindOption("disarm"), state.Residents[0]), "zna sie na tym");
            Assert.IsFalse(ExpeditionEventRules.WoundsActor(state, trap, trap.FindOption("run"), state.Residents[0]), "takze w innej opcji");
            Assert.IsFalse(ExpeditionEventRules.WoundsActor(state, fork, fork.FindOption("shortcut"), state.Residents[0]), "niespodzianka");
        }

        [Test]
        public void SuggestMember_PrefersPersonWhoWillNotBeWounded()
        {
            GameState state = EveningState();
            Expedition expedition = AtTrap(state);
            Tire(state, 0);
            state.Residents[1].Stress = 30;

            Assert.AreEqual(1, ExpeditionEventRules.SuggestMember(state, expedition,
                expedition.PendingEvent.Definition.FindOption("run")).Id);
        }

        [Test]
        public void Texts_WarnAboutStrainedPerson()
        {
            GameState state = EveningState();
            Tire(state, 0);
            state.Labyrinth.Get(North).HazardIds.Add("trap");
            var tired = new ExpeditionPlan(MissionType.Mapping, North, new[] { 0, 1 });
            var fit = new ExpeditionPlan(MissionType.Mapping, North, new[] { 1, 2 });

            StringAssert.Contains("RYZYKO", UiExpeditionText.Estimate(state, tired, ExpeditionRules.Estimate(state, tired)));
            StringAssert.DoesNotContain("Ryzyko", UiExpeditionText.Estimate(state, fit, ExpeditionRules.Estimate(state, fit)));
            state.Labyrinth.Get(North).HazardIds.Clear();
            Expedition expedition = AtTrap(state);
            StringAssert.Contains("rana", UiExpeditionText.OptionStatus(state, expedition, expedition.PendingEvent.Definition.FindOption("run"), DiceRequirement.None, null,
                state.Residents[0], ExpeditionChoiceBlockReason.None));
        }

        [Test]
        public void PersonToken_WarnsOnlyWhoWouldBeWounded()
        {
            GameState state = EveningState();
            Expedition expedition = AtTrap(state);
            Tire(state, 0);

            StringAssert.Contains("rana", UiExpeditionText.PersonToken(state, expedition, state.Residents[0]));
            StringAssert.DoesNotContain("rana", UiExpeditionText.PersonToken(state, expedition, state.Residents[1]));
        }

        [Test]
        public void Estimate_EventRange_HazardsPlusSurprises()
        {
            GameState state = EveningState();
            var plan = new ExpeditionPlan(MissionType.Mapping, North, new[] { 0, 1 });
            state.Labyrinth.Get(North).HazardIds.AddRange(new[] { "lost", "trap" });

            ExpeditionEstimate estimate = ExpeditionRules.Estimate(state, plan);

            Assert.AreEqual((3, 3), (estimate.EventsMin, estimate.EventsMax), "dwa zagrozenia i jedyna niespodzianka w tresci");
        }

        [Test]
        public void Hazards_RolledAgainAfterReturn()
        {
            GameState state = EveningState();
            Sector sector = state.Labyrinth.Get(North);
            sector.HazardIds.Add("collapse");
            var command = new PlanExpeditionCommand(new ExpeditionPlan(MissionType.Mapping, North, new[] { 0, 1 }));
            command.Execute(state);
            PhaseSystem.NextPhase(state);
            TestHelpers.ChooseFirstPossible(state, command.Expedition);
            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);

            Assert.IsTrue(command.Expedition.IsFinished);
            CollectionAssert.AreEqual(new[] { "trap" }, sector.HazardIds, "niskie zagrozenie: jedno, bez zawalonego korytarza");
        }

        [Test]
        public void Hazards_SurviveSaveAndLoad()
        {
            var state = new GameState(new GameConfig(), new SeededRandom(4));

            GameState loaded = SaveMapper.ToState(SaveMapper.ToData(state), state.Content);

            foreach (Sector sector in state.Labyrinth.All)
                CollectionAssert.AreEqual(sector.HazardIds, loaded.Labyrinth.Get(sector.Position).HazardIds, sector.Label);
        }

        // Ocena planu mówi, kto poradzi sobie z zagrożeniem; jedna osoba liczy się do jednego.
        [Test]
        public void EstimateText_NamesWhoHandlesHazard()
        {
            GameState state = EveningState();
            TestHelpers.SetTrait(state, 1, "tracker");
            state.Labyrinth.Get(North).HazardIds.AddRange(new[] { "lost", "trap" });
            var plan = new ExpeditionPlan(MissionType.Mapping, North, new[] { 0, 1 });

            string text = UiExpeditionText.Estimate(state, plan, ExpeditionRules.Estimate(state, plan));

            StringAssert.Contains("Test1", text);
            StringAssert.Contains("brak: Saper", text);
            StringAssert.Contains("Pulapka", UiExpeditionText.SectorTooltip(state, state.Labyrinth.Get(North)));
        }
    }
}
