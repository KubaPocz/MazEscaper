using System;

namespace Core
{
    /// <summary>
    /// Rola: jedna opcja gracza w zdarzeniu na wyprawie (GDD 7.4, kolumna "Opcje gracza").
    /// SuccessChance null: opcja pewna (zawsze Success). Inaczej rzut: Success albo Failure.
    /// BonusTraitId/BonusChance: cecha w ekipie podnosi szansę (np. Tropiciel przy skrócie).
    /// </summary>
    public class ExpeditionOptionDefinition
    {
        public string Id { get; }
        public string Label { get; }
        public string Hint { get; }
        public float? SuccessChance { get; }
        public string BonusTraitId { get; }
        public float BonusChance { get; }
        public ExpeditionEffect Success { get; }
        public ExpeditionEffect Failure { get; }

        public ExpeditionOptionDefinition(string id, string label, string hint, ExpeditionEffect success,
            float? successChance = null, ExpeditionEffect failure = null, string bonusTraitId = null, float bonusChance = 0f)
        {
            if (success == null)
                throw new ArgumentException($"Opcja '{id}': brak skutku.");
            if (successChance.HasValue && (successChance < 0f || successChance > 1f))
                throw new ArgumentException($"Opcja '{id}': szansa poza 0-1.");
            if (successChance.HasValue && failure == null)
                throw new ArgumentException($"Opcja '{id}': opcja z rzutem potrzebuje skutku porazki.");

            Id = id;
            Label = label;
            Hint = hint ?? "";
            SuccessChance = successChance;
            BonusTraitId = bonusTraitId;
            BonusChance = bonusChance;
            Success = success;
            Failure = failure;
        }
    }
}
