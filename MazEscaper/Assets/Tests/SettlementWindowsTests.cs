using System.Collections.Generic;
using System.Linq;
using Core;
using NUnit.Framework;
using UI;
using UnityEngine;

namespace Tests
{
    // Okienka osady: zmiany od wieczoru, budynek, Magazyn i Pomoc.
    public class SettlementWindowsTests
    {
        private static GameState DayState(int day = 1)
        {
            GameState state = TestHelpers.MakeState(random: new FakeRandom(), labyrinth: TestHelpers.OpenLabyrinth(), content: GameContent.CreatePrototype());
            state.Phase = Phase.Day;
            state.CurrentDay = day;
            return state;
        }

        private static void StartEvent(GameState state, string id, int startDay, int days = 1)
        {
            state.SettlementEvents.Add(new SettlementEvent(state.Content.FindEvent(id), startDay, days));
        }

        private static void GiveRecipe(GameState state, string itemId)
        {
            foreach (string part in state.Content.FindEquipment(itemId).RecipePartIds)
                state.Parts.Add(part);
            state.Storehouse.Wood.AddResource(50);
            state.Storehouse.Stone.AddResource(50);
        }

        // ---------- co się zmieniło ----------

        [Test]
        public void News_FirstDayAndQuietDay_AreEmpty()
        {
            Assert.IsEmpty(DayNews.Build(DayState()));
            GameState quiet = DayState(5);
            GiveRecipe(quiet, "rope");
            Assert.IsEmpty(DayNews.Build(quiet), "sam Warsztat nie jest nowina");
        }

        [Test]
        public void News_NewAndAnnouncedEvents_NotOldOnes()
        {
            GameState state = DayState(5);
            StartEvent(state, "rats", 5);
            StartEvent(state, "frost", 6);
            StartEvent(state, "drought", 4, 3);
            CollectionAssert.AreEqual(new[] { "rats", "frost" }, DayNews.Build(state).ConvertAll(row => row.IconId));
        }

        [Test]
        public void News_NewStatusOfPerson_NotOneThatEnded()
        {
            GameState state = DayState(5);
            Resident resident = state.Residents[0];
            StatusDefinition hunger = state.Content.FindStatus(StatusIds.Hunger);
            state.RecentStatusChanges.Add(new StatusChange(resident.Id, StatusChangeKind.Granted, hunger));
            Assert.IsEmpty(DayNews.Build(state), "statusu już nie ma");
            resident.Statuses.Add(new ResidentStatus(hunger, null));
            DetailRow row = DayNews.Build(state).Single();
            Assert.IsTrue(row.Portrait.HasValue);
            StringAssert.Contains($"{resident.Name}: Głód", row.Title);
        }

        [Test]
        public void News_WithOtherRows_EndsWithWorkshop()
        {
            GameState state = DayState(5);
            StartEvent(state, "rats", 5);
            GiveRecipe(state, "rope");
            StringAssert.Contains("1 do zrobienia", DayNews.Build(state).Last().Title);
        }

        // ---------- budynek ----------

        [Test]
        public void Building_Station_ShowsYieldThresholdsAndWorker()
        {
            GameState state = DayState();
            TestHelpers.SetTrait(state, 0);
            TestHelpers.SetDice(state, 6);
            TestHelpers.AddDie(state, 0, "farm");
            TestHelpers.AddDie(state, 0, "farm");
            StationYield station = ProductionRules.Station(state, "farm");
            BuildingDetails farm = BuildingDetailsBuilder.Build(state, "farm");
            StringAssert.Contains($"+{station.Total}", farm.Value);
            StringAssert.Contains("12 oczek × 2", farm.ValueNote);
            Assert.AreEqual(state.Config.YieldThresholds.Length, farm.Thresholds.Count);
            Assert.AreEqual("12+", farm.Thresholds.Single(row => row.Current).Pips, "liczy się tylko najwyższy próg");
            StringAssert.Contains("brakuje 6 oczek", farm.Thresholds[2].State);
            Assert.AreEqual(2, farm.Workers.Single().Crew.Dice.Count);
            Assert.IsTrue(farm.Notes.Exists(note => note.Text.Contains("2 drewna")));
        }

        [Test]
        public void Building_EmptyStation_TellsWhatToDo()
        {
            BuildingDetails farm = BuildingDetailsBuilder.Build(DayState(), "farm");
            Assert.IsEmpty(farm.Workers);
            Assert.IsFalse(farm.Thresholds.Exists(row => row.Current));
            Assert.IsTrue(farm.Notes.Exists(note => note.Text.Contains("Przeciągnij")));
        }

