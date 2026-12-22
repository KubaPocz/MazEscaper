using Core;
using NUnit.Framework;
using UI;
using UnityEngine;

namespace Tests
{
    // Teksty nowego ekranu: karta wyprawy (ile zdarzeń za ekipą, czeka, przed nią; czas misji),
    // pasek zasobów i prognoza w stopce. Labirynt otwarty 5x5, cel C2 na północ od bazy.
    public class ScreenTextTests
    {
        private static readonly GridPosition North = new GridPosition(2, 1);

        private static (GameState state, Expedition expedition) Departed(string eventId)
        {
            GameState state = TestHelpers.MakeState(random: new FakeRandom(), content: TestHelpers.WoundContent(eventId),
                labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Evening;
            var command = new PlanExpeditionCommand(new ExpeditionPlan(MissionType.Mapping, North, new[] { 0, 1 }));
            command.Execute(state);
            PhaseSystem.NextPhase(state);
            return (state, command.Expedition);
        }

        [Test]
        public void EventCounts_PendingEventIsWaiting()
        {
            (GameState _, Expedition expedition) = Departed("woodpile");

            Assert.IsNotNull(expedition.PendingEvent);
            (int done, int waiting, int _) = UiExpeditionText.EventCounts(expedition);
            Assert.AreEqual(0, done);
            Assert.AreEqual(1, waiting);
            StringAssert.Contains("czeka na decyzje", UiExpeditionText.EventCountsText(expedition));
        }

        [Test]
        public void EventCounts_ChosenEventIsDone()
        {
            (GameState state, Expedition expedition) = Departed("woodpile");
            new ResolveExpeditionEventCommand(expedition.Id, "take").Execute(state);

            (int done, int waiting, int ahead) = UiExpeditionText.EventCounts(expedition);
            Assert.AreEqual(1, done);
            Assert.AreEqual(0, waiting);
            Assert.AreEqual(done + waiting + ahead, CountRandom(expedition));
            StringAssert.DoesNotContain("czeka", UiExpeditionText.EventCountsText(expedition));
        }

        [Test]
        public void MissionTime_BudgetIsDaysTimesDailyBudget()
        {
            (GameState state, Expedition expedition) = Departed("woodpile");

            (int spent, int budget) = UiExpeditionText.MissionTime(state, expedition);
            Assert.AreEqual(expedition.TimeSpent, spent);
            Assert.AreEqual(expedition.TimeBudgetDays * state.Config.MissionTimeBudget, budget);
        }

        [Test]
        public void ResourceStrip_ListsEveryResource()
        {
            GameState state = TestHelpers.MakeState();

            string strip = UiTooltips.ResourceStrip(state);
            foreach (ResourceType type in new[] { ResourceType.Food, ResourceType.Water, ResourceType.Wood,
                         ResourceType.Stone, ResourceType.Parts, ResourceType.Medicine })
                StringAssert.Contains(UiText.ResourceName(type), strip);
        }

        [Test]
        public void ResourceStrip_EmptyFoodIsDanger()
        {
            GameState state = TestHelpers.MakeState();
            ResourceStore food = state.Storehouse.Get(ResourceType.Food);
            food.RemoveResource(food.CurrentAmount);

            StringAssert.Contains(UiColors.DangerHex, UiTooltips.ResourceStrip(state));
        }

        [Test]
        public void TomorrowForecast_ShowsTomorrowAmounts()
        {
            GameState state = TestHelpers.MakeState();
            ResourceForecast food = ResourceForecastSystem.ForecastFood(state);

            string text = UiTooltips.TomorrowForecast(state);
            StringAssert.Contains("Jutro rano", text);
            StringAssert.Contains($" {food.TomorrowAmount} (", text);
        }

        [Test]
        public void DecisionHeader_NamesTargetAndEventNumber()
        {
            (GameState _, Expedition expedition) = Departed("woodpile");

            Assert.AreEqual($"Wyprawa do {expedition.Target.Label} · zdarzenie 1 z {CountRandom(expedition)}",
                UiExpeditionText.DecisionHeader(expedition));
        }

        [Test]
        public void DecisionHeader_Climax_HasNoNumber()
        {
            (GameState state, Expedition expedition) = Departed("woodpile");
            expedition.Events.Clear();
            expedition.Events.Add(new ExpeditionEventInstance(state.Content.FindExpeditionEvent("chamber"), -1));

            StringAssert.EndsWith("kulminacja", UiExpeditionText.DecisionHeader(expedition));
        }

        [Test]
        public void MissionInfo_ShowsTimeAndCrew()
        {
            (GameState state, Expedition expedition) = Departed("woodpile");
            (int spent, int budget) = UiExpeditionText.MissionTime(state, expedition);

            string info = UiExpeditionText.MissionInfo(state, expedition);
            StringAssert.Contains($"<b>{spent}/{budget}</b>", info);
            StringAssert.Contains("Ekipa: " + UiExpeditionText.MemberNames(state, expedition), info);
        }

        [Test]
        public void OptionLabel_NameAndNeedsFirst_EffectBelow()
        {
            (GameState state, Expedition expedition) = Departed("woodpile");
            ExpeditionOptionDefinition option = expedition.PendingEvent.Definition.Options[0];

            string[] lines = UiExpeditionText.OptionLabel(state, expedition, option).Split('\n');
            StringAssert.StartsWith($"<b>{option.Label}</b>", lines[0]);
            StringAssert.Contains("osoba", lines[0]);
            StringAssert.Contains("+10%", lines[0]);
            StringAssert.Contains("Zwinny bez stresu", lines[0]);
            Assert.AreEqual(UiExpeditionText.EffectText(state, expedition, option.Effect), lines[1]);
            StringAssert.Contains($"+{UiText.Amount(8, ResourceType.Wood)}", lines[1]);
        }

        // Gracz widzi przy wyborze ekipy, w których zdarzeniach pomaga cecha.
        [Test]
        public void ResidentTooltip_ListsEventsHelpedByTrait()
        {
            GameState state = TestHelpers.MakeState(content: TestHelpers.WoundContent("lost", "creature"));
            TestHelpers.SetTrait(state, 0, "tracker");

            string tooltip = UiTooltips.Resident(state, state.Residents[0]);

            StringAssert.Contains("Tropiciel", tooltip);
            StringAssert.Contains("Zgubiona droga", tooltip);
        }

        [Test]
        public void CrewLine_PlannedExpeditionSaysWhenItLeaves()
        {
            GameState state = TestHelpers.MakeState(random: new FakeRandom(), content: TestHelpers.WoundContent("woodpile"),
                labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Evening;
            var command = new PlanExpeditionCommand(new ExpeditionPlan(MissionType.Mapping, North, new[] { 0, 1 }));
            command.Execute(state);

            StringAssert.Contains($"wyrusza rano dnia {command.Expedition.DepartureDay}", UiExpeditionText.CrewLine(state, command.Expedition));
        }

        [Test]
        public void InteriorOf_IsBorderShadedBySkinFactor()
        {
            Color interior = UiSkin.InteriorOf(UiColors.PanelBorder);
            Assert.AreEqual(UiColors.PanelBorder.r * UiSkin.InteriorShade, interior.r, 1e-5f);
            Assert.AreEqual(UiColors.PanelBorder.a, interior.a, 1e-5f);
        }

        private static int CountRandom(Expedition expedition)
        {
            int count = 0;
            foreach (ExpeditionEventInstance instance in expedition.Events)
            {
                if (instance.Definition.Kind == ExpeditionEventKind.Random)
                    count++;
            }
            return count;
        }
    }
}
