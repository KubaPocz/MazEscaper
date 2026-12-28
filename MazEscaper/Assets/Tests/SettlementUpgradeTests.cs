using System;
using System.Collections.Generic;
using System.Linq;
using Core;
using NUnit.Framework;
using UnityEngine;

namespace Tests
{
    // Ulepszenia osady (GDD 4.2): surowce od razu, dowolne kości w kolumnie Budowa, działanie od następnego dnia.
    public class SettlementUpgradeTests
    {
        private const string Build = "build";
        private const string Farm = "better_farm";
        private const string Well = "deeper_well";
        private const string Rest = "rest_corner";

        private static GameState DayState(int wood = 40, int stone = 40, IRandom random = null)
        {
            GameState state = TestHelpers.MakeState(400, 400, random: random ?? new FakeRandom(), labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Day;
            state.Config.ConstructionDice = 4;
            SetStock(state.Storehouse.Wood, wood);
            SetStock(state.Storehouse.Stone, stone);
            return state;
        }

        // Koszty stroi się symulacją, więc testy zasad biorą je z treści gry.
        private static int Cost(GameState state, string id, ResourceType resource)
        {
            return state.Content.FindSettlementUpgrade(id).Cost(resource);
        }

        private static void SetStock(ResourceStore store, int amount)
        {
            store.RemoveResource(store.CurrentAmount);
            store.AddResource(amount);
        }

        private static void Start(GameState state, string id)
        {
            new StartConstructionCommand(id).Execute(state);
        }

        private static void Work(GameState state, int residentId, int dice)
        {
            for (int i = 0; i < dice; i++)
                TestHelpers.Assign(state, residentId, Build);
        }

        private static void Evening(GameState state)
        {
            state.Phase = Phase.Evening;
            EveningPhaseSystem.ApplyPhase(state);
        }

        // ---------- rozpoczęcie ----------

        [Test]
        public void Start_PaysAtOnceAndOpensColumn()
        {
            GameState state = DayState();
            CollectionAssert.DoesNotContain(AssignmentRules.TargetsToday(state), Build);

            Start(state, Farm);

            Assert.AreEqual(40 - Cost(state, Farm, ResourceType.Wood), state.Storehouse.Wood.CurrentAmount);
            Assert.AreEqual(40 - Cost(state, Farm, ResourceType.Stone), state.Storehouse.Stone.CurrentAmount);
            CollectionAssert.Contains(AssignmentRules.TargetsToday(state), Build);
            Assert.AreEqual(4, SettlementUpgradeRules.DiceLeft(state));
            Assert.IsFalse(SettlementUpgradeRules.IsBuilt(state, Farm));
        }

        [Test]
        public void Cancel_BeforeWork_GivesResourcesAndDiceBack()
        {
            GameState state = DayState();
            Start(state, Farm);
            Work(state, 0, 2);
            new CancelConstructionCommand().Execute(state);

            Assert.AreEqual(0, state.Assignments.DiceUsedBy(0));

            Assert.AreEqual(40, state.Storehouse.Wood.CurrentAmount);
            Assert.AreEqual(40, state.Storehouse.Stone.CurrentAmount);
            Assert.IsNull(state.Construction);
        }

        // Drugi wybór zastępuje pierwszy: surowce z porzuconej budowy liczą się do zapłaty, a kości zostają na Budowie.
        [Test]
        public void Start_BeforeWork_ReplacesOtherConstruction()
        {
            GameState state = DayState();
            SetStock(state.Storehouse.Wood, Math.Max(Cost(state, Farm, ResourceType.Wood), Cost(state, Well, ResourceType.Wood)));
            SetStock(state.Storehouse.Stone, Math.Max(Cost(state, Farm, ResourceType.Stone), Cost(state, Well, ResourceType.Stone)));
            int wood = state.Storehouse.Wood.CurrentAmount;
            int stone = state.Storehouse.Stone.CurrentAmount;
            Start(state, Farm);
            Work(state, 0, 1);

            Start(state, Well);

            Assert.AreEqual(Well, state.Construction.UpgradeId);
            Assert.AreEqual(wood - Cost(state, Well, ResourceType.Wood), state.Storehouse.Wood.CurrentAmount);
            Assert.AreEqual(stone - Cost(state, Well, ResourceType.Stone), state.Storehouse.Stone.CurrentAmount);
            Assert.AreEqual(1, state.Assignments.DiceOn(Build));
        }

        [Test]
        public void Cancel_AfterFirstEvening_IsTooLate()
        {
            GameState state = DayState();
            Start(state, Farm);
            Work(state, 0, 1);
            Assert.IsTrue(SettlementUpgradeRules.CanCancel(state));
            Evening(state);
            state.Phase = Phase.Day;

            Assert.IsFalse(SettlementUpgradeRules.CanCancel(state));
            Assert.Throws<InvalidOperationException>(() => new CancelConstructionCommand().Execute(state));
        }

        [Test]
        public void RestCorner_ShortensExhaustionToOneDay()
        {
            GameState state = DayState();
            StatusDefinition exhaustion = state.Content.FindStatus(StatusIds.Exhaustion);
            Assert.AreEqual(2, SettlementUpgradeRules.RestDaysNeeded(state, exhaustion));
            state.SettlementUpgrades.Add(Rest);

            Assert.AreEqual(1, SettlementUpgradeRules.RestDaysNeeded(state, exhaustion));
            Assert.AreEqual(1, SettlementUpgradeRules.RestDaysNeeded(state, state.Content.FindStatus(StatusIds.Fatigue)), "nigdy mniej niż 1");
            Assert.IsNull(SettlementUpgradeRules.RestDaysNeeded(state, state.Content.FindStatus(StatusIds.Hunger)));

            Resident resident = state.Residents[0];
            StatusSystem.Grant(state, resident, exhaustion, false);
            StatusSystem.CountRestDay(state, resident);
            Assert.IsNull(StatusRules.Find(resident, StatusIds.Exhaustion));
        }

        [Test]
        public void BlockReasons()
        {
            GameState state = DayState();
            SetStock(state.Storehouse.Stone, Cost(state, Well, ResourceType.Stone) - 10);
            Assert.AreEqual(ConstructionBlockReason.None, SettlementUpgradeRules.BlockReason(state, Farm));
            Assert.AreEqual(ConstructionBlockReason.NotEnoughResources, SettlementUpgradeRules.BlockReason(state, Well));
            Assert.AreEqual(10, SettlementUpgradeRules.Missing(state, state.Content.FindSettlementUpgrade(Well), ResourceType.Stone));
            Assert.AreEqual(ConstructionBlockReason.UnknownUpgrade, SettlementUpgradeRules.BlockReason(state, "palace"));
            state.Phase = Phase.Evening;
            Assert.AreEqual(ConstructionBlockReason.NotDayPhase, SettlementUpgradeRules.BlockReason(state, Farm));
            state.Phase = Phase.Day;

            state.SettlementUpgrades.Add(Rest);
            Assert.AreEqual(ConstructionBlockReason.AlreadyBuilt, SettlementUpgradeRules.BlockReason(state, Rest));
            Start(state, Farm);
            Assert.AreEqual(ConstructionBlockReason.InProgress, SettlementUpgradeRules.BlockReason(state, Farm));
            state.Construction.DiceDone = 1;
            Assert.AreEqual(ConstructionBlockReason.OtherInProgress, SettlementUpgradeRules.BlockReason(state, Well));
            Assert.Throws<InvalidOperationException>(() => Start(state, Well));
        }

        // Ognisko z dzisiejszego planu zużyje wieczorem drewno, więc nie wolno wydać go na budowę.
        [Test]
        public void Start_LeavesWoodForTodaysCampfire()
        {
            GameState state = DayState();
            SetStock(state.Storehouse.Wood, Cost(state, Farm, ResourceType.Wood) + 2);
            Assert.AreEqual(ConstructionBlockReason.None, SettlementUpgradeRules.BlockReason(state, Farm));
            TestHelpers.Assign(state, 0, "campfire");
            Assert.AreEqual(ConstructionBlockReason.NotEnoughResources, SettlementUpgradeRules.BlockReason(state, Farm));
        }

        // ---------- praca ----------

        [Test]
        public void Column_TakesAnyDieUpToWhatIsLeft()
        {
            GameState state = DayState();
            Start(state, Farm);
            Work(state, 0, 3);
            Work(state, 1, 1);

            Assert.AreEqual(4, SettlementUpgradeRules.DiceWithToday(state));
            Assert.AreEqual(AssignBlockReason.PositionFull, AssignmentRules.BlockReasonAny(state, 1, Build));
        }

        [Test]
        public void Work_SpreadsOverDaysAndFinishesOnce()
        {
            GameState state = DayState();
            Start(state, Farm);
            Work(state, 0, 3);
            Evening(state);
            Assert.AreEqual(3, state.Construction.DiceDone);
            Assert.AreEqual(3, SettlementUpgradeRules.DiceWithToday(state), "wieczorem dzisiejsze kości są już wliczone");
            Assert.IsNull(state.BuiltUpgradeId);

            state.Assignments.Clear();
            state.Phase = Phase.Day;
            Assert.AreEqual(1, SettlementUpgradeRules.DiceLeft(state));
            Work(state, 1, 1);
            Evening(state);

            Assert.IsNull(state.Construction);
            Assert.AreEqual(Farm, state.BuiltUpgradeId);
            CollectionAssert.AreEqual(new[] { Farm }, state.SettlementUpgrades);

            state.Assignments.Clear();
            Evening(state);
            Assert.IsNull(state.BuiltUpgradeId, "raport mówi o tym tylko raz");
            Assert.AreEqual(1, state.SettlementUpgrades.Count);
        }

        [Test]
        public void NoDice_ConstructionWaits()
        {
            GameState state = DayState();
            Start(state, Farm);
            Evening(state);
            Assert.AreEqual(0, state.Construction.DiceDone);
        }

        // ---------- działanie ----------

        [TestCase(5, 0)]
        [TestCase(6, 8)]
        [TestCase(12, 11)]
        [TestCase(18, 16)]
        [TestCase(24, 22)]
        public void BetterFarm_RaisesEveryThreshold(int pips, int expected)
        {
            GameState state = DayState();
            state.SettlementUpgrades.Add(Farm);
            Assert.AreEqual(expected, ProductionRules.BonusFor(state, "farm", pips));
            Assert.AreEqual(ProductionRules.BonusFor(state.Config, pips), ProductionRules.BonusFor(state, "well", pips), "Studnia bez zmian");
        }

        [Test]
        public void Station_ShowsRaisedNextThreshold()
        {
            GameState state = DayState();
            state.SettlementUpgrades.Add(Well);
            Assert.AreEqual(8, ProductionRules.Station(state, "well").NextBonus);
            Assert.AreEqual(2, ProductionRules.Station(state, "farm").NextBonus);
        }

        [Test]
        public void RestCorner_DayOffCalmsMore_FromNextDay()
        {
            GameState state = DayState();
            state.Residents[2].Stress = 90;
            Start(state, Rest);
            Work(state, 0, 3);
            Work(state, 1, 1);
            TestHelpers.Assign(state, 2, AssignmentPlan.RestId);
            Evening(state);
            Assert.AreEqual(90 - 30 - 5, state.Residents[2].Stress, "tego wieczoru jeszcze zwykły odpoczynek");

            Assert.AreEqual(60, SettlementUpgradeRules.DayOffRelief(state));
            state.Assignments.Clear();
            state.Phase = Phase.Day;
            state.Residents[2].Stress = 90;
            TestHelpers.Assign(state, 2, AssignmentPlan.RestId);
            Evening(state);
            Assert.AreEqual(90 - 60 - 5, state.Residents[2].Stress);
        }

        // ---------- treść i zapis ----------

        [Test]
        public void Definition_RejectsNonsense()
        {
            Assert.Throws<ArgumentException>(() => new SettlementUpgradeDefinition("a", "A", "", 1, 1));
            Assert.Throws<ArgumentException>(() => new SettlementUpgradeDefinition("a", "A", "", -1, 1, restStressRelief: 1));
            Assert.Throws<ArgumentException>(() => new SettlementUpgradeDefinition("a", "A", "", 1, 1, "farm"));
            GameContent p = GameContent.CreatePrototype();
            Assert.Throws<ArgumentException>(() => new GameContent(p.Traits, p.Positions, p.ResidentNames,
                settlementUpgrades: new[] { new SettlementUpgradeDefinition("a", "A", "", 1, 1, "palace", 4) }));
        }

        [Test]
        public void Save_KeepsConstructionAndBuiltUpgrades()
        {
            GameState state = DayState(random: new SeededRandom(3));
            state.SettlementUpgrades.Add(Rest);
            state.BuiltUpgradeId = Rest;
            Start(state, Farm);
            state.Construction.DiceDone = 2;

            string json = JsonUtility.ToJson(SaveMapper.ToData(state));
            GameState loaded = SaveMapper.ToState(JsonUtility.FromJson<SaveData>(json), GameContent.CreatePrototype());

            Assert.AreEqual(json, JsonUtility.ToJson(SaveMapper.ToData(loaded)));
            Assert.AreEqual(Farm, loaded.Construction.UpgradeId);
            Assert.AreEqual(2, loaded.Construction.DiceDone);
            CollectionAssert.AreEqual(new List<string> { Rest }, loaded.SettlementUpgrades.ToList());
            Assert.AreEqual(Rest, loaded.BuiltUpgradeId);
        }
    }
}
