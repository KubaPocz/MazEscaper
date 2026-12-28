using System.Collections.Generic;
using Core;

namespace Simulation
{
    /// <summary>
    /// Rola: Warsztat i wyposażenie wypraw w grze bota (GDD 4.10): co zrobić z posiadanych części, kto to zrobi i co zabrać.
    /// Robi najpierw to, co pomaga na zagrożenia widoczne na mapie, a osada jeszcze tego nie ma. Wagi jawne, ROBOCZE.
    /// Zmienia: nic (daje komendy). Używane przez: SimpleBot.
    /// </summary>
    public static class WorkshopPlanner
    {
        private const double PerHazard = 1;
        private const double MinCraftValue = 2;
        // Część ze schematu to dwa dni pracy do przedmiotu, więc musi być wyraźnie bardziej potrzebny.
        private const double MinPartValue = 4;
        // Naprawa daje jedno użycie za dzień pracy, więc tylko dla przedmiotu, który ma teraz dużo do roboty.
        private const double MinRepairValue = 5;
        private const int SpareTimeWanted = 3;
        // Ulepszenia od najbardziej przydatnych: więcej użyć, czas, wolne miejsce, spokój, niespodzianki, reszta.
        private static readonly string[] UpgradeOrder = { "plate", "spring", "strap", "cloth", "hook", "bulb", "glass", "wire" };

        public static IEnumerable<ICommand> Craft(GameState state)
        {
            ActionDefinition workshop = WorkshopRules.Action(state.Content);
            Resident crafter = workshop != null ? ChooseCrafter(state, workshop.Id) : null;
            if (crafter == null)
                yield break;
            WorkshopOrder order = BestOrder(state, crafter) ?? BestRepair(state) ?? BestPart(state);
            if (order != null && WorkshopRules.CrafterBlockReason(state, order, crafter.Id) == AssignBlockReason.None)
                yield return new SetWorkshopOrderCommand(order, crafter.Id);
        }

        // Komplet na start: przedmiot, który najbardziej pomoże na to, co widać wokół osady.
        public static ICommand StartingKit(GameState state)
        {
            string best = null;
            double bestValue = 0;
            foreach (string id in state.StartingKits)
            {
                double value = CraftValue(state, state.Content.FindEquipment(id));
                if (best == null || value > bestValue)
                {
                    best = id;
                    bestValue = value;
                }
            }
            return new ChooseStartingKitCommand(best);
        }

        // Co bierze ekipa: najpierw to, co pomoże na zagrożenia celu, aż do wyczerpania miejsc.
        public static List<int> Gear(GameState state, MissionType mission, Sector target, List<int> crew)
        {
            ExpeditionEstimate bare = ExpeditionRules.Estimate(state, new ExpeditionPlan(mission, target.Id, crew));
            var wanted = new List<(EquipmentItem item, double value)>();
            foreach (EquipmentItem item in state.Equipment.All)
            {
                double value = GearValue(state, item, mission, target, bare);
                if (value > 0)
                    wanted.Add((item, value));
            }
            wanted.Sort((a, b) => a.value != b.value ? b.value.CompareTo(a.value) : a.item.Id.CompareTo(b.item.Id));
            var gear = new List<int>();
            foreach ((EquipmentItem item, double _) in wanted)
            {
                gear.Add(item.Id);
                if (EquipmentRules.BlockReason(state, gear, crew.Count) != ExpeditionBlockReason.None)
                    gear.RemoveAt(gear.Count - 1);
            }
            return gear;
        }

        // Kto może poświęcić dzień: najpierw Majsterkowicz, potem zmęczony (Zmęczenie zniknie), potem ten z najgorszymi kośćmi.
        private static Resident ChooseCrafter(GameState state, string workshopId)
        {
            Resident best = null;
            double bestValue = 0;
            foreach (Resident resident in ExpeditionRules.AtHome(state))
            {
                if (StatusRules.IsBlocked(resident, workshopId) || !AssignmentRules.CanAssignAny(state, resident.Id, AssignmentPlan.RestId))
                    continue;
                double value = 10 * WorkshopRules.UpgradeSlots(state, resident, null) + (StatusRules.Has(resident, StatusIds.Fatigue) ? 5 : 0);
                foreach (int die in DiceRules.FreeDice(state, resident.Id))
                    value -= 0.1 * DiceRules.RawValue(state, resident.Id, die);
                if (best == null || value > bestValue)
                {
                    best = resident;
                    bestValue = value;
                }
            }
            return best;
        }

