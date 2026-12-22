using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: wspólna pula kości ekipy na dziś (prototyp 2.0, Etap 4): kości i przerzuty, które zostały.
    /// Kość wskazuje się indeksem; indeks nie zmienia się do następnego rzutu, także gdy kość jest wydana.
    /// Same dane. Rzuca i wydaje ExpeditionDiceSystem, reguły są w ExpeditionDiceRules.
    /// </summary>
    public class ExpeditionDicePool
    {
        private readonly List<PoolDie> dice = new List<PoolDie>();

        public IReadOnlyList<PoolDie> Dice
        {
            get { return dice; }
        }

        public int RerollsLeft { get; internal set; }

        // Kości, których można jeszcze użyć.
        public int FreeCount
        {
            get
            {
                int count = 0;
                foreach (PoolDie die in dice)
                {
                    if (!die.Spent)
                        count++;
                }
                return count;
            }
        }

        public bool IsFree(int index)
        {
            return index >= 0 && index < dice.Count && !dice[index].Spent;
        }

        public void Set(IEnumerable<PoolDie> rolled, int rerolls)
        {
            dice.Clear();
            dice.AddRange(rolled);
            RerollsLeft = rerolls;
        }
    }
}
