using System.Collections.Generic;
using System.Linq;
using Core;
using NUnit.Framework;
using UI;
using UnityEngine;

namespace Tests
{
    // Panel wyprawy: szkic ekipy układany przeciąganiem, kto co niesie, co widać na liście osadników i teksty drogi.
    public class ExpeditionPanelTests
    {
        private const int Near = TestHelpers.Near;

        private readonly List<GameObject> created = new List<GameObject>();

        [TearDown]
        public void Clean()
        {
            foreach (GameObject item in created)
                Object.DestroyImmediate(item);
            created.Clear();
        }

        private static GameState EveningState()
        {
            GameState state = TestHelpers.MakeState(random: new FakeRandom(),
                content: TestHelpers.WoundContent("fork", "trap"), labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Evening;
            return state;
        }

        private (ExpeditionDraft draft, LabyrinthSelection selection) MakeDraft(GameState state)
        {
            var holder = new GameObject("draft");
            created.Add(holder);
            var selection = holder.AddComponent<LabyrinthSelection>();
            var draft = holder.AddComponent<ExpeditionDraft>();
            var fields = new UnityEditor.SerializedObject(draft);
            fields.FindProperty("selection").objectReferenceValue = selection;
            fields.ApplyModifiedPropertiesWithoutUndo();
            selection.Render(state);
            draft.Render(state);
            return (draft, selection);
        }

        private (ExpeditionDraft draft, LabyrinthSelection selection) OpenDraft(GameState state)
        {
            (ExpeditionDraft draft, LabyrinthSelection selection) = MakeDraft(state);
            selection.Select(Near);
            draft.Open();
            return (draft, selection);
        }

        private static Expedition Depart(GameState state, ExpeditionPlan plan)
        {
            var command = new PlanExpeditionCommand(plan);
            command.Execute(state);
            PhaseSystem.NextPhase(state);
            return command.Expedition;
        }

        // ---------- szkic ekipy ----------

        [Test]
        public void Draft_SlotsFillInOrderAndStopAtMax()
        {
            var draft = new CrewDraft();
            for (int id = 0; id < 6; id++)
                draft.Put(id, null, 4);
            draft.Put(1, null, 4);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, draft.Members);
        }

        [Test]
        public void Draft_PersonDroppedOnAnother_TakesPlaceAndItem()
        {
            GameState state = EveningState();
            EquipmentItem rope = TestHelpers.AddItem(state, "rope");
            var draft = new CrewDraft();
            draft.Put(0, null, 4);
            draft.Put(1, null, 4);
            draft.Give(rope, 0);
            draft.Put(2, 0, 4);
            CollectionAssert.AreEqual(new[] { 2, 1 }, draft.Members);
            Assert.AreSame(rope, draft.ItemsOf(2).Single());
        }

        [Test]
        public void Draft_OneItemPerPerson_StrapIsExtra()
        {
            GameState state = EveningState();
            EquipmentItem rope = TestHelpers.AddItem(state, "rope");
            EquipmentItem crowbar = TestHelpers.AddItem(state, "crowbar");
            EquipmentItem strapped = TestHelpers.AddItem(state, "lantern", "strap");
            Assert.IsFalse(strapped.NeedsCrewSlot);
            var draft = new CrewDraft();
            draft.Put(0, null, 4);
            draft.Give(rope, 0);
            draft.Give(strapped, 0);
            Assert.AreEqual(2, draft.ItemsOf(0).Count);
            Assert.IsNull(draft.FreeCarrier(crowbar, draft.Members), "rece zajete");
            draft.Give(crowbar, 0);
            CollectionAssert.AreEquivalent(new[] { strapped, crowbar }, draft.ItemsOf(0), "nowy przedmiot zastepuje stary");
            Assert.IsFalse(draft.IsPacked(rope.Id));
        }

        [Test]
        public void Draft_RemovedPerson_LeavesItemInSettlement()
        {
            GameState state = EveningState();
            EquipmentItem rope = TestHelpers.AddItem(state, "rope");
            var draft = new CrewDraft();
            draft.Put(0, null, 4);
            draft.Give(rope, 0);
            draft.Remove(0);
            Assert.IsEmpty(draft.Members);
            Assert.IsFalse(draft.IsPacked(rope.Id));
        }