        private static WorkshopOrder BestOrder(GameState state, Resident crafter)
        {
            EquipmentDefinition best = null;
            double bestValue = MinCraftValue;
            foreach (EquipmentDefinition item in state.Content.Equipment)
            {
                if (state.Equipment.Count(item.Id) > 0 || !WorkshopRules.HasRecipe(state, item) || !WorkshopRules.HasMaterial(state, new WorkshopOrder(item.Id)))
                    continue;
                double value = CraftValue(state, item);
                if (value > bestValue)
                {
                    best = item;
                    bestValue = value;
                }
            }
            if (best == null)
                return null;
            int slots = WorkshopRules.UpgradeSlots(state, crafter, best);
            var upgrades = new List<string>();
            foreach (string part in UpgradeOrder)
            {
                if (upgrades.Count < slots && WorkshopRules.UpgradeBlockReason(state, best, upgrades, part) == WorkshopBlockReason.None)
                    upgrades.Add(part);
            }
            return WorkshopRules.CreateOrder(state.Content, best.Id, upgrades);
        }

        // Naprawa używanej sztuki, gdy osada ma część z jej przepisu, a przedmiot wciąż się przyda.
        private static WorkshopOrder BestRepair(GameState state)
        {
            WorkshopOrder best = null;
            double bestValue = MinRepairValue;
            foreach (EquipmentItem item in state.Equipment.All)
            {
                foreach (string part in item.Definition.RecipePartIds)
                {
                    WorkshopOrder order = WorkshopOrder.ForRepair(item.Id, part);
                    double value = CraftValue(state, item.Definition);
                    if (value <= bestValue || WorkshopRules.BlockReason(state, order) != WorkshopBlockReason.None)
                        continue;
                    best = order;
                    bestValue = value;
                }
            }
            return best;
        }

        // Jedyna brakująca część najbardziej potrzebnego przedmiotu, gdy osada ma do niej schemat i surowce.
        private static WorkshopOrder BestPart(GameState state)
        {
            WorkshopOrder best = null;
            double bestValue = MinPartValue;
            foreach (EquipmentDefinition item in state.Content.Equipment)
            {
                List<string> missing = WorkshopRules.MissingParts(state, item);
                if (state.Equipment.Count(item.Id) > 0 || missing.Count != 1)
                    continue;
                WorkshopOrder order = WorkshopOrder.ForPart(missing[0]);
                if (WorkshopRules.BlockReason(state, order) != WorkshopBlockReason.None)
                    continue;
                double value = CraftValue(state, item);
                if (value > bestValue)
                {
                    best = order;
                    bestValue = value;
                }
            }
            return best;
        }

        // Ile zagrożeń, do których osada może teraz iść, rozwiąże ten przedmiot, i co daje poza nimi.
        private static double CraftValue(GameState state, EquipmentDefinition item)
        {
            double value = Always(item);
            foreach (Sector sector in state.Labyrinth.All)
            {
                bool target = LabyrinthRules.IsFrontier(state.Labyrinth, sector) || (sector.IsKnown && sector.LootRemaining > 0);
                if (!sector.IsBase && target)
                    value += PerHazard * Answered(state, sector, item);
            }
            return value;
        }

        private static double Always(EquipmentDefinition item)
        {
            return (item.ExtraTime > 0 ? 3 : 0) + (item.StopsWound ? 3 : 0) + (item.NightRest ? 1.5 : 0) + (item.LootPercent > 0 ? 1 : 0)
                + (item.ScoutsNeighbours ? 0.5 : 0) + 1;
        }

        private static double GearValue(GameState state, EquipmentItem item, MissionType mission, Sector target, ExpeditionEstimate bare)
        {
            EquipmentDefinition definition = item.Definition;
            double value = 3 * Answered(state, target, definition);
            bool shortOfTime = bare.Days > 1 || bare.TimeLimit - bare.TotalTime < SpareTimeWanted;
            if (definition.WorksWholeExpedition)
            {
                // Traci użycie na każdej wyprawie, więc tylko gdy naprawdę pomoże.
                if (definition.ExtraTime > 0 && shortOfTime)
                    value += 2.5;
                if (definition.LootPercent > 0 && mission == MissionType.Gathering && target.LootResource != ResourceType.Parts)
                    value += 1;
                if (definition.ScoutsNeighbours && mission == MissionType.Mapping)
                    value += 1;
                return value;
            }
            if (definition.StopsWound)
                value += 2;
            if (definition.NightRest && bare.Days > 1)
                value += 2.5;
            // Reszta wraca nieużyta, więc przyda się na niespodziankę.
            return value + 0.5;
        }

        private static int Answered(GameState state, Sector target, EquipmentDefinition item)
        {
            int answered = 0;
            foreach (ExpeditionEventDefinition hazard in HazardRules.Of(state.Content, target))
            {
                foreach (ExpeditionOptionDefinition option in hazard.Options)
                {
                    if (option.AcceptsEquipment(item.Id))
                    {
                        answered++;
                        break;
                    }
                }
            }
            return answered;
        }
    }
}
