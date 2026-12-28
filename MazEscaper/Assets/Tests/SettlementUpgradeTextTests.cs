using Core;
using NUnit.Framework;
using UI;

namespace Tests
{
    // Okno Ulepszenia osady: liczby z zasad, stan wiersza i powód blokady.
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

        private static string Row(string caption, string now, string after)
        {
            return $"{UiText.Colored(UiColors.SoftHex, caption)}<pos=45%>{now}<pos=72%>{UiText.Bonus($"<b>{after}</b>")}";
        }

        [Test]
        public void Details_CompareThresholdsNowAndAfter_AlsoWhenBuilt()
        {
            GameState state = DayState();
            string before = UiSettlementUpgradeText.Details(state, Upgrade(state, "better_farm"));
            StringAssert.Contains("Po budowie", before);
            StringAssert.Contains(Row("6 oczek", "+2", "+8"), before);
            StringAssert.Contains(Row("24 oczka", "+16", "+22"), before);

            state.SettlementUpgrades.Add("better_farm");
            string after = UiSettlementUpgradeText.Details(state, Upgrade(state, "better_farm"));
            StringAssert.Contains("Wczesniej", after);
            StringAssert.Contains(Row("6 oczek", "+2", "+8"), after);
            StringAssert.Contains("Gotowe", after);
        }

        [Test]
        public void RestCorner_ShowsReliefBeforeAndAfter()
        {
            GameState state = DayState();
            StringAssert.Contains(Row("Stres po dniu wolnym", "-30%", "-60%"), UiSettlementUpgradeText.Details(state, Upgrade(state, "rest_corner")));
            StringAssert.StartsWith("dzien wolny -60% stresu", UiSettlementUpgradeText.Effect(state, Upgrade(state, "rest_corner")));
            state.SettlementUpgrades.Add("rest_corner");
            StringAssert.StartsWith("dzien wolny -60% stresu", UiSettlementUpgradeText.Effect(state, Upgrade(state, "rest_corner")));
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
            Assert.AreEqual("Zastapi budowe: Glebsza Studnia. Surowce z niej wroca.", UiSettlementUpgradeText.ReplaceNote(state, Upgrade(state, "better_farm")));
            Assert.IsEmpty(UiSettlementUpgradeText.ReplaceNote(state, Upgrade(state, "deeper_well")));
            state.Construction.DiceDone = 1;
            Assert.AreEqual("Praca juz trwa, najpierw skoncz: Glebsza Studnia.", BlockText(state, "better_farm"));
        }

        [Test]
        public void Progress_CountsEarlierDaysAndToday()
        {
            GameState state = DayState();
            state.Construction = new Construction("better_farm", 1);
            TestHelpers.Assign(state, 0, "build");
            Assert.AreEqual("2 z 3", UiSettlementUpgradeText.Progress(state));
            StringAssert.Contains("2 z 3", UiSettlementUpgradeText.RowState(state, Upgrade(state, "better_farm")));
        }

        [Test]
        public void RowState_SaysIfItCanBeBuilt()
        {
            GameState state = DayState();
            SettlementUpgradeDefinition farm = Upgrade(state, "better_farm");
            StringAssert.Contains("mozna budowac", UiSettlementUpgradeText.RowState(state, farm));
            state.Storehouse.Wood.RemoveResource(state.Storehouse.Wood.CurrentAmount - 18);
            StringAssert.Contains("brakuje 2 drewna", UiSettlementUpgradeText.RowState(state, farm));
            state.SettlementUpgrades.Add("better_farm");
            StringAssert.Contains("gotowe", UiSettlementUpgradeText.RowState(state, farm));
        }

        // Każde ulepszenie ma w tabelce co najmniej jeden wiersz "teraz / po budowie" i opis działania.
        [Test]
        public void EveryUpgrade_ShowsWhatItChanges()
        {
            GameState state = DayState();
            foreach (SettlementUpgradeDefinition upgrade in state.Content.SettlementUpgrades)
            {
                Assert.Greater(UiSettlementUpgradeText.Details(state, upgrade).Split(new[] { "<pos=72%>" }, System.StringSplitOptions.None).Length, 2, upgrade.Id);
                Assert.IsNotEmpty(UiSettlementUpgradeText.Effect(state, upgrade), upgrade.Id);
                Assert.IsNotEmpty(UiSettlementUpgradeText.Summary(state, upgrade), upgrade.Id);
            }
        }

        [Test]
        public void Cistern_ShowsStorageAndSofterDrought()
        {
            GameState state = DayState();
            string details = UiSettlementUpgradeText.Details(state, Upgrade(state, "cistern"));
            StringAssert.Contains(Row("Miejsce na wode", "400", "450"), details);
            StringAssert.Contains(Row("Susza: plon", "-50%", "-25%"), details);
        }

        // Budowa zabrałaby kamień, którego jutro potrzebuje Studnia.
        [Test]
        public void LeftoverWarning_WhenStationWouldLackMaterial()
        {
            GameState state = DayState();
            SettlementUpgradeDefinition cistern = Upgrade(state, "cistern");
            Assert.IsEmpty(UiSettlementUpgradeText.LeftoverWarning(state, cistern));
            state.Storehouse.Stone.RemoveResource(state.Storehouse.Stone.CurrentAmount - 21);
            StringAssert.Contains("Zostanie Ci 1 kamienia, a Studnia", UiSettlementUpgradeText.LeftoverWarning(state, cistern));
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
