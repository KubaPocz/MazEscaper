using System.Collections.Generic;
using Core;
using NUnit.Framework;
using UI;

namespace Tests
{
    // Pula kości ekipy w kulminacjach (Komora, brama): wymagania, podpowiadany zestaw, rzut, przerzut, szkic w oknie decyzji.
    // FakeRandom rzuca same jedynki (albo same szóstki z NextIntReturnsMax).
    public class ExpeditionDiceTests
    {
        private static readonly GridPosition North = new GridPosition(2, 1);

        private static ExpeditionDicePool Pool(params int[] values)
        {
            var pool = new ExpeditionDicePool();
            var dice = new List<PoolDie>();
            foreach (int value in values)
                dice.Add(new PoolDie(0, value));
            pool.Set(dice, 0);
            return pool;
        }

        private static GameState EveningState(IRandom random)
        {
            GameState state = TestHelpers.MakeState(random: random, content: TestHelpers.WoundContent("none"),
                labyrinth: TestHelpers.OpenLabyrinth());
            state.Phase = Phase.Evening;
            Sector chamber = state.Labyrinth.Get(North);
            chamber.Location = SectorLocation.MechanismChamber;
            chamber.HasEscapeElement = true;
            return state;
        }

        // Cel to Komora z elementem, a treść nie ma zdarzeń losowych: ekipa rano od razu staje przed mechanizmem i rzuca.
        private static Expedition Depart(GameState state, params string[] equipment)
        {
            var command = new PlanExpeditionCommand(new ExpeditionPlan(MissionType.Mapping, North, new[] { 0, 1 }, false, equipment));
            command.Execute(state);
            PhaseSystem.NextPhase(state);
            return command.Expedition;
        }

        // ---------- wymagania ----------

        [Test]
        public void Requirement_IsMetBy()
        {
            Assert.IsTrue(DiceRequirement.None.IsMetBy(new int[0]));
            Assert.IsFalse(DiceRequirement.None.IsMetBy(new[] { 6 }));
            Assert.IsTrue(DiceRequirement.Single(5).IsMetBy(new[] { 5 }));
            Assert.IsFalse(DiceRequirement.Single(5).IsMetBy(new[] { 4 }));
            Assert.IsFalse(DiceRequirement.Single(5).IsMetBy(new[] { 5, 5 }));
            Assert.IsTrue(DiceRequirement.Sum(9).IsMetBy(new[] { 4, 5 }));
            Assert.IsFalse(DiceRequirement.Sum(9).IsMetBy(new[] { 4, 4 }));
            Assert.IsTrue(DiceRequirement.Pair(3).IsMetBy(new[] { 3, 3 }));
            Assert.IsFalse(DiceRequirement.Pair(3).IsMetBy(new[] { 2, 2 }));
            Assert.IsFalse(DiceRequirement.Pair(1).IsMetBy(new[] { 2, 3 }));
        }

        [Test]
        public void Lowered_NeverBelowOne()
        {
            Assert.AreEqual(3, DiceRequirement.Single(5).Lowered(2).Value);
            Assert.AreEqual(1, DiceRequirement.Single(2).Lowered(5).Value);
            Assert.AreSame(DiceRequirement.None, DiceRequirement.None.Lowered(2));
        }

        [Test]
        public void Suggest_CheapestSet()
        {
            CollectionAssert.AreEqual(new[] { 2 }, ExpeditionDiceRules.Suggest(Pool(6, 2, 5), DiceRequirement.Single(4)));
            CollectionAssert.AreEquivalent(new[] { 1, 3 }, ExpeditionDiceRules.Suggest(Pool(5, 2, 5, 2), DiceRequirement.Pair()));
            CollectionAssert.AreEquivalent(new[] { 0, 2 }, ExpeditionDiceRules.Suggest(Pool(5, 2, 5, 2), DiceRequirement.Pair(3)));
            CollectionAssert.AreEquivalent(new[] { 0, 2 }, ExpeditionDiceRules.Suggest(Pool(6, 5, 3), DiceRequirement.Sum(9)), "dokladnie 9");
            CollectionAssert.IsEmpty(ExpeditionDiceRules.Suggest(Pool(6), DiceRequirement.None));
        }

        [Test]
        public void Suggest_NullWhenPoolTooWeak_IgnoresSpent()
        {
            ExpeditionDicePool pool = Pool(6, 3);
            Assert.IsNull(ExpeditionDiceRules.Suggest(pool, DiceRequirement.Pair()));
            Assert.IsNull(ExpeditionDiceRules.Suggest(pool, DiceRequirement.Sum(10)));

            pool.Set(new List<PoolDie> { new PoolDie(0, 6, spent: true), new PoolDie(0, 3) }, 0);
            Assert.IsNull(ExpeditionDiceRules.Suggest(pool, DiceRequirement.Single(4)));
            Assert.AreEqual(1, pool.FreeCount);
        }

        // ---------- rzut ----------

        [Test]
        public void Chamber_RollsThreeDicePerMember()
        {
            Expedition expedition = Depart(EveningState(new FakeRandom()));

            Assert.AreEqual(6, expedition.Dice.Dice.Count);
            Assert.AreEqual(0, expedition.Dice.Dice[0].OwnerId);
            Assert.AreEqual(1, expedition.Dice.Dice[5].OwnerId);
        }

