using Core;
using NUnit.Framework;
using UI;

namespace Tests
{
    // Wiedza gracza o statusach: nowe statusy pokazywane raz, słownik ukrywa nieznane.
    public class StatusCodexTests
    {
        [Test]
        public void Unknown_ListsStatusesOnResidents_OnceEach_UntilKnown()
        {
            GameState state = TestHelpers.MakeState();
            StatusDefinition hunger = state.Content.FindStatus(StatusIds.Hunger);
            StatusSystem.Grant(state, state.Residents[0], hunger, false);
            StatusSystem.Grant(state, state.Residents[1], hunger, false);
            var codex = new StatusCodex(new InMemoryStatusCodexStore());

            CollectionAssert.AreEqual(new[] { hunger }, StatusDiscoveryRules.Unknown(state, codex));

            codex.MarkKnown(StatusIds.Hunger);
            Assert.IsEmpty(StatusDiscoveryRules.Unknown(state, codex));
        }

        [Test]
        public void Codex_PersistsThroughStore()
        {
            var store = new InMemoryStatusCodexStore();
            new StatusCodex(store).MarkKnown(StatusIds.Conflict);

            Assert.IsTrue(new StatusCodex(store).IsKnown(StatusIds.Conflict));
            Assert.IsFalse(new StatusCodex(store).IsKnown(StatusIds.Hunger));
        }

        [Test]
        public void Glossary_ShowsOnlyKnown_AndCountsTheRest()
        {
            GameState state = TestHelpers.MakeState(content: GameContent.CreatePrototype());
            var codex = new StatusCodex(new InMemoryStatusCodexStore());
            codex.MarkKnown(StatusIds.Hunger);

            string glossary = UiTooltips.StatusGlossary(state, codex);

            StringAssert.Contains("Glod", glossary);
            Assert.IsFalse(glossary.Contains("Strach"));
            StringAssert.Contains($"Nieznane: {state.Content.Statuses.Count - 1}", glossary);
        }

        [Test]
        public void StatusCard_NameWithIconFirst_ThenDescriptionAndRemedy()
        {
            GameState state = TestHelpers.MakeState(content: GameContent.CreatePrototype());
            StatusDefinition fatigue = state.Content.FindStatus(StatusIds.Fatigue);

            string[] lines = UiTooltips.StatusCard(state, fatigue).Split('\n');

            StringAssert.Contains("<b>Zmeczenie</b>", lines[0]);
            StringAssert.Contains("name=\"fatigue\"", lines[0]);
            Assert.AreEqual(fatigue.Description, lines[1]);
            StringAssert.Contains("Jak zdjac", lines[3]);
        }
    }
}
