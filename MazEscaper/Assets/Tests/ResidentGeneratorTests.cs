using System.Linq;
using NUnit.Framework;
using Core;

namespace Tests
{
    public class ResidentGeneratorTests
    {
        private const int MaxPerTrait = 2;

        [Test]
        public void Generate_EveryoneHasOneTraitOfEachKind_UniqueNames()
        {
            var residents = ResidentGeneratorSystem.Generate(5, GameContent.CreatePrototype(), MaxPerTrait, new SeededRandom(7));

            Assert.AreEqual(5, residents.Count);
            Assert.AreEqual(5, residents.Select(r => r.Name).Distinct().Count());
            Assert.IsTrue(residents.All(r => r.Traits.Count == 2 && r.TraitOf(TraitKind.Settlement) != null && r.TraitOf(TraitKind.Labyrinth) != null));
        }

        // Ta sama cecha może się powtórzyć (drugi Wodonosz zostaje, gdy pierwszy idzie), ale nie częściej niż dwa razy.
        [Test]
        public void Generate_TraitsRepeat_ButNotOverLimit()
        {
            var content = GameContent.CreatePrototype();
            bool repeated = false;
            for (int seed = 1; seed <= 200; seed++)
            {
                var residents = ResidentGeneratorSystem.Generate(5, content, MaxPerTrait, new SeededRandom(seed));
                int most = residents.SelectMany(r => r.Traits).GroupBy(t => t.Id).Max(g => g.Count());
                Assert.LessOrEqual(most, MaxPerTrait, "seed " + seed);
                repeated |= residents.GroupBy(r => r.TraitOf(TraitKind.Settlement).Id).Any(g => g.Count() == 2);
            }
            Assert.IsTrue(repeated);
        }

        [Test]
        public void Resident_TwoTraitsOfOneKind_Rejected()
        {
            Assert.Throws<System.ArgumentException>(() =>
                new Resident(0, "Anna", TestHelpers.Trait("farmer"), TestHelpers.Trait("waterbearer")));
        }

        [Test]
        public void Generate_SameSeed_GivesSameResidents()
        {
            var content = GameContent.CreatePrototype();
            var a = ResidentGeneratorSystem.Generate(5, content, MaxPerTrait, new SeededRandom(42));
            var b = ResidentGeneratorSystem.Generate(5, content, MaxPerTrait, new SeededRandom(42));

            for (int i = 0; i < 5; i++)
            {
                Assert.AreEqual(a[i].Name, b[i].Name);
                CollectionAssert.AreEqual(a[i].Traits.Select(t => t.Id), b[i].Traits.Select(t => t.Id));
            }
        }

        [Test]
        public void NewGameState_HasResidentsFromConfig()
        {
            var state = new GameState(new GameConfig(), new SeededRandom(3));

            Assert.AreEqual(state.Config.StartingResidentCount, state.ResidentCount);
            Assert.AreEqual(state.ResidentCount, state.Residents.Count);
        }
    }
}
