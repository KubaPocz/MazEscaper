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
        // Nie może iść na wyprawę (Ranny, Ciężko ranny), choć może pracować w osadzie.
        public bool BlocksExpedition { get; }
        // Każdy dzień z opieką skraca status o tyle dni ponad zwykły upływ (Ranny: 1, GDD 5.8).
        public int CareShortensDays { get; }
        // Czas płynie tylko w dni z opieką; dni bez opieki z rzędu prowadzą do śmierci (Ciężko ranny, GDD 5.8).
        public bool RequiresCare { get; }

        // GDD 5.8: zaniedbany status prowadzi do cięższego (Głód 2 dni -> Ranny, nieleczony Ranny -> Ciężko ranny).
        // Status leczony opieką liczy dni bez opieki w osadzie i przechodzi w nowy; pozostałe liczą dni trwania
        // i dodają nowy obok siebie. Oba null = nic nie grozi.
        public string LeadsToStatusId { get; }
        public int? LeadsAfterDays { get; }

        public bool IsCareable
        {
            get { return CareShortensDays > 0 || RequiresCare; }
        }

        public StatusDefinition(string id, string name, bool isNegative, int apPenalty = 0, int? durationDays = null,
            bool grantsProtection = true, IReadOnlyList<string> blockedPositionIds = null,
            int? durationMaxDays = null, int? restDaysToRemove = null, bool blocksAllWork = false,
            int productionBonusPercent = 0, int negativeChancePercent = 0, int restShortensDays = 0,
            bool blocksExpedition = false, int careShortensDays = 0, bool requiresCare = false,
            string leadsToStatusId = null, int? leadsAfterDays = null)
        {
            if ((leadsToStatusId == null) != !leadsAfterDays.HasValue || (leadsAfterDays.HasValue && leadsAfterDays.Value < 1))
                throw new ArgumentException($"Status '{id}': przejscie w inny status wymaga celu i liczby dni (co najmniej 1).");
            if (leadsToStatusId == id)
                throw new ArgumentException($"Status '{id}': nie moze przechodzic sam w siebie.");
            if (durationMaxDays.HasValue && (!durationDays.HasValue || durationMaxDays.Value < durationDays.Value))
                throw new ArgumentException($"Status '{id}': maksymalny czas trwania wymaga minimalnego i nie może być od niego krótszy.");
            if (durationDays.HasValue && durationDays.Value < 1)
                throw new ArgumentException($"Status '{id}': czas trwania musi wynosić co najmniej 1 dzień.");
            if (restShortensDays < 0 || (restShortensDays > 0 && !durationDays.HasValue))
                throw new ArgumentException($"Status '{id}': skracanie odpoczynkiem wymaga czasu trwania i nie moze byc ujemne.");
            if (careShortensDays < 0 || ((careShortensDays > 0 || requiresCare) && !durationDays.HasValue))
                throw new ArgumentException($"Status '{id}': leczenie opieka wymaga czasu trwania i nie moze byc ujemne.");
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
            BlocksExpedition = blocksExpedition;
            CareShortensDays = careShortensDays;
            RequiresCare = requiresCare;
            LeadsToStatusId = leadsToStatusId;
            LeadsAfterDays = leadsAfterDays;
        }
    }
}
