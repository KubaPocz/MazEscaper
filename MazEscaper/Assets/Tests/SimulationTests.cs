using System.Collections.Generic;
using Core;
using Data;
using NUnit.Framework;
using Simulation;
using UnityEditor;
using UnityEngine;

namespace Tests
{
    // Część 7: bot gra przez te same komendy co gracz, runner rozgrywa całe gry bez Unity.
    public class SimulationTests
    {
        private const int Seeds = 30;

        private static GameRunner Runner()
        {
            return new GameRunner(new GameConfig(), GameContent.CreatePrototype(), _ => new SimpleBot());
        }

        [Test]
        public void SimpleBot_FinishesEveryGame_WithoutGettingStuck()
        {
            GameRunner runner = Runner();
            for (int seed = 1; seed <= Seeds; seed++)
            {
                GameRecord record = runner.Run(seed);
                Assert.AreNotEqual(GameOutcome.InProgress, record.Outcome, $"seed {seed}");
                Assert.IsFalse(record.TimedOut, $"seed {seed}");
                Assert.LessOrEqual(record.LastDay, new GameConfig().ClosingCounterDays, $"seed {seed}");
            }
        }

        [Test]
        public void SimpleBot_PlaysTheWholeGame_MapsAndSendsExpeditions()
        {
            var records = new List<GameRecord>();
            GameRunner runner = Runner();
            for (int seed = 1; seed <= Seeds; seed++)
                records.Add(runner.Run(seed));
            var summary = new SimulationSummary(records);

            Assert.Greater(summary.AverageExpeditions, 3, "bot wysyla wyprawy");
            Assert.Greater(summary.AverageSectorsKnown, 5, "bot mapuje labirynt");
            Assert.Greater(summary.Escaped, 0, "bot czasem ucieka: petla gry jest do przejscia");
        }

        // Etap 8.4: każde wydarzenie z treści gry faktycznie trafia się w rozgrywce, a nie tylko w definicjach.
        [Test]
        public void EveryEvent_HappensInSimulatedGames()
        {
            var records = new List<GameRecord>();
            GameRunner runner = Runner();
            for (int seed = 1; seed <= Seeds; seed++)
                records.Add(runner.Run(seed));
            var summary = new SimulationSummary(records);

            foreach (SettlementEventDefinition definition in GameContent.CreatePrototype().Events)
                Assert.IsTrue(summary.AverageEvents.ContainsKey(definition.Id), definition.Name);
        }

        [Test]
        public void OracleExploration_PrefersFrontierCloserToChamber()
        {
            // Labirynt otwarty 5x5, baza C3; Komora na zachodnim brzegu (A3).
            GameState state = TestHelpers.MakeState(labyrinth: TestHelpers.OpenLabyrinth());
            Sector chamber = state.Labyrinth.Get(new GridPosition(0, 2));
            chamber.Location = SectorLocation.MechanismChamber;
            chamber.HasEscapeElement = true;
            var oracle = new OracleExploration();

            double west = oracle.Priority(state, state.Labyrinth.Get(new GridPosition(1, 2)));
            double east = oracle.Priority(state, state.Labyrinth.Get(new GridPosition(3, 2)));

            Assert.Less(west, east);
        }

        [Test]
        public void BlindExploration_HeadsForSectorsFittingClues()
        {
            GameState state = TestHelpers.MakeState(labyrinth: TestHelpers.OpenLabyrinth());
            state.Labyrinth.Get(new GridPosition(4, 2)).Location = SectorLocation.Exit;
            var blind = new BlindExploration();
            Sector west = state.Labyrinth.Get(new GridPosition(1, 2));
            Sector east = state.Labyrinth.Get(new GridPosition(3, 2));
            Assert.AreEqual(blind.Priority(state, west), blind.Priority(state, east), "bez wskazowek bot nie zna strony");

            state.Clues.Add(new Clue(1, SectorLocation.Exit, ClueKind.EastWest, state.Labyrinth.BasePosition, 1, false));

            Assert.Less(blind.Priority(state, east), blind.Priority(state, west));
        }

        // Bot ze ściągą to górna granica: na tych samych seedach wygrywa co najmniej tyle co bot z wiedzą gracza.
        [Test]
        public void OracleBot_WinsAtLeastAsOftenAsBlindBot()
        {
            var blind = new GameRunner(new GameConfig(), GameContent.CreatePrototype(), _ => new SimpleBot(new BlindExploration()));
            var oracle = new GameRunner(new GameConfig(), GameContent.CreatePrototype(), _ => new SimpleBot(new OracleExploration()));
            int blindWins = 0, oracleWins = 0;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                if (blind.Run(seed).Outcome == GameOutcome.Escaped)
                    blindWins++;
                GameRecord record = oracle.Run(seed);
                Assert.IsFalse(record.TimedOut, $"seed {seed}");
                if (record.Outcome == GameOutcome.Escaped)
                    oracleWins++;
            }

            Assert.GreaterOrEqual(oracleWins, blindWins);
            Assert.Greater(oracleWins, 0);
        }

        // Wyczerpanie znika tylko odpoczynkiem; bez niego mieszkaniec nie pracuje ani nie idzie na wyprawę do końca gry.
        // Ulepszenia buduje tylko styl budowniczy, żeby dało się porównać tego samego gracza z budowaniem i bez.
        [Test]
        public void Builder_FinishesUpgrades_CarefulDoesNot()
        {
            var builder = new GameRunner(new GameConfig(), GameContent.CreatePrototype(), _ => new SimpleBot(style: PlayStyle.Builder));
            var careful = new GameRunner(new GameConfig(), GameContent.CreatePrototype(), _ => new SimpleBot());
            Assert.Greater(builder.Run(1).Upgrades, 0);
            Assert.AreEqual(0, careful.Run(1).Upgrades);
        }