        // Zasady gry nie wiedzą, kto co niesie, więc musi to przetrwać w kolejności planu.
        [Test]
        public void SentCrew_CarriesWhatItWasGiven_AlsoAfterCancel()
        {
            GameState state = EveningState();
            EquipmentItem rope = TestHelpers.AddItem(state, "rope");
            EquipmentItem crowbar = TestHelpers.AddItem(state, "crowbar");
            var draft = new CrewDraft();
            foreach (int id in new[] { 0, 1, 2 })
                draft.Put(id, null, 4);
            draft.Give(crowbar, 2);
            draft.Give(rope, 1);
            Expedition expedition = Depart(state, draft.ToPlan(MissionType.Mapping, Near, draft.Members));

            EquipmentItem Carried(int id) => CrewLoads.Of(expedition.MemberIds, expedition.Items, id).SingleOrDefault();
            Assert.IsNull(Carried(0));
            Assert.AreSame(rope, Carried(1));
            Assert.AreSame(crowbar, Carried(2));

            var restored = new CrewDraft();
            restored.Load(expedition, true);
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, restored.Members);
            Assert.AreSame(crowbar, restored.ItemsOf(2).Single());
        }

        // ---------- panel ----------

        [Test]
        public void Panel_OpensForSelectedZone_ClosesWithoutIt()
        {
            GameState state = EveningState();
            (ExpeditionDraft draft, LabyrinthSelection selection) = MakeDraft(state);
            draft.Open();
            Assert.IsFalse(draft.IsOpen, "bez strefy nie ma czego planowac");
            selection.Select(Near);
            draft.Open();
            Assert.AreEqual(Near, draft.Target.Id);
            selection.Select(null);
            draft.Render(state);
            Assert.IsNull(draft.Target);
        }

        [Test]
        public void Panel_InDayIsReadOnly()
        {
            GameState state = EveningState();
            state.Phase = Phase.Day;
            (ExpeditionDraft draft, _) = OpenDraft(state);
            draft.Put(0, null);
            Assert.IsEmpty(draft.Members);
        }

        [Test]
        public void Panel_WoundedDropsOutOfDraft()
        {
            GameState state = EveningState();
            (ExpeditionDraft draft, _) = OpenDraft(state);
            draft.Put(0, null);
            draft.Put(1, null);
            state.Residents[0].Statuses.Add(new ResidentStatus(state.Content.FindStatus(StatusIds.SevereWound), null));
            draft.Render(state);
            CollectionAssert.AreEqual(new[] { state.Residents[1].Id }, draft.Members);
            draft.Put(0, null);
            Assert.AreEqual(1, draft.Members.Count, "ranny nie wejdzie do ekipy");
        }

        [Test]
        public void Panel_SummaryShowsSuppliesWithHeldPerson()
        {
            GameState state = EveningState();
            (ExpeditionDraft draft, _) = OpenDraft(state);
            draft.Put(0, null);
            string text = UiExpeditionPlanText.Summary(ExpeditionRules.Estimate(state, draft.Plan()), ExpeditionRules.Estimate(state, draft.PlanWith(1)));
            StringAssert.Contains($"{state.Config.ExpeditionFoodPerPersonPerDay} > {2 * state.Config.ExpeditionFoodPerPersonPerDay}", text);
        }

        [Test]
        public void List_CrewInDraftLooksAway_OthersCanJoin()
        {
            GameState state = EveningState();
            (ExpeditionDraft draft, _) = OpenDraft(state);
            draft.Put(0, null);
            state.Residents[2].Statuses.Add(new ResidentStatus(state.Content.FindStatus(StatusIds.SevereWound), null));
            List<SettlerRow> rows = SettlerRowBuilder.Build(state, draft);
            StringAssert.Contains(state.Labyrinth.LabelOf(Near), rows[0].AwayZone);
            Assert.IsTrue(rows[1].CanJoinCrew);
            Assert.IsFalse(rows[2].CanJoinCrew);
            Assert.IsNotEmpty(rows[2].BlockedReason);
            Assert.IsFalse(SettlerRowBuilder.Build(state)[1].CanJoinCrew, "bez planu nie ma dokad przeciagac");
        }