        // Każda tabliczka, która otwiera okienko, ma w nim treść i ikony.
        [Test]
        public void Building_EveryPlaceWithWindow_HasContent()
        {
            GameState state = DayState();
            state.Residents[1].Stress = 50;
            foreach (PlaceBadge badge in PlaceBadges.Buildings(state).Where(badge => badge.Action == PlaceAction.Building))
            {
                BuildingDetails details = BuildingDetailsBuilder.Build(state, badge.PlaceId);
                Assert.IsNotEmpty(details.Notes, badge.PlaceId);
                foreach (DetailRow note in details.Notes)
                    Assert.IsNotNull(UiItemIcons.Get(note.IconId), note.IconId);
            }
            Assert.IsNull(BuildingDetailsBuilder.Build(state, "care"), "bez rannych nie ma Opieki");
        }

        [Test]
        public void WindowPlacement_RightSideThenLeft_AlwaysInside()
        {
            var area = new Rect(0, 0, 1000, 600);
            var size = new Vector2(300, 400);
            Assert.AreEqual(new Vector2(210, 100), WindowPlacement.Beside(new Rect(100, 250, 100, 100), size, area, 10));
            Assert.AreEqual(new Vector2(490, 100), WindowPlacement.Beside(new Rect(800, 250, 100, 100), size, area, 10));
            Assert.AreEqual(new Vector2(210, 200), WindowPlacement.Beside(new Rect(100, 550, 100, 100), size, area, 10));
        }

        // ---------- Magazyn ----------

        [Test]
        public void Storage_ListsStocksItemsAndReadyWork()
        {
            GameState state = DayState();
            Assert.AreEqual(4, StorageBuilder.Stocks(state).Count);
            Assert.IsEmpty(StorageBuilder.Items(state));
            TestHelpers.AddUsedItem(state, 1, "rope");
            DetailRow rope = StorageBuilder.Items(state).Single();
            Assert.AreEqual("rope", rope.IconId);
            StringAssert.Contains("użycie", rope.Side);
            GiveRecipe(state, "crowbar");
            StringAssert.Contains(state.Content.FindEquipment("crowbar").Name, StorageBuilder.WorkshopNote(state));
        }

        [Test]
        public void Storage_FewDaysOfFood_IsYellowOrRed()
        {
            GameState state = DayState();
            state.Storehouse.Food.RemoveResource(state.Storehouse.Food.CurrentAmount - ConsumptionRules.NeededFood(state));
            StringAssert.Contains("Starczy na 1 dzień", StorageBuilder.Stocks(state)[0].Note);
        }

        [Test]
        public void ReadyWork_NeedsMaterial_AndNoOrderYet()
        {
            GameState state = DayState();
            GiveRecipe(state, "rope");
            Assert.AreEqual(1, WorkshopCatalog.Ready(state).Count);
            state.WorkshopOrder = WorkshopRules.CreateOrder(state.Content, "rope");
            Assert.IsEmpty(WorkshopCatalog.Ready(state));
            state.WorkshopOrder = null;
            foreach (ResourceType material in new[] { ResourceType.Wood, ResourceType.Stone })
                state.Storehouse.Get(material).RemoveResource(state.Storehouse.Get(material).CurrentAmount);
            Assert.IsEmpty(WorkshopCatalog.Ready(state));
        }

        // ---------- Pomoc i karta osadnika ----------

        [Test]
        public void Help_RulesHaveIconsAndNumbersFromConfig()
        {
            GameState state = DayState();
            List<DetailRow> rules = HelpBuilder.Rules(state);
            foreach (DetailRow rule in rules)
                Assert.IsNotNull(UiItemIcons.Get(rule.IconId), rule.IconId);
            Assert.IsTrue(rules.Exists(rule => rule.Text.Contains($"{state.Config.ConstructionDice} kości")));
        }

        [Test]
        public void StressHint_CountsToNextThreshold()
        {
            GameState state = DayState();
            Resident resident = state.Residents[0];
            resident.Stress = state.Config.StressPipPenaltyMin - 5;
            StringAssert.StartsWith("jeszcze 5%", UiSettlerText.StressHint(state.Config, resident));
            resident.Stress = state.Config.StressFearMin;
            StringAssert.Contains("Strach", UiSettlerText.StressHint(state.Config, resident));
        }
    }
}
