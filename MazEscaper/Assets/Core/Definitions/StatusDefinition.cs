using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: szablon statusu mieszkańca z katalogu GDD 5.8 (nie zmienia się w grze).
    /// DurationDays: ile dni działa; null = do zdjęcia przez warunek (Głód: posiłek, Zmęczenie: odpoczynek) albo trwały.
    /// GrantsProtection: czy koniec statusu daje okres ochronny (GDD 5.8: nie dla Głodu i Pragnienia).
    /// Używane przez: StatusRules, StatusSystem.
    /// </summary>
    public class StatusDefinition
    {
        public string Id { get; }
        public string Name { get; }
        public bool IsNegative { get; }
        public int ApPenalty { get; }
        public int? DurationDays { get; }
        public bool GrantsProtection { get; }
        public IReadOnlyList<string> BlockedPositionIds { get; }

        public StatusDefinition(string id, string name, bool isNegative, int apPenalty = 0, int? durationDays = null,
            bool grantsProtection = true, IReadOnlyList<string> blockedPositionIds = null)
        {
            Id = id;
            Name = name;
            IsNegative = isNegative;
            ApPenalty = apPenalty;
            DurationDays = durationDays;
            GrantsProtection = grantsProtection;
            BlockedPositionIds = blockedPositionIds ?? new string[0];
        }
    }
}