        [Test]
        public void List_PlannedCrewLooksAwayFromEvening()
        {
            GameState state = EveningState();
            new PlanExpeditionCommand(new ExpeditionPlan(MissionType.Mapping, Near, new[] { 0, 1 })).Execute(state);
            List<SettlerRow> rows = SettlerRowBuilder.Build(state);
            Assert.IsTrue(rows[0].IsAway);
            Assert.IsFalse(rows[2].IsAway);
        }

        // ---------- droga ----------

        // Pola statyczne powstają po kolei: kolor zadeklarowany za wcześnie byłby przezroczysty.
        [Test]
        public void StepColors_AreVisible()
        {
            Assert.AreEqual(UiColors.Good, UiColors.StepDone);
            foreach (System.Reflection.FieldInfo field in typeof(UiColors).GetFields().Where(field => field.FieldType == typeof(Color)))
                Assert.That(((Color)field.GetValue(null)).a, Is.GreaterThan(0), field.Name);
        }

        [Test]
        public void Stops_LieBetweenGateAndTarget_CrewStandsAtPending()
        {
            GameState state = EveningState();
            state.Labyrinth.Get(Near).HazardIds.Add("trap");
            Expedition expedition = Depart(state, new ExpeditionPlan(MissionType.Mapping, Near, new[] { 0, 1 }));
            List<ExpeditionStop> stops = ExpeditionStops.Of(expedition);
            Assert.AreEqual(UiExpeditionText.EventCounts(expedition).waiting + UiExpeditionText.EventCounts(expedition).ahead, stops.Count);
            for (int i = 1; i < stops.Count; i++)
                Assert.Greater(stops[i].Part, stops[i - 1].Part);
            Assert.That(stops[0].Part, Is.GreaterThan(ExpeditionStops.Gate));
            Assert.That(stops[stops.Count - 1].Part, Is.LessThan(ExpeditionStops.Target));
            Assert.AreEqual(ExpeditionStopState.Waiting, stops[0].State);
            Assert.AreEqual(stops[0].Part, ExpeditionStops.CrewPart(state, expedition));
        }

        [Test]
        public void Crew_NeverGoesBackwardsOnItsRoute()
        {
            GameState state = EveningState();
            state.Labyrinth.Get(Near).HazardIds.Add("trap");
            Expedition expedition = Depart(state, new ExpeditionPlan(MissionType.Mapping, Near, new[] { 0, 1, 2 }));
            float part = ExpeditionStops.Gate;
            while (expedition.PendingEvent != null)
            {
                float next = ExpeditionStops.CrewPart(state, expedition);
                Assert.GreaterOrEqual(next, part);
                part = next;
                TestHelpers.ChooseFirstPossible(state, expedition);
            }
            Assert.GreaterOrEqual(ExpeditionStops.CrewPart(state, expedition), part);
            Assert.GreaterOrEqual(ExpeditionStops.CrewPart(state, expedition), ExpeditionStops.Target);
        }

        [Test]
        public void TurnedBackCrew_IsOnItsWayHome()
        {
            GameState state = EveningState();
            Expedition expedition = Depart(state, new ExpeditionPlan(MissionType.Mapping, Near, new[] { 0, 1 }));
            TestHelpers.ChooseFirstPossible(state, expedition);
            expedition.TurnedBack = true;
            Assert.That(ExpeditionStops.CrewPart(state, expedition), Is.GreaterThan(ExpeditionStops.Target).And.LessThan(ExpeditionStops.Home));
        }

        [Test]
        public void Road_BeforeDeparture_InDay_AndAtCamp()
        {
            GameState state = EveningState();
            var command = new PlanExpeditionCommand(new ExpeditionPlan(MissionType.Mapping, Near, new[] { 0, 1 }));
            command.Execute(state);
            Expedition expedition = command.Expedition;
            string label = state.Labyrinth.LabelOf(Near);
            string Text() => string.Join("\n", UiExpeditionRoad.Rows(state, expedition).Select(row => $"{row.caption}: {row.value}"));
            StringAssert.Contains("jutro rano", Text());
            PhaseSystem.NextPhase(state);
            Assert.AreEqual($"Wyprawa do {label}", UiExpeditionRoad.Title(state, expedition));
            StringAssert.Contains("Czas misji", Text());
            expedition.ReturnDay++;
            state.Phase = Phase.Evening;
            Assert.AreEqual($"Nocleg w {label}", UiExpeditionRoad.Title(state, expedition));
            StringAssert.Contains("jutro wieczorem", Text());
        }

