using System;
using NUnit.Framework;
using Core;

namespace Tests
{
    public class GameContentTests
    {
        private static TraitDefinition Trait(string id) =>
            new TraitDefinition(id, "Cecha " + id, TraitDomain.Production);

        private static PositionDefinition Position(string id) =>
            new PositionDefinition(id, "Stanowisko " + id, ResourceType.Food, 6);

        private static GameContent Make(TraitDefinition[] traits = null, PositionDefinition[] positions = null, string[] names = null)
        {
            return new GameContent(
                traits ?? new[] { Trait("a"), Trait("b") },
                positions ?? new[] { Position("farm"), Position("well") },
                names ?? new[] { "Anna", "Marek" });
        }

        [Test]
        public void CreatePrototype_IsValid()
        {
            Assert.DoesNotThrow(() => GameContent.CreatePrototype());
        }

        [Test]
        public void Constructor_ValidContent_FindsByIdAndReturnsNullForUnknown()
        {
            var content = Make();

            Assert.AreEqual("b", content.FindTrait("b").Id);
            Assert.AreEqual("well", content.FindPosition("well").Id);
            Assert.IsNull(content.FindTrait("x"));
            Assert.IsNull(content.FindPosition("x"));
        }

        [Test]
        public void Constructor_DuplicateTraitId_Throws()
        {
            Assert.Throws<ArgumentException>(() => Make(traits: new[] { Trait("a"), Trait("a") }));
        }

        [Test]
        public void Constructor_DuplicatePositionId_Throws()
        {
            Assert.Throws<ArgumentException>(() => Make(positions: new[] { Position("farm"), Position("farm") }));
        }

        [Test]
        public void Constructor_PositionUsingRestId_Throws()
        {
            Assert.Throws<ArgumentException>(() => Make(positions: new[] { Position(AssignmentPlan.RestId) }));
        }

        [TestCase("")]
        [TestCase("   ")]
        [TestCase(null)]
        public void Constructor_EmptyId_Throws(string id)
        {
            Assert.Throws<ArgumentException>(() => Make(traits: new[] { Trait(id) }));
            Assert.Throws<ArgumentException>(() => Make(positions: new[] { Position(id) }));
        }

        [Test]
        public void Constructor_NullEntryOrEmptyName_Throws()
        {
            Assert.Throws<ArgumentException>(() => Make(traits: new TraitDefinition[] { null }));
            Assert.Throws<ArgumentException>(() => Make(positions: new PositionDefinition[] { null }));
            Assert.Throws<ArgumentException>(() => Make(names: new[] { "Anna", "" }));
        }

        [Test]
        public void Constructor_DuplicateOrEmptyStatusId_Throws()
        {
            var status = new StatusDefinition("cold", "Przeziebienie", true);
            Assert.Throws<ArgumentException>(() => new GameContent(new[] { Trait("a") }, new[] { Position("farm") },
                new[] { "Anna" }, new[] { status, status }));
            Assert.Throws<ArgumentException>(() => new GameContent(new[] { Trait("a") }, new[] { Position("farm") },
                new[] { "Anna" }, new[] { new StatusDefinition("", "x", true) }));
        }

        [Test]
        public void FindStatus_PrototypeHasHungerAndThirst()
        {
            var content = GameContent.CreatePrototype();

            Assert.AreEqual(StatusIds.Hunger, content.FindStatus(StatusIds.Hunger).Id);
            Assert.AreEqual(StatusIds.Thirst, content.FindStatus(StatusIds.Thirst).Id);
            Assert.IsNull(content.FindStatus("x"));
        }

        [Test]
        public void Constructor_UnknownRiskStatusOrBlockedPosition_Throws()
        {
            Assert.Throws<ArgumentException>(() => new GameContent(new[] { Trait("a") },
                new[] { new PositionDefinition("farm", "Uprawa", ResourceType.Food, 6, "burn") }, new[] { "Anna" }));
            Assert.Throws<ArgumentException>(() => new GameContent(new[] { Trait("a") }, new[] { Position("farm") },
                new[] { "Anna" }, new[] { new StatusDefinition("burn", "Oparzenie", true, blockedPositionIds: new[] { "kitchen" }) }));
        }

        [TestCase(2, 1)]
        [TestCase(null, 2)]
        public void StatusDefinition_InvalidDurationRange_Throws(int? min, int? max)
        {
            Assert.Throws<ArgumentException>(() => new StatusDefinition("x", "x", true, durationDays: min, durationMaxDays: max));
        }

        [Test]
        public void CreatePrototype_HasAllStatusesUsedByCode()
        {
            var content = GameContent.CreatePrototype();
            foreach (string id in StatusIds.UsedByCode)
                Assert.IsNotNull(content.FindStatus(id), id);
        }

        [Test]
        public void Constructor_NullList_Throws()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new GameContent(null, new[] { Position("farm") }, new[] { "Anna" }));
        }
    }
}