        [Test]
        public void Chamber_StatusesLowerPool()
        {
            GameState state = EveningState(new FakeRandom { NextIntReturnsMax = true });
            state.Residents[0].Statuses.Add(new ResidentStatus(state.Content.FindStatus(StatusIds.Fatigue), null));
            state.Residents[1].Stress = 50;

            Expedition expedition = Depart(state);

            Assert.AreEqual(5, expedition.Dice.Dice.Count, "Zmeczenie: kosc mniej");
            Assert.AreEqual(6, expedition.Dice.Dice[0].Value);
            Assert.AreEqual(5, expedition.Dice.Dice[4].Value, "stres 50%: oczko mniej");
        }

        // Zwykłe zdarzenia są bez kości: pula powstaje dopiero w kulminacji.
        [Test]
        public void OrdinaryEvent_HasNoDice()
        {
            GameState state = EveningState(new FakeRandom());
            state.Labyrinth.Get(North).HasEscapeElement = false;

            Assert.AreEqual(0, Depart(state).Dice.Dice.Count);
            foreach (ExpeditionEventDefinition definition in GameContent.CreatePrototype().ExpeditionEvents)
                Assert.AreEqual(definition.Kind == ExpeditionEventKind.MechanismChamber || definition.Kind == ExpeditionEventKind.FinalGate,
                    definition.UsesDice, definition.Id);
        }

        [Test]
        public void Reroll_UsesRerollOnce_OnlyFreeDice()
        {
            var random = new FakeRandom();
            GameState state = EveningState(random);
            Expedition expedition = Depart(state);
            Assert.IsFalse(ExpeditionDiceRules.CanReroll(state, expedition, 0), "bez przerzutow");

            TestHelpers.SetPool(expedition, 1, 2);
            expedition.Dice.Set(new List<PoolDie>(expedition.Dice.Dice), 1);
            ExpeditionDiceSystem.Spend(expedition, new[] { 1 });
            Assert.IsFalse(ExpeditionDiceRules.CanReroll(state, expedition, 1), "wydana");
            random.NextIntReturnsMax = true;

            new RerollPoolDieCommand(expedition.Id, 0).Execute(state);

            Assert.AreEqual(6, expedition.Dice.Dice[0].Value);
            Assert.AreEqual(0, expedition.Dice.RerollsLeft);
            Assert.Throws<System.InvalidOperationException>(() => new RerollPoolDieCommand(expedition.Id, 0).Execute(state));
        }

        [Test]
        public void Pool_SurvivesSaveAndLoad()
        {
            GameState state = EveningState(new SeededRandom(7));
            state.Equipment.Add("rope", 2);
            Expedition expedition = Depart(state, "rope");
            expedition.Dice.Set(new List<PoolDie> { new PoolDie(1, 5, true), new PoolDie(null, 3) }, 1);
            state.WorkshopItemId = "backpack";

            GameState loaded = SaveMapper.ToState(SaveMapper.ToData(state), state.Content);
            Expedition copy = ExpeditionRules.FindActive(loaded);

            Assert.AreEqual(2, copy.Dice.Dice.Count);
            Assert.AreEqual(1, copy.Dice.Dice[0].OwnerId);
            Assert.IsTrue(copy.Dice.Dice[0].Spent);
            Assert.IsNull(copy.Dice.Dice[1].OwnerId);
            Assert.AreEqual(3, copy.Dice.Dice[1].Value);
            Assert.AreEqual(1, copy.Dice.RerollsLeft);
            CollectionAssert.AreEqual(new[] { "rope" }, copy.EquipmentIds);
            Assert.AreEqual(1, loaded.Equipment.Count("rope"));
            Assert.AreEqual("backpack", loaded.WorkshopItemId);
        }

        // ---------- szkic w oknie decyzji ----------

        [Test]
        public void Placement_DieOnOneOption_OldestLeavesFullOption()
        {
            var placement = new DicePlacement();
            placement.Put(0, "a", 1);
            placement.Put(1, "a", 1);
            CollectionAssert.AreEqual(new[] { 1 }, placement.On("a"));
            Assert.IsNull(placement.OptionOf(0));

            placement.Put(1, "b", 2);
            CollectionAssert.IsEmpty(placement.On("a"));
            Assert.AreEqual("b", placement.OptionOf(1));

            placement.Fill("b", new[] { 2, 3 });
            CollectionAssert.AreEqual(new[] { 2, 3 }, placement.On("b"));
            placement.Remove(2);
            CollectionAssert.AreEqual(new[] { 3 }, placement.On("b"));
        }

        [Test]
        public void OptionStatus_SaysWhatIsMissing()
        {
            GameState state = TestHelpers.MakeState();
            var option = new ExpeditionOptionDefinition("o", "O", "", new ExpeditionEffect(""), DiceRequirement.Sum(11));
            string Status(int[] values, ExpeditionChoiceBlockReason reason) =>
                UiExpeditionText.OptionStatus(state, null, option, option.Requirement, values, null, reason);

            Assert.AreEqual("brakuje 4", Status(new[] { 5, 2 }, ExpeditionChoiceBlockReason.None));
            Assert.AreEqual("wystarczy", Status(new[] { 5, 6 }, ExpeditionChoiceBlockReason.None));
            Assert.AreEqual("za slabe kosci w puli", Status(new int[0], ExpeditionChoiceBlockReason.DiceNotEnough));
        }
    }
}
