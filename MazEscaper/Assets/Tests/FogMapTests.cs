using System.Linq;
using Core;
using NUnit.Framework;
using UI;
using UnityEngine;
using World;

namespace Tests
{
    public class FogMapTests
    {
        private static Labyrinth NewLabyrinth()
        {
            return new GameState(new GameConfig(), new SeededRandom(7), GameContent.CreatePrototype()).Labyrinth;
        }

        private static Color32 At(Color32[] map, Sector sector)
        {
            Vector3 place = LabyrinthSpace.ToWorld(MapGeometry.LabelPoint(sector.Shape));
            int x = (int)((place.x / FogMap.HalfSize + 1) / 2 * FogMap.Size);
            int y = (int)((place.z / FogMap.HalfSize + 1) / 2 * FogMap.Size);
            return map[y * FogMap.Size + x];
        }

        [Test]
        public void Paint_CoversOnlyChosenZones()
        {
            Labyrinth labyrinth = NewLabyrinth();
            Sector chosen = labyrinth.All.Last();
            Color32[] map = new FogMap(labyrinth).Paint(id => id == chosen.Id, id => false);
            Assert.Greater(At(map, chosen).r, 200);
            Assert.AreEqual(0, At(map, chosen).g);
            Assert.AreEqual(0, At(map, labyrinth.Base).r);
        }

        [Test]
        public void Paint_BordersAreBlue()
        {
            Labyrinth labyrinth = NewLabyrinth();
            Color32[] map = new FogMap(labyrinth).Paint(id => true, id => false);
            Assert.AreEqual(0, At(map, labyrinth.All.Last()).b);
            // Całe linie, a nie tylko ich skrzyżowania.
            Assert.Greater(map.Count(pixel => pixel.b > 200), FogMap.Size * 4);
        }

        [Test]
        public void Paint_ClueZoneIsGreenToo()
        {
            Labyrinth labyrinth = NewLabyrinth();
            Sector chosen = labyrinth.All.Last();
            Color32[] map = new FogMap(labyrinth).Paint(id => !labyrinth.Get(id).IsBase, id => id == chosen.Id);
            Assert.Greater(At(map, chosen).g, 200);
            Assert.AreEqual(0, At(map, labyrinth.All.First(sector => sector.Shape.InnerRing == 1)).g);
        }
    }
}
