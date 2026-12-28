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

        private static UpgradeChange Change(GameState state, string id, string name)
        {
            return UiSettlementUpgradeText.Changes(state, Upgrade(state, id)).Find(change => change.Name == name);
        }

        private static void AssertChange(GameState state, string id, string name, string before, string after)
        {
            UpgradeChange change = Change(state, id, name);
            Assert.AreEqual(before, change.Before, name);
            Assert.AreEqual(after, change.After, name);
        }

        [Test]
        public void Changes_CompareThresholdsNowAndAfter_AlsoWhenBuilt()
        {
            GameState state = DayState();
            AssertChange(state, "better_farm", "Próg 6 oczek", "+2", "+8");
            AssertChange(state, "better_farm", "Próg 24 oczka", "+16", "+22");
            StringAssert.Contains("20 drewna", UiSettlementUpgradeText.CostNote(state, Upgrade(state, "better_farm")));

            state.SettlementUpgrades.Add("better_farm");
            AssertChange(state, "better_farm", "Próg 6 oczek", "+2", "+8");
            StringAssert.Contains("Gotowe", UiSettlementUpgradeText.CostNote(state, Upgrade(state, "better_farm")));
        }

        [Test]
        public void RestCorner_ShowsReliefBeforeAndAfter()
        {
            GameState state = DayState();
            AssertChange(state, "rest_corner", "Stres po dniu wolnym", "-30%", "-60%");
            StringAssert.StartsWith("dzień wolny -60% stresu", UiSettlementUpgradeText.Effect(state, Upgrade(state, "rest_corner")));
            state.SettlementUpgrades.Add("rest_corner");
            StringAssert.StartsWith("dzień wolny -60% stresu", UiSettlementUpgradeText.Effect(state, Upgrade(state, "rest_corner")));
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
            StringAssert.EndsWith("Część zużyje dzisiejszy plan.", BlockText(state, "better_farm"));

            state.Construction = new Construction("deeper_well");
            Assert.AreEqual("Zastąpi budowę: Głębsza Studnia. Surowce z niej wrócą.", UiSettlementUpgradeText.ReplaceNote(state, Upgrade(state, "better_farm")));
            Assert.IsEmpty(UiSettlementUpgradeText.ReplaceNote(state, Upgrade(state, "deeper_well")));
            state.Construction.DiceDone = 1;
            Assert.AreEqual("Praca już trwa, najpierw skończ: Głębsza Studnia.", BlockText(state, "better_farm"));
        }

        [Test]
        public void Progress_CountsEarlierDaysAndToday()
        {
            GameState state = DayState();
            state.Construction = new Construction("better_farm", 1);
            TestHelpers.Assign(state, 0, "build");
            Assert.AreEqual("2 z 3", UiSettlementUpgradeText.Progress(state));
            StringAssert.Contains("w budowie", UiSettlementUpgradeText.RowState(state, Upgrade(state, "better_farm")));
        }

        [Test]
        public void RowState_SaysIfItCanBeBuilt()
        {
            GameState state = DayState();
            SettlementUpgradeDefinition farm = Upgrade(state, "better_farm");
            Assert.AreEqual($"<b>{farm.WoodCost} + {farm.StoneCost}</b>", UiSettlementUpgradeText.RowState(state, farm));
            state.Storehouse.Wood.RemoveResource(state.Storehouse.Wood.CurrentAmount - 18);
            StringAssert.Contains(UiColors.WarningHex, UiSettlementUpgradeText.RowState(state, farm));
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
                Assert.IsNotEmpty(UiSettlementUpgradeText.Changes(state, upgrade), upgrade.Id);
                Assert.IsNotEmpty(UiSettlementUpgradeText.Effect(state, upgrade), upgrade.Id);
                Assert.IsNotEmpty(UiSettlementUpgradeText.Summary(state, upgrade), upgrade.Id);
            }
        }

        [Test]
        public void Cistern_ShowsStorageAndSofterDrought()
        {
            GameState state = DayState();
            AssertChange(state, "cistern", "Miejsce na wodę", "400", "450");
            AssertChange(state, "cistern", "Susza: plon", "-50%", "-25%");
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
