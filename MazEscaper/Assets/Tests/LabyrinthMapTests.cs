using System.Collections.Generic;
using Core;
using NUnit.Framework;
using UI;
using UnityEngine;

namespace Tests
{
    // Okrągła mapa (GDD 6.1, 10.1): kształty, linie i napisy liczone ze stanu gry.
    public class LabyrinthMapTests
    {
        private static GameState MakeState()
        {
            return TestHelpers.MakeState(labyrinth: TestHelpers.OpenLabyrinth());
        }

        // Każdy punkt mapy należy do dokładnie jednej strefy, więc kliknięcie jest jednoznaczne.
        [Test]
        public void Contains_EveryPointInExactlyOneSector()
        {
            var random = new SeededRandom(5);
            for (int seed = 1; seed <= 20; seed++)
            {
                Labyrinth labyrinth = LabyrinthGenerator.Generate(new GameConfig(), new SeededRandom(seed));
                for (int i = 0; i < 200; i++)
                {
                    // Pół stopnia i ułamek promienia: nigdy dokładnie na ścianie.
                    Vector2 point = MapGeometry.Point((random.NextInt(0, 990) + 0.37) / 1000, random.NextInt(0, 360) + 0.5);
                    int hits = 0;
                    foreach (Sector sector in labyrinth.All)
                        hits += MapGeometry.Contains(sector.Shape, point) ? 1 : 0;
                    Assert.AreEqual(1, hits, $"seed {seed}: {point}");
                }
            }
        }

        [Test]
        public void LabelAndOutline_LieInOwnSector()
        {
            Labyrinth labyrinth = LabyrinthGenerator.Generate(new GameConfig(), new SeededRandom(3));
            foreach (Sector sector in labyrinth.All)
                Assert.IsTrue(MapGeometry.Contains(sector.Shape, MapGeometry.LabelPoint(sector.Shape)), sector.Label);
        }

        [Test]
        public void WithGap_LeavesHoleInTheMiddle()
        {
            List<List<Vector2>> parts = MapGeometry.WithGap(new[] { Vector2.zero, new Vector2(1f, 0f) }, 0.2f);
            Assert.AreEqual(0.4f, MapGeometry.Length(parts[0]), 0.001f);
            Assert.AreEqual(0.4f, MapGeometry.Length(parts[1]), 0.001f);
            Assert.AreEqual(0.6f, parts[1][0].x, 0.001f);
        }

        // Mapa nie zdradza przejść między nieznanymi strefami; po zmapowaniu w ścianie pojawia się przerwa.
        [Test]
        public void Lines_HideWhatPlayerDoesNotKnow()
        {
            GameState state = MakeState();
            Assert.AreEqual(0, Count(state, UiColors.MapWall), "nic nie zmapowane: same cienkie linie");
            int faint = Count(state, UiColors.MapFaintWall);
            state.Labyrinth.Get(TestHelpers.Near).State = SectorState.Mapped;
            // Cztery ściany (dwie boczne, dwie do drugiego kręgu), każda przecięta przejściem.
            Assert.AreEqual(8, Count(state, UiColors.MapWall));
            Assert.AreEqual(faint - 4, Count(state, UiColors.MapFaintWall));
            state.Labyrinth.Disconnect(TestHelpers.Near, TestHelpers.Beyond);
            Assert.AreEqual(7, Count(state, UiColors.MapWall), "zamkniete przejscie to pelna sciana");
        }

        [Test]
        public void ClosingPassage_YellowOnlyWhenVisible()
        {
            GameState state = MakeState();
            state.NextClosing = new PassageClosing(new SectorPair(TestHelpers.Near, TestHelpers.Beyond), 2);
            Assert.AreEqual(0, Count(state, UiColors.Warning));
            StringAssert.Contains("nieznanej", UiEveningReportText.Tomorrow(state)[0].Text);
            state.Labyrinth.Get(TestHelpers.Near).State = SectorState.Mapped;
            Assert.AreEqual(1, Count(state, UiColors.Warning));
            StringAssert.Contains("miedzy 1A i 2A", UiEveningReportText.Tomorrow(state)[0].Text);
            Assert.AreEqual("jutro zamknie sie jedno przejscie", UiMapText.ClosingNote(state));
        }

        [Test]
        public void Labels_ShowOnlyWhatIsKnown()
        {
            GameState state = MakeState();
            Sector near = state.Labyrinth.Get(TestHelpers.Near);
            near.Landmark = Landmark.Statue;
            StringAssert.DoesNotContain("Posag", UiMapText.Label(state, near, null));
            StringAssert.DoesNotContain("40", UiMapText.Label(state, near, null));
            near.State = SectorState.Mapped;
            StringAssert.Contains("Posag", UiMapText.Label(state, near, null));
            StringAssert.Contains("40", UiMapText.Label(state, near, null));
        }

        [Test]
        public void HintsCard_ListsFittingSectors()
        {
            GameState state = MakeState();
            Sector chamber = state.Labyrinth.Get(TestHelpers.Outer);
            chamber.Location = SectorLocation.MechanismChamber;
            chamber.HasEscapeElement = true;
            state.Clues.Add(new Clue(1, SectorLocation.MechanismChamber, ClueKind.Ring, Sector.BaseId, 3, false));
            StringAssert.Contains("Pasuje 12 stref", UiClueText.About(state, SectorLocation.MechanismChamber));
            foreach (Sector sector in state.Labyrinth.All)
                Assert.AreEqual(sector.Shape.IsInRing(3) && !sector.IsBase, UiMapText.Label(state, sector, null).Contains("Komora?"),
                    $"{sector.Label}: mapa zaznacza dokladnie strefy z karty, takze gdy jest ich duzo");
            state.Clues.Add(new Clue(1, SectorLocation.MechanismChamber, ClueKind.Distance, TestHelpers.Beyond, 1, false));
            string card = UiClueText.About(state, SectorLocation.MechanismChamber);
            StringAssert.Contains("Lezy w trzecim kregu.", card);
            StringAssert.Contains("Pasuja 2 strefy: 3A, 3B", card);
            StringAssert.Contains("Komora?", UiMapText.Label(state, chamber, null));
        }

        private static int Count(GameState state, Color color)
        {
            return MapLines.Build(state, null, null).FindAll(line => line.Color == color).Count;
        }
    }
}
