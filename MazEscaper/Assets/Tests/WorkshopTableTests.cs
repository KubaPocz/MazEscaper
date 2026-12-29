using System.Linq;
using Core;
using NUnit.Framework;
using UI;
using UnityEngine;

namespace Tests
{
    // Warsztat jako stół (próba): co leży luzem, co jest odłożone, karty i rysunki kredą.
    public class WorkshopTableTests
    {
        private static GameState DayState(params string[] parts)
        {
            GameState state = TestHelpers.MakeState(labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Day;
            state.Storehouse.Wood.AddResource(50);
            state.Storehouse.Stone.AddResource(50);
            foreach (string part in parts)
                state.Parts.Add(part);
            return state;
        }

        private static WorkshopDraft Draft(GameState state, string itemId)
        {
            var draft = new WorkshopDraft();
            draft.Start(state, new WorkshopEntry(WorkshopEntryKind.Item, itemId));
            return draft;
        }

        [Test]
        public void Loose_WithoutRecipeAndUpgrades()
        {
            GameState state = DayState("wire", "wire", "hook", "cloth");
            WorkshopDraft draft = Draft(state, "rope");
            Assert.AreEqual((1, 0, 1), (WorkshopTableParts.Loose(state, draft, "wire"), WorkshopTableParts.Loose(state, draft, "hook"), WorkshopTableParts.Loose(state, draft, "cloth")));
            draft.ToggleUpgrade(state, "cloth");
            Assert.AreEqual(0, WorkshopTableParts.Loose(state, draft, "cloth"));
        }

        [Test]
        public void Recipe_OwnedPartIsPutAside_EvenWhenOtherIsMissing()
        {
            GameState state = DayState("wire");
            WorkshopDraft draft = Draft(state, "rope");
            Assert.IsTrue(WorkshopTableParts.InRecipe(state, draft, "wire"));
            Assert.IsFalse(WorkshopTableParts.InRecipe(state, draft, "hook"));
            Assert.AreEqual((0, 0), (WorkshopTableParts.Loose(state, draft, "wire"), WorkshopTableParts.Loose(state, draft, "hook")));
        }

        [Test]
        public void Slots_FollowChosenPerson_AndExtraUpgradeGoesBack()
        {
            GameState state = DayState("wire", "hook", "cloth", "strap");
            foreach (int id in state.Residents.Select(resident => resident.Id).ToList())
                TestHelpers.SetTrait(state, id, "farmer");
            TestHelpers.SetTrait(state, 0, "handyman");
            WorkshopDraft draft = Draft(state, "rope");
            WorkshopTableParts.ChooseCrafter(state, draft, 0);
            Assert.AreEqual(2, WorkshopTableParts.Slots(state, draft));
            Assert.AreEqual($"daje {state.Residents[0].Name}", WorkshopTableParts.SlotSource(state, draft, 1));
            Assert.AreEqual($"{state.Residents[0].Name} zmieści 2 ulepszenia, reszta po 1", WorkshopTableParts.SlotsByPerson(state, draft));
            draft.ToggleUpgrade(state, "cloth");
            draft.ToggleUpgrade(state, "strap");
            Assert.AreEqual(2, draft.Upgrades.Count);

            WorkshopTableParts.ChooseCrafter(state, draft, 1);
            Assert.AreEqual((1, 1, 1), (WorkshopTableParts.Slots(state, draft), draft.Upgrades.Count, draft.Crafter(state).Value));
            Assert.AreEqual(1, WorkshopTableParts.Loose(state, draft, "strap"));
        }

        [Test]
        public void Slots_NoneWhenRecipeIsMissing()
        {
            GameState state = DayState("wire");
            Assert.AreEqual(0, WorkshopTableParts.Slots(state, Draft(state, "rope")));
        }

        [Test]
        public void Cards_AllItems_ReadyFirst()
        {
            GameState state = DayState("wire", "hook");
            var cards = WorkshopTableParts.Cards(state, Draft(state, "rope"));
            Assert.AreEqual(state.Content.Equipment.Count, cards.Count);
            Assert.AreEqual(("rope", true, true), (cards[0].Key, cards[0].Enabled, cards[0].Selected));
            Assert.AreEqual(1, cards.Count(card => card.Enabled));
        }

        [Test]
        public void Chalk_EveryPartAndItemHasDrawing()
        {
            GameState state = DayState();
            foreach (string id in state.Content.Parts.Select(part => part.Id).Concat(state.Content.Equipment.Select(item => item.Id)).Append("slot"))
                Assert.IsNotNull(Resources.Load<Texture2D>("Chalk/" + id), id);
        }
    }
}
