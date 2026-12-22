using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: kości wszystkich mieszkańców na dziś. Kto nie rzucał (wyprawa), nie ma wpisu i ma 0 kości.
    /// Same dane. Zmienia: DiceSystem (rano i przy przerzucie), SaveMapper (odczyt zapisu), testy.
    /// </summary>
    public class SettlementDice
    {
        private readonly SortedDictionary<int, ResidentDice> byResident = new SortedDictionary<int, ResidentDice>();

        public IEnumerable<ResidentDice> All
        {
            get { return byResident.Values; }
        }

        public ResidentDice Of(int residentId)
        {
            return byResident.TryGetValue(residentId, out ResidentDice dice) ? dice : null;
        }

        public int Count(int residentId)
        {
            ResidentDice dice = Of(residentId);
            return dice == null ? 0 : dice.Count;
        }

        public bool Has(int residentId, int dieIndex)
        {
            return dieIndex >= 0 && dieIndex < Count(residentId);
        }

        public int Value(int residentId, int dieIndex)
        {
            return Of(residentId)[dieIndex];
        }

        public void Set(int residentId, IReadOnlyList<int> values, int rerolls = 0)
        {
            byResident[residentId] = new ResidentDice(residentId, values, rerolls);
        }

        public void SetValue(int residentId, int dieIndex, int value)
        {
            Of(residentId).SetValue(dieIndex, value);
        }

        public void Clear()
        {
            byResident.Clear();
        }
    }
}
