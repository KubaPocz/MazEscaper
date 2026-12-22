using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: wymaganie kości opcji (np. "kość 5+", "suma 10+", "para") i sprawdzenie, czy wybrane kości je spełniają.
    /// Niezmienne. Obniżone (cecha w ekipie) tworzy Lowered. Które kości najlepiej wydać, liczy ExpeditionDiceRules.
    /// </summary>
    public sealed class DiceRequirement
    {
        public static readonly DiceRequirement None = new DiceRequirement(DiceRequirementKind.None, 0);

        public DiceRequirementKind Kind { get; }
        public int Value { get; }

        private DiceRequirement(DiceRequirementKind kind, int value)
        {
            if (kind != DiceRequirementKind.None && value < 1)
                throw new ArgumentException("Wymaganie kosci musi wynosic co najmniej 1.");
            Kind = kind;
            Value = value;
        }

        public static DiceRequirement Create(DiceRequirementKind kind, int value)
        {
            return kind == DiceRequirementKind.None ? None : new DiceRequirement(kind, value);
        }

        public static DiceRequirement Single(int min)
        {
            return new DiceRequirement(DiceRequirementKind.Single, min);
        }

        public static DiceRequirement Sum(int min)
        {
            return new DiceRequirement(DiceRequirementKind.Sum, min);
        }

        public static DiceRequirement Pair(int min = 1)
        {
            return new DiceRequirement(DiceRequirementKind.Pair, min);
        }

        // Niższe o tyle oczek, ale nigdy poniżej 1 (cecha ułatwia opcję, nie daje jej za darmo).
        public DiceRequirement Lowered(int pips)
        {
            return Kind == DiceRequirementKind.None || pips <= 0 ? this : new DiceRequirement(Kind, Math.Max(1, Value - pips));
        }

        // Ile kości najwyżej mieści się na opcji.
        public int MaxDice
        {
            get
            {
                switch (Kind)
                {
                    case DiceRequirementKind.None: return 0;
                    case DiceRequirementKind.Single: return 1;
                    case DiceRequirementKind.Pair: return 2;
                    default: return int.MaxValue;
                }
            }
        }

        // Czy kość o tej wartości może się przyczynić do spełnienia (do sumy każda, inaczej co najmniej Value).
        public bool Accepts(int dieValue)
        {
            return Kind == DiceRequirementKind.Sum || (Kind != DiceRequirementKind.None && dieValue >= Value);
        }

        // Single i Pair biorą dokładnie jedną i dwie kości, Sum dowolnie wiele, None żadnej (kość nie przepada po nic).
        public bool IsMetBy(IReadOnlyList<int> values)
        {
            int count = values != null ? values.Count : 0;
            switch (Kind)
            {
                case DiceRequirementKind.Single:
                    return count == 1 && values[0] >= Value;
                case DiceRequirementKind.Pair:
                    return count == 2 && values[0] == values[1] && values[0] >= Value;
                case DiceRequirementKind.Sum:
                    int sum = 0;
                    for (int i = 0; i < count; i++)
                        sum += values[i];
                    return sum >= Value;
                default:
                    return count == 0;
            }
        }
    }
}
