using System.Collections.Generic;
using System.Linq;
using Core;
using NUnit.Framework;
using UI;

namespace Tests
{
    // Treść okien Dziennik, Kartka i Osadnik (GDD 10.1).
    public class JournalTests
    {
        private static GameState Generated(int seed = 1)
        {
            return new GameState(new GameConfig(), new SeededRandom(seed));
        }

        private static Sector FindPage(GameState state)
        {
            Sector landmark = state.Labyrinth.All.First(s => s.Landmark != Landmark.None && !s.IsKnown);
            landmark.State = SectorState.Mapped;
            DiarySystem.Find(state, landmark);
            return landmark;
        }

        [Test]
        public void Goals_Start_NoClues_ExitRingIsKnownFromRules()
        {
            List<GoalCard> goals = JournalBuilder.Goals(Generated());
            Assert.AreEqual(2, goals.Count);
            Assert.AreEqual("Komora", goals[0].Title);
            Assert.IsEmpty(goals[0].Lines);
            StringAssert.Contains("Potrzeba wskazowek", goals[0].Summary);
            Assert.AreEqual("Lezy w trzecim kregu.", goals[1].Lines.Single().Text);
        }

        [Test]
        public void Goals_AfterPage_ShowClueWithSource_ThenPlace()
        {
            GameState state = Generated();
            FindPage(state);
            Clue clue = state.Pages[0].Clue;
            GoalCard card = JournalBuilder.Goals(state)[clue.Goal == SectorLocation.MechanismChamber ? 0 : 1];
            Assert.AreEqual("kartka, dzien 1", card.Lines.Last().Source);
            StringAssert.Contains("Pasuj", card.Summary);
            Assert.IsNull(card.SectorId);

            Sector goal = EscapeRules.Find(state.Labyrinth, clue.Goal);
            goal.State = SectorState.Mapped;
            card = JournalBuilder.Goals(state).Single(c => c.SectorId == goal.Id);
            StringAssert.Contains(goal.Label, card.Lines.Single().Text);
        }

        [Test]
        public void Pages_FoundFirst_RestUnknown()
        {
            GameState state = Generated();
            Sector landmark = FindPage(state);
            List<PageEntry> pages = JournalBuilder.Pages(state);
            Assert.AreEqual(state.Content.Pages.Count, pages.Count);
            Assert.AreEqual(landmark.Landmark, pages[0].Landmark);
            Assert.IsTrue(pages.Skip(1).All(page => !page.IsFound));
        }

        [Test]
        public void Page_NewUntilRead_NamesZoneClueAndCount()
        {
            GameState state = Generated();
            Sector landmark = FindPage(state);
            DiaryPageDetails page = JournalBuilder.Page(state, landmark.Landmark);
            Assert.IsTrue(page.IsNew);
            Assert.AreEqual(landmark.Id, page.SectorId);
            StringAssert.Contains(landmark.Label, page.Zone);
            StringAssert.Contains($"zamiast {state.Pages[0].CandidatesBefore}", page.ClueNote);
            Assert.AreEqual(1, page.Collection.Count(found => found));
            Assert.AreEqual("1 z 5 kartek", page.CountText);

            new ReadPageCommand(landmark.Landmark).Execute(state);
            Assert.IsFalse(JournalBuilder.Page(state, landmark.Landmark).IsNew);
        }

        [Test]
        public void Wishes_OneLinePerPerson_NoPlaceholders()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                GameState state = Generated(seed);
                List<WishLine> lines = JournalBuilder.Wishes(state);
                Assert.AreEqual(state.Residents.Count, lines.Count);
                foreach (Resident resident in state.Residents)
                    StringAssert.DoesNotContain("{", WishWords.Name(resident.Wish) + UiWishText.DescriptionWithPlace(state, resident.Wish));
            }
        }

        [Test]
        public void Tooltips_NameWishAndSituation()
        {
            GameState state = Generated();
            Resident resident = state.Residents[0];
            StringAssert.Contains(WishWords.Name(resident.Wish), UiTooltips.Resident(state, resident));
            string situation = UiSituationText.Tooltip(state.Situation);
            StringAssert.Contains(state.Situation.HarderText, situation);
            StringAssert.Contains(state.Situation.EasierText, situation);
        }

        [Test]
        public void History_OwnEntriesOnly_KeepsLatest()
        {
            GameState state = Generated();
            Resident first = state.Residents[0];
            ChronicleSystem.Add(state, ChronicleKind.DayOff, state.Residents[1]);
            for (int i = 0; i < 4; i++)
                ChronicleSystem.Add(state, ChronicleKind.Mapped, first, (i + 1).ToString());
            List<(int day, string text)> lines = UiHistoryText.Entries(state, first.Id, 3);
            Assert.AreEqual(3, lines.Count);
            Assert.AreEqual((1, $"zmapowana strefa {state.Labyrinth.Get(4).Label}"), lines[2]);
        }

        [Test]
        public void StatusEffects_NameEachEffectOnce()
        {
            GameState state = Generated();
            foreach (StatusDefinition status in state.Content.Statuses)
            {
                string[] parts = UiTooltips.StatusEffects(state, status).Split(new[] { ", " }, System.StringSplitOptions.None);
                CollectionAssert.AllItemsAreUnique(parts, status.Id);
            }
        }

        [Test]
        public void Icons_ExistForSituationsAndEndings()
        {
            foreach (string id in GameContent.CreatePrototype().Situations.Select(s => s.Id).Concat(new[] { "wish", "escape", "closed", "fallen" }))
                Assert.IsNotNull(UiItemIcons.Get(id), id);
        }
    }
}
