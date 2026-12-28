using System;

namespace Core
{
    /// <summary>
    /// Rola: odwołuje wyprawę, która jeszcze nie wyruszyła (ten sam wieczór): zapasy i wyposażenie wracają do magazynu.
    /// Cofnięcie przywraca wyprawę i znowu pobiera zapasy.
    /// Widok sprawdza wcześniej CanCancel; niedozwolone wykonanie to błąd programisty.
    /// </summary>
    public class CancelExpeditionCommand : IUndoableCommand
    {
        private readonly int expeditionId;
        private Expedition removed;
        private int index;

        public CancelExpeditionCommand(int expeditionId)
        {
            this.expeditionId = expeditionId;
        }

        public static bool CanCancel(GameState state, Expedition expedition)
        {
            return expedition != null && !expedition.IsFinished && expedition.DepartureDay > state.CurrentDay;
        }

        public void Execute(GameState state)
        {
            Expedition expedition = state.Expeditions.Find(e => e.Id == expeditionId);
            if (!CanCancel(state, expedition))
                throw new InvalidOperationException("Tej wyprawy nie można odwołać.");

            index = state.Expeditions.IndexOf(expedition);
            state.Expeditions.RemoveAt(index);
            state.Storehouse.Food.AddResource(expedition.FoodPacked);
            state.Storehouse.Water.AddResource(expedition.WaterPacked);
            foreach (EquipmentItem item in expedition.Items)
                state.Equipment.Add(item);
            removed = expedition;
        }

        public bool CanUndo(GameState state)
        {
            return removed != null;
        }

        public void Undo(GameState state)
        {
            if (removed == null)
                throw new InvalidOperationException("Nie ma czego cofnąć.");
            state.Storehouse.Food.RemoveResource(removed.FoodPacked);
            state.Storehouse.Water.RemoveResource(removed.WaterPacked);
            foreach (EquipmentItem item in removed.Items)
                state.Equipment.Remove(item.Id);
            state.Expeditions.Insert(Math.Min(index, state.Expeditions.Count), removed);
            removed = null;
        }
    }
}
