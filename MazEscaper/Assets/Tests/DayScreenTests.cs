using System.Collections.Generic;
using System.Linq;
using Core;
using NUnit.Framework;
using UI;
using UnityEngine;

namespace Tests
{
    // Ekran osady: które karty widać i co mówią, szczegóły stanowiska, księga wieczoru i raport.
    public class DayScreenTests
    {
        private static GameState DayState(IRandom random = null)
        {
            GameState state = TestHelpers.MakeState(random: random ?? new FakeRandom(), labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Day;
            return state;
        }

        private static void StartEvent(GameState state, string id, int startDay, int days = 1)
        {
            state.SettlementEvents.Add(new SettlementEvent(state.Content.FindEvent(id), startDay, days));
        }

        private static DayCard Card(GameState state, string iconId)
        {
            return UiDayCards.Build(state).Find(card => card.IconId == iconId);
        }

        // ---------- karty ----------

        [Test]
        public void QuietDay_WithoutStress_HasNoCards()
        {
            Assert.IsEmpty(UiDayCards.Build(DayState()));
        }

        [Test]
        public void Stress_ShowsCampfireAndTalk()
        {
            GameState state = DayState();
            state.Residents[1].Stress = 40;
            DayCard campfire = Card(state, "campfire");
            Assert.AreEqual("campfire", campfire.TargetId);
            Assert.IsTrue(campfire.HasRoom);
            StringAssert.Contains("-15% stresu", campfire.Effect);
            DayCard talk = Card(state, "talk");
            Assert.AreEqual("4+", talk.SlotLabel);
            StringAssert.Contains(state.Residents[1].Name, talk.Effect);
        }

        [Test]
        public void Campfire_WithoutWood_IsBlockedAndSaysWhatIsMissing()
        {
            GameState state = DayState();
            state.Residents[0].Stress = 40;
            state.Storehouse.Wood.RemoveResource(state.Storehouse.Wood.CurrentAmount - 2);
            DayCard campfire = Card(state, "campfire");
            Assert.IsTrue(campfire.Blocked);
            StringAssert.Contains("Potrzeba 4 drewna, wolne 2", campfire.Detail);
        }

        // Karta Szczurów przyjmuje kość i liczy stratę z dzisiejszego zapasu: 100 - 20 zjedzone = 80, czyli 8 zamiast 16.
        [Test]
        public void Rats_CardTakesDieAndShowsLossInFood()
        {
            GameState state = DayState();
            state.Storehouse.Food.AddResource(20);
            StartEvent(state, "rats", state.CurrentDay);
            DayCard rats = Card(state, "rats");
            Assert.AreEqual("catch_rats", rats.TargetId);
            Assert.AreEqual(CardTone.Warning, rats.Tone);
            StringAssert.Contains("strata 8 zamiast 16", rats.Effect);
        }

        [Test]
        public void Frost_IsInfoCard_AndCampfireHasOwnCard()
        {
            GameState state = DayState();
            StartEvent(state, "frost", state.CurrentDay);
            Assert.IsNull(Card(state, "frost").TargetId);
            Assert.IsNotNull(Card(state, "campfire"));
        }

        [Test]
        public void ProtectedEvent_ShowsUpgradeInsteadOfSlot()
        {
            GameState state = DayState();
            StartEvent(state, "rats", state.CurrentDay);
            state.SettlementUpgrades.Add("granary");
            DayCard rats = Card(state, "rats");
            Assert.IsNull(rats.TargetId);
            Assert.AreEqual(CardTone.Good, rats.Tone);
            StringAssert.Contains("Spichlerz", rats.Detail);
        }

        [Test]
        public void AnnouncedEvent_IsTomorrowCard()
        {
            GameState state = DayState();
            StartEvent(state, "drought", state.CurrentDay + 1, 2);
            StringAssert.StartsWith("Jutro", Card(state, "drought").Title);
        }

        [Test]
        public void Build_ShowsProgressUntilReady()
        {
            GameState state = DayState();
            state.Construction = new Construction("granary", 2);
            StringAssert.Contains("jeszcze 1 kosc", Card(state, "build").Effect);
            TestHelpers.Assign(state, 0, "build");
            StringAssert.Contains("gotowe dzis wieczorem", Card(state, "build").Effect);
        }

        // Każda kość położona na czynności musi mieć kartę, inaczej zniknęłaby z ekranu.
        [Test]
        public void EveryActionExceptWorkshop_WithDie_HasCard()
        {
            GameState state = DayState();
            state.Construction = new Construction("granary");
            foreach (string id in new[] { "rats", "poisoning", "drought" })
                StartEvent(state, id, state.CurrentDay);
            foreach (ActionDefinition action in state.Content.Actions)
            {
                if (action.Kind == ActionKind.Workshop)
                    continue;
                state.Assignments.Clear();
                state.Assignments.Add(0, 0, action.Id);
                Assert.IsTrue(UiDayCards.Build(state).Exists(card => card.TargetId == action.Id), action.Id);
            }
        }

        [Test]
        public void EveryCardHasIcon()
        {
            GameContent content = GameContent.CreatePrototype();
            foreach (SettlementEventDefinition definition in content.Events)
                Assert.IsNotNull(UiItemIcons.Get(definition.Id), definition.Id);
            foreach (string id in new[] { "campfire", "talk", "care", "build" })
                Assert.IsNotNull(UiItemIcons.Get(id), id);
        }

        // ---------- szczegóły stanowiska ----------

        [Test]
        public void StationDetails_ShowThresholdUpkeepAndDeposit()
        {
            GameState state = DayState();
            string farm = UiStationText.Details(state, state.Content.FindPosition("farm"));
            StringAssert.Contains("0 oczek, 6 do +2", farm);
            StringAssert.Contains("zuzyje 2 drewna", farm);
            string quarry = UiStationText.Details(state, state.Content.FindPosition("quarry"));
            StringAssert.Contains($"zloze: {state.Config.DepositStart}", quarry);
            state.Deposits.Set("quarry", 1);
            TestHelpers.Assign(state, 0, "quarry");
            StringAssert.Contains("zloze: 1, dzis sie skonczy", UiStationText.Details(state, state.Content.FindPosition("quarry")));
            state.Deposits.Set("quarry", 0);
            StringAssert.Contains("zloze puste: 50% plonu", UiStationText.Details(state, state.Content.FindPosition("quarry")));
        }

        // ---------- księga i raport ----------

        // Suma wpisów zgadza się z magazynem także po wielu wieczorach z wydarzeniami i pracą.
        [Test]
        public void Ledger_EntriesExplainWholeChange()
        {
            GameState state = DayState();
            foreach (string id in new[] { "rats", "frost" })
                StartEvent(state, id, state.CurrentDay);
            state.Storehouse.Food.AddResource(100);
            TestHelpers.Assign(state, 0, "farm");
            TestHelpers.Assign(state, 1, "well");
            TestHelpers.Assign(state, 2, "lumber");
            TestHelpers.Assign(state, 3, "campfire");
            var before = EveningLedger.Resources.ToDictionary(type => type, type => state.Storehouse.Get(type).CurrentAmount);
            PhaseSystem.NextPhase(state);
            foreach (ResourceType type in EveningLedger.Resources)
            {
                Assert.AreEqual(before[type], state.EveningLedger.Before(type), type.ToString());
                Assert.AreEqual(state.Storehouse.Get(type).CurrentAmount, state.EveningLedger.After(type), type.ToString());
            }
            Assert.IsFalse(state.EveningLedger.Entries.Any(entry => entry.Kind == LedgerKind.Workshop), "nikt nie był w Warsztacie");
            Assert.IsTrue(state.EveningLedger.EntriesOf(ResourceType.Food).Exists(entry => entry.Kind == LedgerKind.Event && entry.SourceId == "rats"));
            Assert.IsTrue(state.EveningLedger.EntriesOf(ResourceType.Wood).Exists(entry => entry.Kind == LedgerKind.Action && entry.Amount == -4));
        }

        [Test]
        public void Ledger_OverflowOfWood_CountsRoomFreedByUpkeep()
        {
            GameState state = DayState();
            state.Storehouse.Wood.AddResource(100000);
            TestHelpers.Assign(state, 0, "farm");
            TestHelpers.Assign(state, 1, "lumber");
            PhaseSystem.NextPhase(state);
            Assert.AreEqual(state.Storehouse.Wood.Capacity, state.EveningLedger.After(ResourceType.Wood));
            Assert.AreEqual(-state.EveningReport.LostWood,
                state.EveningLedger.EntriesOf(ResourceType.Wood).Find(entry => entry.Kind == LedgerKind.Overflow).Amount);
        }

        [Test]
        public void Ledger_SurvivesSave()
        {
            GameState state = DayState(new SeededRandom(1));
            TestHelpers.Assign(state, 0, "farm");
            PhaseSystem.NextPhase(state);
            string json = JsonUtility.ToJson(SaveMapper.ToData(state));
            GameState loaded = SaveMapper.ToState(JsonUtility.FromJson<SaveData>(json), GameContent.CreatePrototype());
            CollectionAssert.AreEqual(Lines(state), Lines(loaded));
            Assert.AreEqual(UiEveningReportText.LedgerBalance(state.EveningLedger, ResourceType.Food),
                UiEveningReportText.LedgerBalance(loaded.EveningLedger, ResourceType.Food));
        }

        private static List<string> Lines(GameState state)
        {
            return state.EveningLedger.Entries.Select(entry => entry.Resource + UiEveningReportText.EntryName(state, entry) + entry.Amount).ToList();
        }

        // Komu zmienił się tylko stres i tak samo, ten jest w jednej linii; odpoczywający ma własną.
        [Test]
        public void ReportPeople_GroupsSameChanges()
        {
            GameState state = DayState();
            foreach (Resident resident in state.Residents)
                resident.Stress = 60;
            TestHelpers.Assign(state, 0, AssignmentPlan.RestId);
            PhaseSystem.NextPhase(state);
            List<DetailRow> people = UiEveningReportText.People(state);
            Assert.AreEqual(2, people.Count);
            CollectionAssert.Contains(people.ConvertAll(row => row.Title), UiText.Listed(state.Residents.Skip(1).Select(resident => resident.Name).ToList()));
            CollectionAssert.Contains(people.ConvertAll(row => row.Title), state.Residents[0].Name);
        }

        [Test]
        public void ReportTomorrow_TellsHowToPrepare()
        {
            GameState state = DayState();
            StartEvent(state, "frost", state.CurrentDay + 1);
            StringAssert.Contains("Ognisko (dowolna kosc i 4 drewna)", UiEveningReportText.Tomorrow(state)[0].Text);
        }
    }
}
