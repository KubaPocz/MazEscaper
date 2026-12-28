using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: wysyła zaplanowaną wyprawę (GDD 2.2, 3.4): zapasy i wyposażenie schodzą z magazynu od razu, ekipa wyrusza
    /// następnego ranka (wymarsz zapisuje dziennik). Cofnięcie (tego samego wieczoru) oddaje je i usuwa wyprawę.
    /// Widok sprawdza wcześniej ExpeditionRules.Estimate; niedozwolone wykonanie to błąd programisty.
    /// </summary>
    public class PlanExpeditionCommand : IUndoableCommand
    {
        private readonly ExpeditionPlan plan;
        private Expedition expedition;

        public PlanExpeditionCommand(ExpeditionPlan plan)
        {
            this.plan = plan ?? throw new ArgumentNullException(nameof(plan));
        }

        public Expedition Expedition
        {
            get { return expedition; }
        }

        public void Execute(GameState state)
        {
            ExpeditionEstimate estimate = ExpeditionRules.Estimate(state, plan);
            if (!estimate.CanSend)
                throw new InvalidOperationException($"Wyprawy nie da się wysłać: {estimate.BlockReason}.");

            state.Storehouse.Food.RemoveResource(estimate.Food);
            state.Storehouse.Water.RemoveResource(estimate.Water);
            var items = new List<EquipmentItem>();
            foreach (int id in plan.ItemIds)
                items.Add(state.Equipment.Remove(id));
            expedition = new Expedition(NextId(state), plan, estimate, items);
            state.Expeditions.Add(expedition);
        }

        public bool CanUndo(GameState state)
        {
            return expedition != null && state.Expeditions.Contains(expedition);
        }

        public void Undo(GameState state)
        {
            if (expedition == null || !state.Expeditions.Remove(expedition))
                throw new InvalidOperationException("Nie ma czego cofnąć.");
            state.Storehouse.Food.AddResource(expedition.FoodPacked);
            state.Storehouse.Water.AddResource(expedition.WaterPacked);
            foreach (EquipmentItem item in expedition.Items)
                state.Equipment.Add(item);
            expedition = null;
        }

        private static int NextId(GameState state)
        {
            int max = 0;
            foreach (Expedition existing in state.Expeditions)
                max = Math.Max(max, existing.Id);
            return max + 1;
        }
    }
}
