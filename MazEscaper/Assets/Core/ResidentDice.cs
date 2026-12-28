using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: kości jednego mieszkańca na dziś (prototyp 2.0, Etap 2): wartości wyrzucone rano i przerzuty, które zostały.
    /// Kość wskazuje się indeksem (0..Count-1); indeks nie zmienia się przez cały dzień, także po przerzucie.
    /// Same dane. Rzuca DiceSystem, przydziela AssignmentPlan, reguły są w DiceRules.
    /// </summary>
    public class ResidentDice
    {
        private readonly int[] values;

        public int ResidentId { get; }
        public int RerollsLeft { get; internal set; }

        public IReadOnlyList<int> Values
        {
            get { return values; }
        }

        public int Count
        {
            get { return values.Length; }
        }

        public int this[int index]
        {
            get { return values[index]; }
        }

        public ResidentDice(int residentId, IReadOnlyList<int> rolled, int rerollsLeft)
        {
            if (rolled == null)
                throw new ArgumentNullException(nameof(rolled));
            if (rerollsLeft < 0)
                throw new ArgumentException("Liczba przerzutow nie moze byc ujemna.");
            values = new int[rolled.Count];
            for (int i = 0; i < rolled.Count; i++)
            {
                if (rolled[i] < 1)
                    throw new ArgumentException("Kosc ma co najmniej 1 oczko.");
                values[i] = rolled[i];
            }
            ResidentId = residentId;
            RerollsLeft = rerollsLeft;
        }

        internal void SetValue(int index, int value)
        {
            if (value < 1)
                throw new ArgumentException("Kosc ma co najmniej 1 oczko.");
            values[index] = value;
        }
    }
}
