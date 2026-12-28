using System.Collections.Generic;
using System.Linq;
using Core;
using NUnit.Framework;

namespace Tests
{
    // Sytuacje startowe (GDD 4.11): losowanie i skutek każdej z nich.
    public class SituationTests
    {
        // Pierwsza gra, w której wypadła ta sytuacja, i ta sama gra bez sytuacji.
        private static (GameState with, GameState without) Games(string id)
        {
            for (int seed = 1; seed <= 200; seed++)
            {
                var state = new GameState(new GameConfig(), new SeededRandom(seed));
                if (state.Situation.Id == id)
                    return (state, new GameState(new GameConfig { HasStartingSituation = false }, new SeededRandom(seed)));
            }
            throw new AssertionException("Nie wypadła sytuacja " + id);
        }

        [Test]
        public void NewGame_EverySituationComesUp_RestOfGameUnchanged()
        {
            var seen = new HashSet<string>();
            for (int seed = 1; seed <= 60; seed++)
            {
                var state = new GameState(new GameConfig(), new SeededRandom(seed));
                var plain = new GameState(new GameConfig { HasStartingSituation = false, HasWishes = false }, new SeededRandom(seed));
                seen.Add(state.Situation.Id);
                Assert.IsNull(plain.Situation);
                CollectionAssert.AreEqual(plain.Residents.ConvertAll(r => r.Name), state.Residents.ConvertAll(r => r.Name));
                CollectionAssert.AreEqual(plain.PartKinds, state.PartKinds);
            }
            Assert.AreEqual(GameContent.CreatePrototype().Situations.Count, seen.Count);
        }

        [Test]
        public void BarrenLand_HalvesFarmBonus_MorePartsInSectors()
        {
            (GameState with, GameState without) = Games("barren_land");
            int pips = with.Config.YieldThresholds[1].Pips;
            Assert.AreEqual(ProductionRules.BonusFor(without, "farm", pips) / 2, ProductionRules.BonusFor(with, "farm", pips));
            Assert.AreEqual(ProductionRules.BonusFor(without, "well", pips), ProductionRules.BonusFor(with, "well", pips));

            Sector parts = with.Labyrinth.All.First(s => !s.IsBase && s.LootResource == ResourceType.Parts);
            Assert.AreEqual(without.Labyrinth.Get(parts.Id).LootRemaining + 1, parts.LootRemaining);
            Assert.AreEqual(parts.LootRemaining, parts.PartIds.Count);
        }

        [Test]
        public void ShallowWell_DroughtTwiceAsLikely_CisternHalfPrice()
        {
            (GameState state, GameState without) = Games("shallow_well");
            SettlementEventDefinition drought = state.Content.FindEvent("drought");
            var candidates = new[] { drought };
            Assert.AreEqual(2 * drought.Weight, SettlementEventRules.TotalWeight(candidates, false, state.Situation));
            Assert.AreSame(drought, SettlementEventRules.PickWeighted(candidates, 2 * drought.Weight - 1, false, state.Situation));

            SettlementUpgradeDefinition cistern = state.Content.FindSettlementUpgrade("cistern");
            Assert.AreEqual(cistern.StoneCost / 2, SettlementUpgradeRules.Cost(state, cistern, ResourceType.Stone));
            Assert.AreEqual(cistern.StoneCost, SettlementUpgradeRules.Cost(without, cistern, ResourceType.Stone));

            state.Phase = Phase.Day;
            state.Storehouse.Wood.AddResource(200);
            state.Storehouse.Stone.AddResource(200);
            int stone = state.Storehouse.Stone.CurrentAmount;
            var command = new StartConstructionCommand("cistern");
            command.Execute(state);
            Assert.AreEqual(stone - cistern.StoneCost / 2, state.Storehouse.Stone.CurrentAmount);
            new CancelConstructionCommand().Execute(state);
            Assert.AreEqual(stone, state.Storehouse.Stone.CurrentAmount, "rezygnacja oddaje tyle, ile zabrało");
        }

        [Test]
        public void OldWorkshop_KnowsOneItemItCanMake_SmallStorehouse()
        {
            GameState state = Games("old_workshop").with;
            Assert.AreEqual(1, state.Schematics.Count);
            Assert.AreEqual(SchematicKind.Item, state.Schematics[0].Kind);
            CollectionAssert.IsSubsetOf(state.Content.FindEquipment(state.Schematics[0].Id).RecipePartIds, state.PartKinds);
            Assert.AreEqual((120, 120), (state.Storehouse.Food.Capacity, state.Storehouse.Water.Capacity));
        }

        [Test]
        public void FullPantry_MoreSupplies_TwoDaysLess()
        {
            (GameState state, GameState without) = Games("full_pantry");
            Assert.AreEqual((120, 120), (state.Storehouse.Food.CurrentAmount, state.Storehouse.Water.CurrentAmount));
            Assert.AreEqual(without.ClosingDaysLeft - 2, state.ClosingDaysLeft);
            Assert.AreEqual(state.ClosingDaysLeft, SituationRules.ClosingDays(state));
        }

        [Test]
        public void SaveAndLoad_KeepsSituation()
        {
            foreach (string id in GameContent.CreatePrototype().Situations.Select(s => s.Id))
            {
                GameState state = Games(id).with;
                GameState loaded = SaveMapper.ToState(SaveMapper.ToData(state), state.Content);
                Assert.AreEqual(id, loaded.Situation.Id);
                Assert.AreEqual(state.Storehouse.Food.Capacity, loaded.Storehouse.Food.Capacity);
                Assert.AreEqual(state.Schematics.Count, loaded.Schematics.Count);
                Assert.AreEqual(state.ClosingDaysLeft, loaded.ClosingDaysLeft);
            }
        }
    }
}
