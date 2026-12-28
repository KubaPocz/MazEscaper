using System.Collections.Generic;
using System.Linq;
using Core;
using NUnit.Framework;
using Simulation;
using UnityEngine;

namespace Tests
{
    // Losowe gry przez wszystkie komendy gracza: stan ma być zawsze poprawny, zapis wierny, a cofnięcie dokładne.
    public class GameConsistencyTests
    {
        private const int Seeds = 10;

        private static string Snapshot(GameState state)
        {
            return JsonUtility.ToJson(SaveMapper.ToData(state));
        }

        [Test]
        public void RandomGames_StayConsistent_SaveAndUndoAreExact()
        {
            for (int seed = 1; seed <= Seeds; seed++)
                Play(seed);
        }

        private static void Play(int seed)
        {
            GameContent content = GameContent.CreatePrototype();
            var state = new GameState(new GameConfig(), new SeededRandom(seed), content);
            var bot = new RandomBot(seed);
            var random = new SeededRandom(seed * 31);
            while (!state.IsOver)
            {
                string at = $"seed {seed}, dzień {state.CurrentDay} {state.Phase}";
                Choices(state, random, at);
                foreach (ICommand command in bot.Commands(state))
                {
                    string before = Snapshot(state);
                    command.Execute(state);
                    if (command is IUndoableCommand undoable)
                    {
                        string after = Snapshot(state);
                        Assert.IsTrue(undoable.CanUndo(state), at);
                        undoable.Undo(state);
                        Assert.AreEqual(before, Snapshot(state), $"{at}: cofnięcie {command.GetType().Name}");
                        command.Execute(state);
                        Assert.AreEqual(after, Snapshot(state), $"{at}: ponowienie {command.GetType().Name}");
                    }
                    CheckState(state, at);
                }
                Assert.AreEqual(PhaseBlockReason.None, PhaseRules.BlockReason(state), at);

                GameState loaded = SaveMapper.ToState(SaveMapper.ToData(state), content);
                Assert.AreEqual(Snapshot(state), Snapshot(loaded), $"{at}: wczytany stan");
                EveningCosts(state, at);
                new AdvancePhaseCommand().Execute(state);
                new AdvancePhaseCommand().Execute(loaded);
                Assert.AreEqual(Snapshot(state), Snapshot(loaded), $"{at}: gra po wczytaniu toczy się tak samo");
                CheckState(state, at);
            }
        }

        // Wybory, których bot losowy nie robi: porcja, racje, przerzut, budowa i zlecenie Warsztatu.
        private static void Choices(GameState state, IRandom random, string at)
        {
            if (state.Phase != Phase.Day || ExpeditionEventRules.PendingDecision(state) != null)
                return;
            foreach (Resident resident in ExpeditionRules.AtHome(state))
            {
                if (DiceRules.CanReroll(state, resident.Id, 0) && random.Chance(0.5f))
                    new RerollDieCommand(resident.Id, 0).Execute(state);
            }
            List<WorkshopOrder> orders = state.Content.Equipment.Select(item => WorkshopRules.CreateOrder(state.Content, item.Id))
                .Concat(state.Content.Parts.Select(part => WorkshopOrder.ForPart(part.Id)))
                .Concat(state.Equipment.All.SelectMany(item => item.Definition.RecipePartIds.Select(id => WorkshopOrder.ForRepair(item.Id, id))))
                .Where(order => WorkshopRules.BlockReason(state, order) == WorkshopBlockReason.None).ToList();
            foreach (Resident resident in ExpeditionRules.AtHome(state))
            {
                if (orders.Count == 0 || state.Assignments.DiceUsedBy(resident.Id) > 0)
                    continue;
                WorkshopOrder order = orders[random.NextInt(0, orders.Count)];
                if (WorkshopRules.CrafterBlockReason(state, order, resident.Id) == AssignBlockReason.None)
                    new SetWorkshopOrderCommand(order, resident.Id).Execute(state);
            }
            foreach (SettlementUpgradeDefinition upgrade in state.Content.SettlementUpgrades)
            {
                if (SettlementUpgradeRules.BlockReason(state, upgrade.Id) == ConstructionBlockReason.None && random.Chance(0.3f))
                    new StartConstructionCommand(upgrade.Id).Execute(state);
            }
            foreach (FoodPortion portion in System.Enum.GetValues(typeof(FoodPortion)))
            {
                if (PortionRules.CanChoose(state, portion) && random.Chance(0.3f))
                    new SetPortionCommand(portion).Execute(state);
            }
            foreach (Resident resident in state.Residents)
            {
                if (RationRules.CanToggleRation(state, resident.Id) && random.Chance(0.5f))
                    new ToggleRationCommand(resident.Id).Execute(state);
            }
            CheckState(state, at);
        }

        // Dzisiejsze czynności i Warsztat muszą mieć z czego zapłacić wieczorem.
        private static void EveningCosts(GameState state, string at)
        {
            if (state.Phase != Phase.Day)
                return;
            foreach (ResourceType resource in new[] { ResourceType.Wood, ResourceType.Stone })
                Assert.LessOrEqual(ActionRules.CostToday(state, resource), state.Storehouse.Get(resource).CurrentAmount, $"{at}: {resource}");
        }

        private static void CheckState(GameState state, string at)
        {
            foreach (ResourceType resource in new[] { ResourceType.Food, ResourceType.Water, ResourceType.Wood, ResourceType.Stone, ResourceType.Medicine })
            {
                ResourceStore store = state.Storehouse.Get(resource);
                Assert.That(store.CurrentAmount, Is.InRange(0, store.Capacity), $"{at}: {resource}");
            }
            foreach (Resident resident in state.Residents)
            {
                Assert.That(resident.Stress, Is.InRange(0, state.Config.MaxStress), at);
                Assert.AreEqual(resident.Statuses.Count, resident.Statuses.Select(status => status.Definition.Id).Distinct().Count(),
                    $"{at}: podwójny status, {resident.Name}");
                if (ExpeditionRules.IsAwayToday(state, resident.Id))
                    Assert.AreEqual(0, state.Assignments.DiceUsedBy(resident.Id), $"{at}: {resident.Name} pracuje, będąc w labiryncie");
            }
            Assert.LessOrEqual(ExpeditionRules.ActiveCount(state), state.Config.MaxActiveExpeditions, at);
            Assert.IsTrue(state.Parts.All.All(part => part.Value >= 0), at);
            // Element ucieczki, którego nikt jeszcze nie wyjął, zawsze da się zdobyć.
            Sector chamber = EscapeRules.Find(state.Labyrinth, SectorLocation.MechanismChamber);
            Assert.AreEqual(state.EscapeElementsFound == 0, chamber.HasEscapeElement, at);
        }
    }
}
