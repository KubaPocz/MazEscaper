using Core;
using NUnit.Framework;

namespace Tests
{
    // Znaleziska, ślad i stworzenie w wyprawie (GDD 6.3, 7.4). Labirynt otwarty 5x5: baza C3, cel wyprawy C2 (północ).
    // Treść ma jedno zdarzenie losowe, więc to ono wypada.
    public class ExpeditionFindTests
    {
        private static readonly GridPosition North = new GridPosition(2, 1);

        private static GameState EveningState(string eventId, ThreatLevel threat = ThreatLevel.Low)
        {
            GameState state = TestHelpers.MakeState(random: new FakeRandom(),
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
            Assert.AreEqual(SectorState.Unknown, chamber.State, "sam cel zostaje do odkrycia");
            AssertMappedSectorsConnected(state);
        }

        // Wskazówka zostaje w stanie gry (mapa, karta Wskazówki) i w zapisie; po zdobyciu elementu wskazówki
        // o Komorze nie są już aktualne.
        [Test]
        public void Trail_HintIsKept_SavedAndFilteredByCurrentGoal()
        {
            GameState state = TestHelpers.MakeState(random: new SeededRandom(5), content: TestHelpers.WoundContent("trail"),
                labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Evening;
            Sector chamber = state.Labyrinth.Get(new GridPosition(4, 0));
            chamber.Location = SectorLocation.MechanismChamber;
            chamber.HasEscapeElement = true;
            state.Labyrinth.Get(new GridPosition(0, 4)).Location = SectorLocation.Exit;
            Expedition expedition = SendAndDepart(state);

            Choose(state, expedition, "follow");

            Assert.AreEqual(1, TrailRules.CurrentHints(state).Count);
            Assert.AreEqual(North, state.TrailHints[0].Origin);
            GameState loaded = SaveMapper.ToState(SaveMapper.ToData(state), state.Content);
            Assert.AreEqual(SectorLocation.MechanismChamber, loaded.TrailHints[0].Goal);

            chamber.HasEscapeElement = false;
            Assert.AreEqual(0, TrailRules.CurrentHints(state).Count, "cel to teraz Wyjscie");
        }

        // Regresja (partia testowa): droga liczona od nieznanego celu misji rozpoznawała sektor odcięty od mapy.
        // Cel C2, Komora A1: rozpoznany sektor musi łączyć się z bazą przez znane sektory, nawet gdy ekipa zawróci.
        [Test]
        public void Trail_NeverRevealsSectorCutOffFromKnownMap()
        {
            GameState state = EveningState("trail");
            Sector chamber = state.Labyrinth.Get(new GridPosition(0, 0));
            chamber.Location = SectorLocation.MechanismChamber;
            chamber.HasEscapeElement = true;
            Expedition expedition = SendAndDepart(state);

            Choose(state, expedition, "follow");

            Assert.AreEqual(SectorState.Unknown, chamber.State);
            Assert.Greater(KnownCount(state), 1, "slad cos rozpoznal");
            AssertMappedSectorsConnected(state);
        }

        [Test]
        public void TrailRules_RevealsTargetAndNextWhenTargetIsFirstUnknown()
        {
            Labyrinth labyrinth = TestHelpers.OpenLabyrinth();
            var goal = new GridPosition(0, 0);
            var route = TrailRules.Path(labyrinth, labyrinth.BasePosition, goal);

            var revealed = TrailRules.SectorsToReveal(labyrinth, goal, route[0].Position);

            Assert.AreEqual(2, revealed.Count, "cel misji i sektor za nim");
            Assert.AreSame(route[0], revealed[0]);
            Assert.AreSame(route[1], revealed[1]);
            Assert.AreEqual(1, TrailRules.SectorsToReveal(labyrinth, goal, new GridPosition(4, 4)).Count, "inny cel misji: jeden sektor");
        }

        private static int KnownCount(GameState state)
        {
            int count = 0;
            foreach (Sector sector in state.Labyrinth.All)
            {
                if (sector.State != SectorState.Unknown)
                    count++;
            }
            return count;
        }

        // Każdy znany sektor łączy się z bazą przejściami przez znane sektory.
        private static void AssertMappedSectorsConnected(GameState state)
        {
            Labyrinth labyrinth = state.Labyrinth;
            var reached = new System.Collections.Generic.HashSet<GridPosition> { labyrinth.BasePosition };
            var queue = new System.Collections.Generic.Queue<Sector>();
            queue.Enqueue(labyrinth.Base);
            while (queue.Count > 0)
            {
                Sector current = queue.Dequeue();
                foreach (Direction direction in Directions.All)
                {
                    Sector next = labyrinth.Neighbor(current, direction);
                    if (next == null || next.State == SectorState.Unknown || !reached.Add(next.Position))
                        continue;
                    queue.Enqueue(next);
                }
            }
            foreach (Sector sector in labyrinth.All)
            {
                if (sector.State != SectorState.Unknown)
                    Assert.IsTrue(reached.Contains(sector.Position), $"{sector.Label} odciety od mapy");
            }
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
        public void Creature_Waiting_StressesMember()
        {
            GameState state = EveningState("creature", threat: ThreatLevel.High);
            Expedition expedition = SendAndDepart(state);
            Assert.AreEqual("creature", expedition.PendingEvent.Definition.Id);
            TestHelpers.SetPool(expedition, 4);

            new ResolveExpeditionEventCommand(expedition.Id, "wait", new[] { 0 }).Execute(state);

            Assert.AreEqual(1, state.Residents[0].Stress);
            Assert.AreEqual(0, state.Residents[1].Stress);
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
