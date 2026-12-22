using System;

namespace Core
{
    /// <summary>
    /// Rola: próg plonu stanowiska: od tylu oczek łącznie dochodzi premia Bonus (liczy się tylko najwyższy osiągnięty).
    /// Pola publiczne, bo config zapisuje i pokazuje w Inspectorze Unity.
    /// </summary>
    [Serializable]
    public struct YieldThreshold
    {
        public int Pips;
        public int Bonus;

        public YieldThreshold(int pips, int bonus)
        {
            Pips = pips;
            Bonus = bonus;
        }
    }
}
