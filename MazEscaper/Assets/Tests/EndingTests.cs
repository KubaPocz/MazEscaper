using System.Collections.Generic;
using System.Linq;
using Core;
using NUnit.Framework;
using UI;

namespace Tests
{
    // Ekran końca gry (GDD 8.3) i odkrycia ze wszystkich gier.
    public class EndingTests
    {
        private static GameState Ended(GameOutcome outcome, int day = 20, int seed = 1)
        {
            var state = new GameState(new GameConfig(), new SeededRandom(seed)) { CurrentDay = day, Outcome = outcome };
            return state;
        }

        private static EndingDetails Build(GameState state)
        {
            var codex = new DiscoveryCodex(new InMemoryKnownIdsStore());
            codex.Record(state);
            return EndingBuilder.Build(state, codex);
        }

        [Test]
        public void Title_DependsOnOutcome()
        {
            Assert.AreEqual("Ucieczka w 20. dniu", Build(Ended(GameOutcome.Escaped)).Title);
            Assert.AreEqual("Labirynt sie zamknal", Build(Ended(GameOutcome.LabyrinthClosed)).Title);
            Assert.AreEqual("Osada opustoszala", Build(Ended(GameOutcome.AllDead)).Title);
        }

        [Test]
        public void Lost_SaysWhereChamberAndExitWere()
        {
            GameState state = Ended(GameOutcome.LabyrinthClosed);
            string subtitle = Build(state).Subtitle;
            StringAssert.Contains(EscapeRules.Find(state.Labyrinth, SectorLocation.MechanismChamber).Label, subtitle);
            StringAssert.Contains(EscapeRules.Find(state.Labyrinth, SectorLocation.Exit).Label, subtitle);
        }

        [Test]
        public void Timeline_KeepsEnd_LabelsOnOneSideNeverOverlap()
        {
            GameState state = Ended(GameOutcome.LabyrinthClosed, 12);
            for (int day = 1; day <= 12; day++)
            {
                state.Chronicle.Add(new ChronicleEntry(day, day % 2 == 0 ? ChronicleKind.FoodShortage : ChronicleKind.WaterShortage));
                state.Fallen.Add(new FallenResident(100 + day, "Ktos", day, "Rana"));
            }
            List<TimelineMark> marks = TimelineBuilder.Build(state);
            Assert.IsTrue(marks.Any(mark => mark.Text == "Koniec"));
            foreach (bool above in new[] { true, false })
            {
                List<TimelineMark> side = marks.Where(mark => mark.IsAbove == above).ToList();
                for (int i = 1; i < side.Count; i++)
                    Assert.GreaterOrEqual(side[i].Position - side[i - 1].Position, 0.115f - 0.001f);
            }
            Assert.IsTrue(marks.All(mark => mark.Position >= 0f && mark.Position <= 1f));
        }

        [Test]
        public void People_LivingAndDead_EachHasText()
        {
            foreach (GameOutcome outcome in new[] { GameOutcome.Escaped, GameOutcome.LabyrinthClosed })
            {
                GameState state = Ended(outcome);
                Resident dead = state.Residents[1];
                state.Residents.Remove(dead);
                state.Fallen.Add(new FallenResident(dead.Id, dead.Name, 9, "Glod"));
                List<EpilogueCard> people = Build(state).People;
                Assert.AreEqual(5, people.Count);
                Assert.IsTrue(people.All(card => card.Text.Length > 0 && !card.Text.Contains("{")));
                EpilogueCard fallen = people.Single(card => card.Name == dead.Name);
                Assert.AreEqual("nie zyje, dzien 9", fallen.Badge);
                Assert.AreEqual(EndingTone.Danger, fallen.Tone);
            }
        }

        [Test]
        public void People_EveryWishHasOwnEndingBothWays()
        {
            GameState state = Ended(GameOutcome.Escaped);
            foreach (GameOutcome outcome in new[] { GameOutcome.Escaped, GameOutcome.LabyrinthClosed })
            {
                var texts = new HashSet<string>();
                foreach (WishDefinition wish in state.Content.Wishes)
                {
                    Resident resident = state.Residents[0];
                    resident.Wish = new ResidentWish(wish, Landmark.Statue, wish.Count);
                    state.Outcome = outcome;
                    Assert.IsTrue(texts.Add(Build(state).People[0].Text), wish.Id);
                    Assert.AreEqual("pragnienie", Build(state).People[0].Badge);
                }
            }
        }

        [Test]
        public void Numbers_CountZonesWithoutSettlement_AndShortageDaysOnce()
        {
            GameState state = Ended(GameOutcome.LabyrinthClosed);
            state.Chronicle.Add(new ChronicleEntry(5, ChronicleKind.FoodShortage));
            state.Chronicle.Add(new ChronicleEntry(5, ChronicleKind.WaterShortage));
            EndingDetails details = Build(state);
            Assert.AreEqual("0 z 24", details.Numbers[0].Value);
            Assert.AreEqual("1", details.Numbers.Last().Value);
            StringAssert.Contains("dzien 5", details.Lessons);
        }

        [Test]
        public void Codex_CollectsAcrossGames()
        {
            var store = new InMemoryKnownIdsStore();
            GameState first = Ended(GameOutcome.LabyrinthClosed);
            first.Chronicle.Add(new ChronicleEntry(3, ChronicleKind.ItemMade, 1, "rope"));
            new DiscoveryCodex(store).Record(first);

            GameState second = Ended(GameOutcome.Escaped, 20, 2);
            var codex = new DiscoveryCodex(store);
            codex.Record(second);
            Assert.IsTrue(codex.IsKnown(DiscoveryKind.Item, "rope"));
            Assert.IsTrue(codex.IsKnown(DiscoveryKind.Situation, first.Situation.Id));
            Assert.IsTrue(codex.IsKnown(DiscoveryKind.Situation, second.Situation.Id));
            StringAssert.Contains($"gotowe 1 z {second.Content.Equipment.Count}", EndingBuilder.Build(second, codex).Lessons);
        }

        [Test]
        public void Map_RevealsCopy_RealStateStaysHidden()
        {
            GameState state = Ended(GameOutcome.LabyrinthClosed);
            GameState revealed = EndingMap.Revealed(state);
            Assert.IsTrue(revealed.Labyrinth.All.All(sector => sector.IsKnown));
            Assert.IsFalse(state.Labyrinth.All.All(sector => sector.IsKnown));
        }
    }
}
