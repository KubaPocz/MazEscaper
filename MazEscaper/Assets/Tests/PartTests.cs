using System.Collections.Generic;
using System.Linq;
using Core;
using NUnit.Framework;

namespace Tests
{
    // Części w labiryncie (GDD 4.10): sześć z ośmiu rodzajów na grę, konkretne sztuki w sektorach.
    public class PartTests
    {
        private const int Near = TestHelpers.Near;

        [Test]
        public void Prototype_EveryItemHasOwnRecipe_EveryPartIsUsed()
        {
            GameContent content = GameContent.CreatePrototype();
            Assert.AreEqual(8, content.Parts.Count);
            Assert.AreEqual(14, content.Equipment.Count);
            CollectionAssert.AllItemsAreUnique(content.Equipment.Select(e => string.Join("+", e.RecipePartIds.OrderBy(id => id))));
            foreach (PartDefinition part in content.Parts)
            {
                Assert.GreaterOrEqual(content.Equipment.Count(e => e.NeedsPart(part.Id)), 2, part.Id);
                Assert.IsTrue(content.Equipment.Any(e => e.AcceptsUpgrade(part.Id)), part.Id);
            }
        }

        // Każde zagrożenie da się rozwiązać przedmiotem.
        [Test]
        public void Prototype_EveryHazardHasItem()
        {
            foreach (ExpeditionEventDefinition hazard in GameContent.CreatePrototype().ExpeditionEvents.Where(HazardRules.IsHazard))
                Assert.IsTrue(hazard.Options.Any(o => o.NeedsEquipment), hazard.Id);
        }

        [Test]
        public void GoodSets_AnswerEnoughHazards()
        {
            GameContent content = GameContent.CreatePrototype();
            var config = new GameConfig();
            List<List<string>> sets = PartKindRules.GoodSets(content, config);

            Assert.AreEqual(24, sets.Count, "z 28 szostek");
            Assert.IsTrue(sets.TrueForAll(set => set.Count == config.PartKindsPerGame
                && PartKindRules.HazardsAnswered(content, set) >= config.MinHazardsAnswered));
        }

        [Test]
        public void NewGame_SectorsHoldPartsOfThisGame()
        {
            for (int seed = 1; seed <= 50; seed++)
            {
                // Jałowa ziemia dokłada część, więc tu zwykły start (jej skutek sprawdza SituationTests).
                var state = new GameState(new GameConfig { HasStartingSituation = false }, new SeededRandom(seed));
                Assert.AreEqual(state.Config.PartKindsPerGame, state.PartKinds.Distinct().Count());
                foreach (Sector sector in state.Labyrinth.All.Where(s => !s.IsBase && s.LootResource == ResourceType.Parts && s.LootRemaining > 0))
                {
                    Assert.That(sector.PartIds.Count, Is.InRange(state.Config.PartsPerSectorMin,
                        state.Config.PartsPerSectorMax + (sector.IsLarge ? state.Config.LargeSectorExtraParts : 0)), sector.Label);
                    Assert.AreEqual(sector.PartIds.Count, sector.LootRemaining);
                    CollectionAssert.IsSubsetOf(sector.PartIds.Distinct(), state.PartKinds);
                }
            }
        }

        // Komplety na start: dwa różne przedmioty z części tej gry, bez wspólnych części, a gra nie rusza bez wyboru.
        [Test]
        public void StartingKits_TwoDifferent_ChoiceStartsGame()
        {
            for (int seed = 1; seed <= 50; seed++)
            {
                var state = new GameState(new GameConfig(), new SeededRandom(seed));
                var kits = state.StartingKits.ConvertAll(state.Content.FindEquipment);
                Assert.AreEqual(2, kits.Count);
                CollectionAssert.IsSubsetOf(kits.SelectMany(kit => kit.RecipePartIds), state.PartKinds);
                Assert.AreEqual(4, kits.SelectMany(kit => kit.RecipePartIds).Distinct().Count(), $"seed {seed}");
                Assert.AreEqual(PhaseBlockReason.StartingKitNotChosen, PhaseRules.BlockReason(state));

                new ChooseStartingKitCommand(kits[1].Id).Execute(state);

                Assert.IsTrue(WorkshopRules.HasRecipe(state, kits[1]));
                Assert.AreEqual(2, state.Parts.Total);
                Assert.IsTrue(PhaseRules.CanAdvance(state));
                Assert.Throws<System.InvalidOperationException>(() => new ChooseStartingKitCommand(kits[0].Id).Execute(state));
            }
        }

        [Test]
        public void StartingKits_SurviveSaveAndLoad()
        {
            var state = new GameState(new GameConfig(), new SeededRandom(5));
            CollectionAssert.AreEqual(state.StartingKits, SaveMapper.ToState(SaveMapper.ToData(state), state.Content).StartingKits);
        }

