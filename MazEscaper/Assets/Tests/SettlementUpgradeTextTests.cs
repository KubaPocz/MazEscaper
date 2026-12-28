using Core;
using NUnit.Framework;
using UI;

namespace Tests
{
    // Okno Ulepszenia osady, karta Osada i nagłówek Budowy: liczby z zasad i powód blokady.
    public class SettlementUpgradeTextTests
    {
        private static GameState DayState()
        {
            GameState state = TestHelpers.MakeState(labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Day;
            state.Storehouse.Wood.AddResource(100);
            state.Storehouse.Stone.AddResource(100);
            return state;
        }

        private static SettlementUpgradeDefinition Upgrade(GameState state, string id)
        {
            return state.Content.FindSettlementUpgrade(id);
        }

        private static string BlockText(GameState state, string id)
        {
            return UiSettlementUpgradeText.BlockReasonText(state, Upgrade(state, id), SettlementUpgradeRules.BlockReason(state, id));
        }

        [Test]
        public void Details_CompareThresholdsNowAndAfter_AlsoWhenBuilt()
        {
            GameState state = DayState();
            string before = UiSettlementUpgradeText.Details(state, Upgrade(state, "better_farm"));
            StringAssert.Contains("Po budowie", before);
            StringAssert.Contains("6 oczek<pos=45%>+2<pos=68%>" + UiText.Bonus("+8"), before);
            StringAssert.Contains("24 oczka<pos=45%>+16<pos=68%>" + UiText.Bonus("+22"), before);

            state.SettlementUpgrades.Add("better_farm");
            string after = UiSettlementUpgradeText.Details(state, Upgrade(state, "better_farm"));
            StringAssert.Contains("Wczesniej", after);
            StringAssert.Contains("6 oczek<pos=45%>+2<pos=68%>" + UiText.Bonus("+8"), after);
            StringAssert.Contains("Gotowe", after);
        }

        [Test]
        public void RestCorner_ShowsReliefBeforeAndAfter()
        {
            GameState state = DayState();
            StringAssert.Contains("-30%<pos=68%>" + UiText.Bonus("-60%"), UiSettlementUpgradeText.Details(state, Upgrade(state, "rest_corner")));
            Assert.AreEqual("dzien wolny -60% stresu", UiSettlementUpgradeText.Effect(state, Upgrade(state, "rest_corner")));
            state.SettlementUpgrades.Add("rest_corner");
            Assert.AreEqual("dzien wolny -60% stresu", UiSettlementUpgradeText.Effect(state, Upgrade(state, "rest_corner")));
            StringAssert.Contains("-60", UiTooltips.RestHeader(state));
        }

        [Test]
        public void BlockReason_SaysWhatIsMissing()
        {
            GameState state = DayState();
            Assert.IsEmpty(BlockText(state, "better_farm"));

            state.Storehouse.Wood.RemoveResource(state.Storehouse.Wood.CurrentAmount - 5);
            state.Storehouse.Stone.RemoveResource(state.Storehouse.Stone.CurrentAmount - 5);
            Assert.AreEqual("Brakuje: 15 drewna i 5 kamienia.", BlockText(state, "better_farm"));
            TestHelpers.Assign(state, 0, "campfire");
            StringAssert.EndsWith("Czesc zuzyje dzisiejszy plan.", BlockText(state, "better_farm"));

            state.Construction = new Construction("deeper_well");
            Assert.AreEqual("Najpierw skoncz: Glebsza Studnia.", BlockText(state, "better_farm"));
        }

        [Test]
        public void Progress_CountsEarlierDaysAndToday()
        {
            GameState state = DayState();
            state.Construction = new Construction("better_farm", 1);
            TestHelpers.Assign(state, 0, "build");
            Assert.AreEqual("2/3", UiSettlementUpgradeText.Progress(state));
            Assert.AreEqual("Budowa: Lepsza Uprawa", UiSettlementUpgradeText.CardConstruction(state));
        }

        [Test]
        public void Card_EmptyConstructionLineWhenEverythingStands()
        {
            GameState state = DayState();
            StringAssert.Contains("Nic sie nie buduje", UiSettlementUpgradeText.CardConstruction(state));
            foreach (SettlementUpgradeDefinition upgrade in state.Content.SettlementUpgrades)
                state.SettlementUpgrades.Add(upgrade.Id);
            Assert.IsEmpty(UiSettlementUpgradeText.CardConstruction(state));
            Assert.AreEqual(3, UiSettlementUpgradeText.CardBuilt(state).Split('\n').Length);
        }

        [Test]
        public void PositionThresholds_IncludeUpgrade()
        {
            GameState state = DayState();
            state.SettlementUpgrades.Add("better_farm");
            Assert.AreEqual("6: +8 · 12: +11 · 18: +16 · 24: +22", UiText.Thresholds(state, "farm"));
            Assert.AreEqual("6: +2 · 12: +5 · 18: +10 · 24: +16", UiText.Thresholds(state, "well"));
        }

        [TestCase(1, "1 oczko")]
        [TestCase(12, "12 oczek")]
        [TestCase(24, "24 oczka")]
        public void Pips_Plural(int count, string expected)
        {
            Assert.AreEqual(expected, UiText.Pips(count));
        }

        [Test]
        public void EveryUpgradeHasIcon()
        {
            foreach (SettlementUpgradeDefinition upgrade in GameContent.CreatePrototype().SettlementUpgrades)
                Assert.IsNotNull(UiItemIcons.Get(upgrade.Id), upgrade.Id);
        }
    }
}