        [Test]
        public void NightStress_ShowsBeforeAndAfter()
        {
            GameState state = EveningState();
            Resident resident = state.Residents[0];
            resident.Stress = 20;
            Assert.AreEqual("20%", UiExpeditionRoad.NightStress(state, resident));
            state.RecentStressChanges.Add(new StressChange(resident.Id, 10, 20, new StressReason[0]));
            Assert.AreEqual("10% > 20%", UiExpeditionRoad.NightStress(state, resident));
        }

        [Test]
        public void Loot_NamesResourcesAndMappedZone()
        {
            GameState state = EveningState();
            var command = new PlanExpeditionCommand(new ExpeditionPlan(MissionType.Mapping, Near, new[] { 0, 1 }));
            command.Execute(state);
            Expedition expedition = command.Expedition;
            expedition.AddFind(ResourceType.Water, 10);
            StringAssert.Contains("+10", UiExpeditionRoad.Finds(expedition));
            expedition.AddFind(ResourceType.Wood, 8);
            StringAssert.Contains("+8 drewna", UiExpeditionRoad.Finds(expedition), "zasob bez ikonki ma nazwe");
            expedition.Result = new ExpeditionResult(true, ResourceType.Wood, 0, 0, 0, 0, 0);
            string loot = UiExpeditionRoad.Loot(state, expedition);
            StringAssert.Contains("+10", loot);
            StringAssert.Contains($"{state.Labyrinth.LabelOf(Near)} na mapie", loot);
            expedition.Finds.Clear();
            expedition.Result = new ExpeditionResult(false, ResourceType.Wood, 0, 0, 0, 0, 0, turnedBack: true);
            Assert.AreEqual("Zawrocili z drogi", UiExpeditionRoad.Loot(state, expedition));
        }

        // ---------- tabliczki nad postaciami ----------

        // Położenia z ekranu są ułamkowe: rozsuwanie ma się skończyć mimo zaokrągleń.
        [Test, Timeout(5000)]
        public void Tags_FractionalPositions_StillSpread()
        {
            var random = new System.Random(3);
            for (int round = 0; round < 500; round++)
            {
                var size = new Vector2(109.33f, 45.27f);
                var anchors = Enumerable.Range(0, 5).Select(_ => new Vector2((float)random.NextDouble() * 200, 400 + (float)random.NextDouble() * 60)).ToList();
                List<Vector2> places = TagSpread.Apart(anchors, size, 5.33f);
                for (int i = 0; i < places.Count; i++)
                {
                    for (int j = 0; j < i; j++)
                        Assert.IsTrue(Mathf.Abs(places[i].x - places[j].x) >= size.x || Mathf.Abs(places[i].y - places[j].y) >= size.y);
                }
            }
        }

        [Test]
        public void Tags_NeverOverlap()
        {
            var size = new Vector2(150, 50);
            var anchors = new[] { new Vector2(0, 0), new Vector2(40, 10), new Vector2(-60, 20), new Vector2(300, 5), new Vector2(20, 60) };
            List<Vector2> places = TagSpread.Apart(anchors, size, 8);
            for (int i = 0; i < places.Count; i++)
            {
                Assert.AreEqual(anchors[i].x, places[i].x);
                Assert.GreaterOrEqual(places[i].y, anchors[i].y);
                for (int j = 0; j < i; j++)
                    Assert.IsTrue(Mathf.Abs(places[i].x - places[j].x) >= size.x || Mathf.Abs(places[i].y - places[j].y) >= size.y, $"{i} i {j}");
            }
            Assert.AreEqual(anchors[3], places[3], "wolna tabliczka nie rusza sie z miejsca");
        }
    }
}
