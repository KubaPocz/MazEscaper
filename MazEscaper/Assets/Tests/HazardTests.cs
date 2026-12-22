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
            state.Config.MappingEventsMin = 2;
            state.Labyrinth.Get(North).HazardIds.Add("lost");
            var command = new PlanExpeditionCommand(new ExpeditionPlan(MissionType.Mapping, North, new[] { 0, 1 }));
            command.Execute(state);
            PhaseSystem.NextPhase(state);

            CollectionAssert.AreEqual(new[] { "fork", "lost" }, command.Expedition.Events.Select(e => e.Definition.Id));
        }

        [Test]
        public void Estimate_EventRange_NotBelowHazards()
        {
            GameState state = EveningState();
            var plan = new ExpeditionPlan(MissionType.Mapping, North, new[] { 0, 1 });
            state.Labyrinth.Get(North).HazardIds.AddRange(new[] { "lost", "trap" });

            ExpeditionEstimate estimate = ExpeditionRules.Estimate(state, plan);

            Assert.AreEqual((2, 3), (estimate.EventsMin, estimate.EventsMax));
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
