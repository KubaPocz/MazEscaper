using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: szablon statusu mieszkańca z katalogu GDD 5.8 (nie zmienia się w grze).
    /// Czas trwania: DurationDays dni (albo losowo DurationDays..DurationMaxDays); null = bez upływu czasu.
    /// RestDaysToRemove: status znika po tylu wieczorach z co najmniej 1 punktem odpoczynku (Zmęczenie, Wyczerpanie).
    /// GrantsProtection: czy koniec statusu daje okres ochronny (GDD 5.8: nie dla Głodu i Pragnienia).
    /// BlocksAllWork: osoba nie może pracować na żadnym stanowisku (odpoczynek wolno).
    /// ProductionBonusPercent: premia do produkcji na stanowisku, którego dotyczy status (Wprawa).
    /// NegativeChancePercent: zmiana szansy na statusy negatywne z czynności (Wypoczęty: -50).
    /// Używane przez: StatusRules, StatusSystem, ActivityStatusSystem.
    /// </summary>
    public class StatusDefinition
    {
        public string Id { get; }
        public string Name { get; }
        public bool IsNegative { get; }
        public int ApPenalty { get; }
        public int? DurationDays { get; }
        public int? DurationMaxDays { get; }
        public bool GrantsProtection { get; }
        public IReadOnlyList<string> BlockedPositionIds { get; }
        public int? RestDaysToRemove { get; }
        public bool BlocksAllWork { get; }
        public int ProductionBonusPercent { get; }
        public int NegativeChancePercent { get; }
        // Każdy dzień z odpoczynkiem skraca czasowy status o tyle dni (Przeziębienie: 1, GDD 5.8).
        public int RestShortensDays { get; }

        public StatusDefinition(string id, string name, bool isNegative, int apPenalty = 0, int? durationDays = null,
            bool grantsProtection = true, IReadOnlyList<string> blockedPositionIds = null,
            int? durationMaxDays = null, int? restDaysToRemove = null, bool blocksAllWork = false,
            int productionBonusPercent = 0, int negativeChancePercent = 0, int restShortensDays = 0)
        {
            if (durationMaxDays.HasValue && (!durationDays.HasValue || durationMaxDays.Value < durationDays.Value))
                throw new ArgumentException($"Status '{id}': maksymalny czas trwania wymaga minimalnego i nie może być od niego krótszy.");
            if (durationDays.HasValue && durationDays.Value < 1)
                throw new ArgumentException($"Status '{id}': czas trwania musi wynosić co najmniej 1 dzień.");
            if (restShortensDays < 0 || (restShortensDays > 0 && !durationDays.HasValue))
                throw new ArgumentException($"Status '{id}': skracanie odpoczynkiem wymaga czasu trwania i nie moze byc ujemne.");
            if (restDaysToRemove.HasValue && restDaysToRemove.Value < 1)
                throw new ArgumentException($"Status '{id}': liczba dni odpoczynku musi wynosić co najmniej 1.");

            Id = id;
            Name = name;
            IsNegative = isNegative;
            ApPenalty = apPenalty;
            DurationDays = durationDays;
            DurationMaxDays = durationMaxDays;
            GrantsProtection = grantsProtection;
            BlockedPositionIds = blockedPositionIds ?? new string[0];
            RestDaysToRemove = restDaysToRemove;
            BlocksAllWork = blocksAllWork;
            ProductionBonusPercent = productionBonusPercent;
            NegativeChancePercent = negativeChancePercent;
            RestShortensDays = restShortensDays;
        }
    }
}
