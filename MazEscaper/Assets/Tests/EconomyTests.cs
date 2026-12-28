using System;
using System.Linq;
using Core;
using NUnit.Framework;
using UnityEngine;

namespace Tests
{
    // Gospodarka osady (GDD 4.5, 4.6): materiał stanowisk, premie Wyrębu i Kamieniołomu, złoża, porcje i większy magazyn.
    public class EconomyTests
    {
        private static GameState DayState(int food = 80, int water = 80, int wood = 20, int stone = 20, IRandom random = null)
        {
            GameState state = TestHelpers.MakeState(food, water, random: random ?? new FakeRandom { ChanceResult = false },
                labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Day;
            state.Config.FoodPerResidentPerDay = 5;
            SetStock(state.Storehouse.Wood, wood);
            SetStock(state.Storehouse.Stone, stone);
            return state;
        }

        private static void SetStock(ResourceStore store, int amount)
        {
            store.RemoveResource(store.CurrentAmount);
            store.AddResource(amount);
        }

        // Kość mieszkańca z podaną wartością na stanowisku.
        private static void Put(GameState state, int residentId, string positionId, params int[] values)
        {
            state.Dice.Set(residentId, values);
            for (int i = 0; i < values.Length; i++)
                TestHelpers.AddDie(state, residentId, positionId);
        }

        private static void Evening(GameState state)
        {
            state.Phase = Phase.Evening;
            EveningPhaseSystem.ApplyPhase(state);
        }

        // ---------- materiał ----------

        [Test]
        public void Upkeep_PaidOncePerDay_NotPerDie()
        {
            GameState state = DayState();
            Put(state, 0, "farm", 4, 4);
            Put(state, 1, "farm", 4);
            Put(state, 2, "well", 4);

            Assert.AreEqual((2, 2), (ActionRules.CostToday(state, ResourceType.Wood), ActionRules.CostToday(state, ResourceType.Stone)));
            Assert.AreEqual(-2, ResourceForecastSystem.MaterialBalance(state, ResourceType.Wood));
            Evening(state);

            Assert.AreEqual((18, 18), (state.Storehouse.Wood.CurrentAmount, state.Storehouse.Stone.CurrentAmount));
            Assert.AreEqual((2, 2), (state.EveningReport.UsedWood, state.EveningReport.UsedStone));
        }

        [Test]
        public void Upkeep_NobodyWorks_NothingPaid()
        {
            GameState state = DayState();
            Evening(state);
            Assert.AreEqual((20, 20), (state.Storehouse.Wood.CurrentAmount, state.Storehouse.Stone.CurrentAmount));
        }

        // Bez drewna oczko daje 1 zamiast 2; premia progu zostaje, a resztka materiału nie przepada.
        [Test]
        public void Upkeep_MissingMaterial_HalvesPipsOnly()
        {
            GameState state = DayState(wood: 1);
            Put(state, 0, "farm", 4, 3);

            StationYield farm = ProductionRules.Station(state, "farm");
            Assert.AreEqual((7, 2, 9, 0, true), (farm.Base, farm.Bonus, farm.Total, farm.Upkeep, farm.UpkeepMissing));
            Evening(state);

            Assert.AreEqual(1, state.Storehouse.Wood.CurrentAmount);
            CollectionAssert.AreEqual(new[] { "farm" }, state.EveningReport.UnsuppliedPositionIds);
        }

        // Kto pierwszy, ten lepszy: ognisko nie zabierze drewna zajętego przez Uprawę, a Uprawa nie odbierze go ognisku.
        [Test]
        public void Upkeep_SharesStockWithActions()
        {
            GameState state = DayState(wood: 5);
            Put(state, 0, "farm", 4);
            Assert.AreEqual(AssignBlockReason.NotEnoughResources, AssignmentRules.BlockReasonAny(state, 1, "campfire"));

            state = DayState(wood: 5);
            TestHelpers.Assign(state, 1, "campfire");
            Put(state, 0, "farm", 4);
            Assert.IsTrue(ProductionRules.Station(state, "farm").UpkeepMissing);
        }

        // Drewno wyrąbane dziś przychodzi wieczorem, więc dzisiejszej Uprawie już nie pomoże.
        [Test]
        public void Upkeep_TodaysWoodDoesNotCount()
        {
            GameState state = DayState(wood: 0);
            Put(state, 0, "farm", 4);
            Put(state, 1, "lumber", 6);
            Evening(state);

            Assert.AreEqual(4, state.EveningReport.ProducedFood);
            Assert.AreEqual(8, state.Storehouse.Wood.CurrentAmount);
        }

        [Test]
        public void Stove_FarmUsesOneWood()
        {
            GameState state = DayState();
            state.SettlementUpgrades.Add("stove");
            Put(state, 0, "farm", 4);
            Assert.AreEqual(1, ProductionRules.Station(state, "farm").Upkeep);
        }

        // ---------- premie i złoża ----------

        [TestCase(new[] { 3, 4 }, 0)]
        [TestCase(new[] { 3, 3 }, 4)]
        [TestCase(new[] { 3, 3, 3 }, 4)]
        [TestCase(new[] { 3, 3, 3, 3 }, 8)]
        [TestCase(new[] { 2, 5, 2, 5 }, 8)]
        public void Lumber_PairsGiveBonus(int[] rolls, int expected)
        {
            Assert.AreEqual(expected, ProductionRules.SpecialBonus(GameContent.CreatePrototype().FindPosition("lumber"), rolls));
        }

        [TestCase(new[] { 4, 4 }, 0)]
        [TestCase(new[] { 5, 6, 1 }, 4)]
        public void Quarry_HighDiceGiveBonus(int[] rolls, int expected)
        {
            Assert.AreEqual(expected, ProductionRules.SpecialBonus(GameContent.CreatePrototype().FindPosition("quarry"), rolls));
        }

        // Para może leżeć od dwóch osób; podpowiedź "ile dołoży kość" widzi ją od razu.
        [Test]
        public void Lumber_PairAcrossResidents_InDieGain()
        {
            GameState state = DayState();
            Put(state, 0, "lumber", 3);
            state.Dice.Set(1, new[] { 3 });

            Assert.AreEqual(3 + 4 + 2, ProductionRules.DieGain(state, state.Residents[1], 0, "lumber"), "oczka, para i prog 6");
        }

        [Test]
        public void Deposit_ShrinksByOutput_ThenHalfYield()
        {
            GameState state = DayState();
            state.Deposits.Set("lumber", 10);
            Put(state, 0, "lumber", 6, 5, 4); // 15 oczek + próg 5 = 20

            StationYield lumber = ProductionRules.Station(state, "lumber");
            Assert.AreEqual((10, 5, 15), (lumber.FromDeposit, lumber.DepletedLoss, lumber.Total));
            Evening(state);

            Assert.AreEqual(0, state.Deposits.Left("lumber"));
            Assert.AreEqual(35, state.Storehouse.Wood.CurrentAmount);
            Assert.AreEqual(10, ProductionRules.Station(state, "lumber").Total, "jutro z pustego zloza polowa");
        }

        [Test]
        public void Deposit_OnlyLumberAndQuarry_StartFromConfig()
        {
            GameState state = DayState();
            Assert.AreEqual(state.Config.DepositStart, state.Deposits.Left("lumber"));
            Assert.AreEqual(state.Config.DepositStart, state.Deposits.Left("quarry"));
            Assert.IsNull(state.Deposits.Left("farm"));
            Assert.IsNull(state.Deposits.Left("well"));
        }

        [Test]
        public void Deposit_MappedSectorWithResource_AddsToMatchingPosition()
        {
            GameState state = DayState(); // wszystkie sektory z kamieniem
            Sector sector = state.Labyrinth.All.First(s => !s.IsBase);

            DepositSystem.SectorMapped(state, sector);

            Assert.AreEqual(state.Config.DepositStart + state.Config.DepositPerSector, state.Deposits.Left("quarry"));
            Assert.AreEqual(state.Config.DepositStart, state.Deposits.Left("lumber"));
            Assert.AreEqual(state.Config.DepositPerSector, DepositRules.GainFrom(state, state.Content.FindPosition("quarry"), sector));
            Assert.AreEqual(0, DepositRules.GainFrom(state, state.Content.FindPosition("lumber"), sector));
            Assert.AreEqual(0, DepositRules.GainFrom(state, state.Content.FindPosition("farm"), sector));
        }

        // ---------- porcje ----------

        [TestCase(FoodPortion.Modest, 15)]
        [TestCase(FoodPortion.Normal, 25)]
        [TestCase(FoodPortion.Lavish, 40)]
        public void Portion_ChangesFoodOnly(FoodPortion portion, int food)
        {
            GameState state = DayState();
            int water = ConsumptionRules.NeededWater(state);
            state.Portion = portion;
            Assert.AreEqual((food, water), (ConsumptionRules.NeededFood(state), ConsumptionRules.NeededWater(state)));
        }

        [TestCase(FoodPortion.Modest, 2)]
        [TestCase(FoodPortion.Normal, 4)]
        [TestCase(FoodPortion.Lavish, 7)]
        public void Portion_FrugalEatsOneLess(FoodPortion portion, int expected)
        {
            GameState state = DayState();
            TestHelpers.SetTrait(state, 0, "frugal");
            state.Portion = portion;
            Assert.AreEqual(expected, ConsumptionRules.Need(state, state.Residents[0], ResourceType.Food));
        }

        [TestCase(FoodPortion.Modest, 50)]
        [TestCase(FoodPortion.Normal, 35)]
        [TestCase(FoodPortion.Lavish, 20)]
        public void Portion_ChangesStress(FoodPortion portion, int expected)
        {
            GameState state = DayState();
            state.Residents[0].Stress = 40;
            state.Portion = portion;
            Evening(state);

            Assert.AreEqual(expected, state.Residents[0].Stress);
            Assert.AreEqual(portion, state.EveningReport.Portion);
        }

        // Obfita tylko, gdy starczy dla wszystkich; gdy plan się zmieni i zabraknie, osada je zwykłą porcję.
        [Test]
        public void Portion_LavishNeedsFoodForEveryone()
        {
            GameState state = DayState(food: 39);
            Assert.IsFalse(PortionRules.CanChoose(state, FoodPortion.Lavish));
            Assert.Throws<InvalidOperationException>(() => new SetPortionCommand(FoodPortion.Lavish).Execute(state));

            Put(state, 0, "farm", 1);
            new SetPortionCommand(FoodPortion.Lavish).Execute(state);
            Assert.AreEqual(40, ConsumptionRules.NeededFood(state));

            state.Assignments.Clear();
            Assert.AreEqual(25, ConsumptionRules.NeededFood(state));
        }

        [Test]
        public void Portion_ChangesFreelyAndMorningReset()
        {
            GameState state = DayState();
            var command = new SetPortionCommand(FoodPortion.Modest);
            command.Execute(state);
            Assert.AreEqual(FoodPortion.Modest, state.Portion);
            new SetPortionCommand(FoodPortion.Normal).Execute(state);
            Assert.AreEqual(FoodPortion.Normal, state.Portion);

            command.Execute(state);
            PhaseSystem.NextPhase(state);
            Assert.IsFalse(PortionRules.CanChoose(state, FoodPortion.Lavish), "wieczorem za pozno");
            PhaseSystem.NextPhase(state);
            Assert.AreEqual(FoodPortion.Normal, state.Portion);
        }

        // Skromna porcja ratuje przed Głodem, gdy na zwykłą nie starcza.
        [Test]
        public void Portion_ModestAvoidsHunger()
        {
            GameState state = DayState(food: 15);
            Assert.IsTrue(RationRules.IsShortage(state));
            new SetPortionCommand(FoodPortion.Modest).Execute(state);
            Assert.IsFalse(RationRules.IsShortage(state));
            Evening(state);
            CollectionAssert.IsEmpty(state.EveningReport.HungryResidentIds);
        }

        // ---------- magazyn ----------

        [TestCase("granary", ResourceType.Food)]
        [TestCase("cistern", ResourceType.Water)]
        public void StorageUpgrade_RaisesCapacity(string upgradeId, ResourceType resource)
        {
            GameState state = DayState();
            int before = state.Storehouse.Get(resource).Capacity;
            ConstructionSystem.Install(state, state.Content.FindSettlementUpgrade(upgradeId));
            Assert.AreEqual(before + 50, state.Storehouse.Get(resource).Capacity);
        }

        // Zapis: porcja, złoża i zapas ponad zwykłą pojemność wracają bez strat.
        [Test]
        public void Save_KeepsPortionDepositsAndExtraStorage()
        {
            GameState state = DayState(random: new SeededRandom(3));
            ConstructionSystem.Install(state, state.Content.FindSettlementUpgrade("granary"));
            state.Storehouse.Food.AddResource(1000);
            state.Portion = FoodPortion.Modest;
            state.Deposits.Set("quarry", 7);
            state.EveningReport = new EveningReport(1, 1, 0, 1, 1, 0, 0, 0, 0, eventLostFood: 9, usedWood: 2, usedStone: 3,
                portion: FoodPortion.Lavish, unsuppliedPositionIds: new[] { "well" });

            var plan = new ExpeditionPlan(MissionType.Mapping, 1, new[] { 0, 1 });
            state.Expeditions.Add(new Expedition(1, plan, ExpeditionRules.Estimate(state, plan), new EquipmentItem[0])
            {
                Result = new ExpeditionResult(true, ResourceType.Stone, 0, 0, 0, 0, 0, depositGain: 40)
            });

            string json = JsonUtility.ToJson(SaveMapper.ToData(state));
            GameState loaded = SaveMapper.ToState(JsonUtility.FromJson<SaveData>(json), GameContent.CreatePrototype());

            Assert.AreEqual(40, loaded.Expeditions[0].Result.DepositGain);
            Assert.AreEqual(state.Storehouse.Food.CurrentAmount, loaded.Storehouse.Food.CurrentAmount);
            Assert.AreEqual(FoodPortion.Modest, loaded.Portion);
            Assert.AreEqual(7, loaded.Deposits.Left("quarry"));
            Assert.AreEqual(60, loaded.Deposits.Left("lumber"));
            Assert.AreEqual((9, 2, 3, FoodPortion.Lavish), (loaded.EveningReport.EventLostFood, loaded.EveningReport.UsedWood,
                loaded.EveningReport.UsedStone, loaded.EveningReport.Portion));
            CollectionAssert.AreEqual(new[] { "well" }, loaded.EveningReport.UnsuppliedPositionIds);
        }
    }
}