        // Kąt do odpoczynku nie zwraca się, gdy nikt nie jest zestresowany.
        [Test]
        public void ConstructionPlanner_BuildsRestCornerOnlyWhenStressHurts()
        {
            GameState state = TestHelpers.MakeState(labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Day;
            foreach (SettlementUpgradeDefinition upgrade in state.Content.SettlementUpgrades)
            {
                if (upgrade.PositionId != null)
                    state.SettlementUpgrades.Add(upgrade.Id);
            }
            Assert.IsNull(ConstructionPlanner.Wanted(state));

            state.Residents[1].Stress = state.Config.StressPipPenaltyMin;
            Assert.AreEqual("rest_corner", ConstructionPlanner.Wanted(state).Id);
        }

        [Test]
        public void SimpleBot_RestsExhaustedResident()
        {
            GameContent content = GameContent.CreatePrototype();
            GameState state = TestHelpers.MakeState(content: content);
            state.Phase = Phase.Day;
            Resident resident = state.Residents[0];
            resident.Statuses.Add(new ResidentStatus(content.FindStatus(StatusIds.Exhaustion), null));

            foreach (ICommand command in new SimpleBot().Commands(state))
                command.Execute(state);

            Assert.AreEqual(1, state.Assignments.DiceCount(resident.Id, AssignmentPlan.RestId));
        }

        // Ostrożność gracza: bez zapasu na PlayStyle.ReserveDays dni po spakowaniu wyprawy bot zostaje w osadzie.
        [Test]
        public void SimpleBot_KeepsFoodReserve_BeforeExpedition()
        {
            GameState state = TestHelpers.MakeState(80, 80, labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Evening;

            int cautious = 0;
            foreach (ICommand command in new SimpleBot(style: new PlayStyle("test", 100, -5, -0.12, -4)).Commands(state))
            {
                if (command is PlanExpeditionCommand)
                    cautious++;
            }
            int bold = 0;
            foreach (ICommand command in new SimpleBot(style: PlayStyle.Risky).Commands(state))
            {
                if (command is PlanExpeditionCommand)
                    bold++;
            }

            Assert.AreEqual(0, cautious);
            Assert.AreEqual(1, bold);
        }

        [Test]
        public void Runner_SameSeed_SameGame()
        {
            GameRecord first = Runner().Run(17);
            GameRecord second = Runner().Run(17);

            Assert.AreEqual(SimulationReport.Csv(new[] { first }), SimulationReport.Csv(new[] { second }));
        }

        [Test]
        public void Runner_DoesNotChangeGivenConfig()
        {
            var config = new GameConfig();
            string before = JsonUtility.ToJson(config);
            new GameRunner(config, GameContent.CreatePrototype(), _ => new SimpleBot()).Run(3);
            Assert.AreEqual(before, JsonUtility.ToJson(config));
        }

        [Test]
        public void Summary_CountsOutcomesAndAverages()
        {
            var records = new[]
            {
                new GameRecord { Outcome = GameOutcome.Escaped, LastDay = 20, Survivors = 4, Fallen = 1, ElementDay = 12 },
                new GameRecord { Outcome = GameOutcome.LabyrinthClosed, LastDay = 25, Fallen = 0, FirstShortageDay = 6, HungerDays = 3 },
                new GameRecord { Outcome = GameOutcome.AllDead, LastDay = 15, Fallen = 5, FirstShortageDay = 4, ThirstDays = 2 }
            };

            var summary = new SimulationSummary(records);

            Assert.AreEqual(3, summary.Games);
            Assert.AreEqual(1, summary.Escaped);
            Assert.AreEqual(1, summary.LabyrinthClosed);
            Assert.AreEqual(1, summary.AllDead);
            Assert.AreEqual(1.0 / 3, summary.WinRate, 1e-9);
            Assert.AreEqual(20, summary.MedianLastDay);
            Assert.AreEqual(20, summary.AverageLossDay, 1e-9);
            Assert.AreEqual(2, summary.AverageFallen, 1e-9);
            Assert.AreEqual(4, summary.AverageSurvivorsOnWin, 1e-9);
            Assert.AreEqual(2.0 / 3, summary.ShortageGamesShare, 1e-9);
            Assert.AreEqual(5, summary.AverageFirstShortageDay, 1e-9);
            Assert.AreEqual(1.0 / 3, summary.ElementShare, 1e-9);
            Assert.AreEqual(12, summary.AverageElementDay, 1e-9);
        }

        [Test]
        public void OptionValue_PrefersSafeOverLikelyWound()
        {
            var safe = new ExpeditionEffect("bezpiecznie", timeCost: 2);
            var wound = new ExpeditionEffect("rana", woundsMember: true);
            Assert.Greater(OptionValue.Of(safe, PlayStyle.Careful.Wound), OptionValue.Of(wound, PlayStyle.Careful.Wound));
        }

        // Symulacja poza Unity gra na configu z kodu (new GameConfig()), więc asset gry musi mieć te same wartości.
        // Zmiana balansu: w GameConfig.cs (domyślne) i w assecie razem, albo plik --config w symulatorze.
        [Test]
        public void GameConfigAsset_MatchesCodeDefaults()
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameConfigAsset>("Assets/Data/GameConfig.asset");
            Assert.IsNotNull(asset);
            Assert.AreEqual(JsonUtility.ToJson(new GameConfig(), true), JsonUtility.ToJson(asset.ToConfig(), true));
        }
    }
}
