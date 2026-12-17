using Core;
using NUnit.Framework;

namespace Tests
{
    // Znaleziska, ślad i stworzenie w wyprawie (GDD 6.3, 7.4). Labirynt otwarty 5x5: baza C3, cel wyprawy C2 (północ).
    // Treść ma jedno zdarzenie losowe, więc to ono wypada; FakeRandom bez wypadku.
    public class ExpeditionFindTests
    {
        private static readonly GridPosition North = new GridPosition(2, 1);

        private static GameState EveningState(string eventId, bool chance = false, ThreatLevel threat = ThreatLevel.Low)
        {
            GameState state = TestHelpers.MakeState(random: new FakeRandom { ChanceResult = chance },
                content: TestHelpers.WoundContent(eventId), labyrinth: TestHelpers.OpenLabyrinth(threat: threat));
            state.Phase = Phase.Evening;
            return state;
        }

        private static Expedition SendAndDepart(GameState state)
        {
            var command = new PlanExpeditionCommand(new ExpeditionPlan(MissionType.Mapping, North, new[] { 0, 1 }));
            command.Execute(state);
            PhaseSystem.NextPhase(state);
            return command.Expedition;
        }

        private static void Choose(GameState state, Expedition expedition, string optionId)
        {
            new ResolveExpeditionEventCommand(expedition.Id, optionId).Execute(state);
        }

        private static void ToEvening(GameState state)
        {
            PhaseSystem.NextPhase(state);
            PhaseSystem.NextPhase(state);
        }

        [Test]
        public void Find_GoesToStorehouseOnReturn()
        {
            GameState state = EveningState("woodpile");
            Expedition expedition = SendAndDepart(state);
            int before = state.Storehouse.Get(ResourceType.Wood).CurrentAmount;

            Choose(state, expedition, "take");
            Assert.AreEqual(before, state.Storehouse.Get(ResourceType.Wood).CurrentAmount, "dopiero po powrocie");
            ToEvening(state);

            Assert.IsTrue(expedition.IsFinished);
            Assert.AreEqual(before + 8, state.Storehouse.Get(ResourceType.Wood).CurrentAmount);
        }

        [Test]
        public void Find_SurvivesSaveAndLoad()
        {
            // Zapis wymaga SeededRandom (stan generatora), więc znalezisko dopisane wprost do wyprawy w drodze.
            GameState state = TestHelpers.MakeState(random: new SeededRandom(5), content: TestHelpers.WoundContent("spring"),
                labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Evening;
            Expedition expedition = SendAndDepart(state);
            expedition.AddFind(ResourceType.Water, 15);

            GameState loaded = SaveMapper.ToState(SaveMapper.ToData(state), state.Content);

            Assert.AreEqual(15, ExpeditionRules.FindActive(loaded).Finds[ResourceType.Water]);
        }

        [Test]
        public void Trail_MapsNextSectorTowardTheChamber_AndTellsDirection()
        {
            GameState state = EveningState("trail");
            Sector chamber = state.Labyrinth.Get(new GridPosition(4, 0));
            chamber.Location = SectorLocation.MechanismChamber;
            chamber.HasEscapeElement = true;
            Expedition expedition = SendAndDepart(state);

            Choose(state, expedition, "follow");

            ExpeditionEventInstance trail = expedition.Events[0];
            StringAssert.Contains("na polnocny wschod", trail.Outcome);
            Assert.AreEqual(SectorState.Mapped, state.Labyrinth.Get(new GridPosition(2, 0)).State, "pierwszy sektor drogi");
            Assert.AreEqual(SectorState.Unknown, chamber.State, "sam cel zostaje do odkrycia");
        }

        [Test]
        public void TrailRules_GoalIsExitAfterElement()
        {
            GameState state = EveningState("trail");
            Sector chamber = state.Labyrinth.Get(new GridPosition(4, 0));
            chamber.Location = SectorLocation.MechanismChamber;
            Sector exit = state.Labyrinth.Get(new GridPosition(0, 4));
            exit.Location = SectorLocation.Exit;

            chamber.HasEscapeElement = true;
            Assert.AreSame(chamber, TrailRules.Goal(state));
            chamber.HasEscapeElement = false;
            Assert.AreSame(exit, TrailRules.Goal(state));
            Assert.AreEqual("na poludniowy zachod", TrailRules.DirectionText(new GridPosition(2, 2), exit.Position));
        }

        [Test]
        public void Creature_FailedFlight_FrightensMember()
        {
            GameState state = EveningState("creature", chance: false, threat: ThreatLevel.High);
            Expedition expedition = SendAndDepart(state);
            Assert.AreEqual("creature", expedition.PendingEvent.Definition.Id);

            Choose(state, expedition, "flee");

            Assert.IsTrue(StatusRules.Has(state.Residents[0], StatusIds.Fear));
            StringAssert.Contains(state.Residents[0].Name, expedition.Events[0].Outcome);
        }

        [Test]
        public void Creature_NeverInLowThreatSectors()
        {
            GameContent content = TestHelpers.WoundContent("creature");
            ExpeditionEventDefinition creature = null;
            foreach (ExpeditionEventDefinition definition in content.ExpeditionEvents)
            {
                if (definition.Id == "creature")
                    creature = definition;
            }

            Assert.AreEqual(0, ExpeditionEventRules.Weight(creature, ThreatLevel.Low));
            Assert.Greater(ExpeditionEventRules.Weight(creature, ThreatLevel.High), 0);
        }
    }
}