        [Test]
        public void NewGame_SameSeedSameParts()
        {
            string Parts(int seed)
            {
                var state = new GameState(new GameConfig(), new SeededRandom(seed));
                return string.Join(",", state.PartKinds) + "|" + string.Join(",", state.Labyrinth.All.SelectMany(s => s.PartIds));
            }
            Assert.AreEqual(Parts(7), Parts(7));
        }

        private static GameState PartsState(GameContent content = null, IRandom random = null)
        {
            GameState state = TestHelpers.MakeState(random: random ?? new FakeRandom(), content: content ?? TestHelpers.NoEventsContent(),
                labyrinth: TestHelpers.OpenLabyrinth(loot: ResourceType.Parts, lootAmount: 3));
            state.Labyrinth.Get(Near).SetParts(new[] { "wire", "hook", "wire" });
            state.Phase = Phase.Evening;
            return state;
        }

        private static Expedition Send(GameState state, MissionType mission)
        {
            var command = new PlanExpeditionCommand(new ExpeditionPlan(mission, Near, new[] { 0, 1 }));
            command.Execute(state);
            for (int i = 0; i < 3; i++)
                PhaseSystem.NextPhase(state);
            return command.Expedition;
        }

        // Mapowanie przynosi od razu jedną część, zbieranie całą resztę.
        [Test]
        public void Mapping_BringsOnePart_GatheringTheRest()
        {
            GameState state = PartsState();
            Expedition mapping = Send(state, MissionType.Mapping);
            CollectionAssert.AreEqual(new[] { "wire" }, mapping.Result.PartIds);
            Assert.AreEqual(2, state.Labyrinth.Get(Near).LootRemaining);

            var plan = new ExpeditionPlan(MissionType.Gathering, Near, new[] { 0, 1 });
            ExpeditionEstimate estimate = ExpeditionRules.Estimate(state, plan);
            Assert.AreEqual((2, 2), (estimate.LootMin, estimate.LootMax));
            Expedition gathering = Send(state, MissionType.Gathering);

            CollectionAssert.AreEqual(new[] { "hook", "wire" }, gathering.Result.PartIds);
            Assert.AreEqual(2, state.Parts.Count("wire"));
            Assert.AreEqual(1, state.Parts.Count("hook"));
            Assert.AreEqual(SectorState.Explored, state.Labyrinth.Get(Near).State);
        }

        // Skrzynia (+25%) w sektorze z częściami: jedna część więcej.
        [Test]
        public void Chest_InPartsSector_OneMorePart()
        {
            GameState state = PartsState(TestHelpers.WoundContent("chest"));
            state.Labyrinth.Get(Near).State = SectorState.Mapped;
            TestHelpers.AddItem(state, "lockpick");
            var command = new PlanExpeditionCommand(new ExpeditionPlan(MissionType.Gathering, Near, new[] { 0, 1 }, false, new[] { 1 }));
            command.Execute(state);
            PhaseSystem.NextPhase(state);
            new ResolveExpeditionEventCommand(command.Expedition.Id, "lockpick").Execute(state);
            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);

            Assert.AreEqual(4, command.Expedition.Result.PartIds.Count);
        }

        [Test]
        public void Trap_Disarmed_GivesPart_NamedInOutcome()
        {
            GameState state = PartsState(TestHelpers.WoundContent("trap"));
            state.Labyrinth.Get(Near).HazardIds.Add("trap");
            TestHelpers.SetTrait(state, 0, "sapper");
            var command = new PlanExpeditionCommand(new ExpeditionPlan(MissionType.Mapping, Near, new[] { 0, 1 }));
            command.Execute(state);
            PhaseSystem.NextPhase(state);

            new ResolveExpeditionEventCommand(command.Expedition.Id, "disarm", null, 0).Execute(state);

            Assert.AreEqual(1, command.Expedition.PartFinds.Count);
            StringAssert.Contains(state.Content.FindPart(command.Expedition.PartFinds[0]).Name, command.Expedition.Events[0].Outcome);
            StringAssert.DoesNotContain("{", command.Expedition.Events[0].Outcome);
        }

        [Test]
        public void Sectors_SurviveSaveAndLoad()
        {
            GameState state = PartsState(random: new SeededRandom(3));
            state.Labyrinth.Get(Near).IsScouted = true;
            GameState loaded = SaveMapper.ToState(SaveMapper.ToData(state), state.Content);

            CollectionAssert.AreEqual(new[] { "wire", "hook", "wire" }, loaded.Labyrinth.Get(Near).PartIds);
            Assert.IsTrue(loaded.Labyrinth.Get(Near).IsScouted);
        }
    }
}
