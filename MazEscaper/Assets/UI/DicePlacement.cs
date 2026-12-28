using System.Collections.Generic;

namespace UI
{
    /// <summary>
    /// Rola: szkic gracza w oknie decyzji: na której opcji leżą kości z puli, zanim ją zatwierdzi.
    /// To stan okna, nie gry (kości wydaje dopiero ResolveExpeditionEventCommand). Kość leży najwyżej na jednej opcji;
    /// gdy opcja mieści mniej kości, najstarsza z niej wraca do puli.
    /// Używane przez: ExpeditionDecisionView.
    /// </summary>
    public class DicePlacement
    {
        private readonly Dictionary<string, List<int>> placed = new Dictionary<string, List<int>>();

        public IReadOnlyList<int> On(string optionId)
        {
            return placed.TryGetValue(optionId, out List<int> dice) ? dice : (IReadOnlyList<int>)new int[0];
        }

        // Opcja, na której leży kość, albo null (kość w puli).
        public string OptionOf(int dieIndex)
        {
            foreach (KeyValuePair<string, List<int>> pair in placed)
            {
                if (pair.Value.Contains(dieIndex))
                    return pair.Key;
            }
            return null;
        }

        public void Put(int dieIndex, string optionId, int maxDice)
        {
            Remove(dieIndex);
            if (maxDice <= 0)
                return;
            if (!placed.TryGetValue(optionId, out List<int> dice))
                placed[optionId] = dice = new List<int>();
            while (dice.Count >= maxDice)
                dice.RemoveAt(0);
            dice.Add(dieIndex);
        }

        // Podpowiedziany zestaw zastępuje to, co leżało na opcji.
        public void Fill(string optionId, IReadOnlyList<int> dice)
        {
            placed.Remove(optionId);
            foreach (int die in dice)
                Put(die, optionId, int.MaxValue);
        }

        public void Remove(int dieIndex)
        {
            foreach (List<int> dice in placed.Values)
                dice.Remove(dieIndex);
        }

        public void Clear()
        {
            placed.Clear();
        }
    }
}
