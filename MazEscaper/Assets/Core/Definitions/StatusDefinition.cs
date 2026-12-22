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
    /// DicePenalty: o tyle kości mniej rano (Zmęczenie, Głód). PipPenalty: o tyle oczek mniej na każdej kości (Choroba).
    /// PipBonus: dodatkowe oczka na każdej kości na stanowisku, którego dotyczy status (Wprawa).
    /// Rerolls: przerzuty kości na dzień (Wypoczęty).
    /// NegativeChancePercent: zmiana szansy na statusy negatywne z czynności (Wypoczęty: -50).
    /// FamilyId/Level: stopnie jednego stanu (Zmęczenie 1 i 2, Rana 1 i 2) mają wspólną rodzinę, czyli jedną ikonkę
    /// i jeden wpis w słowniku; stopień 1 ma Id równe FamilyId. Description: krótki opis dla gracza (podpowiedź, słownik).
    /// Używane przez: StatusRules, StatusSystem, ActivityStatusSystem.
    /// </summary>
    public class StatusDefinition
    {
        public string Id { get; }
        public string Name { get; }
        public string FamilyId { get; }
        public int Level { get; }
        public string Description { get; }
        public bool IsNegative { get; }
        public int DicePenalty { get; }
        public int? DurationDays { get; }
        public int? DurationMaxDays { get; }
        public bool GrantsProtection { get; }
        public IReadOnlyList<string> BlockedPositionIds { get; }
        public int? RestDaysToRemove { get; }
        public bool BlocksAllWork { get; }
        public int PipBonus { get; }
        public int PipPenalty { get; }
        public int Rerolls { get; }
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

        // Każdego wieczoru z tym statusem szansa na inny (GDD 5.8: Pragnienie, większa szansa na chorobę).
        public string CausesStatusId { get; }
        public int CausesChancePercent { get; }
        // Nadanie obniża morale osady (GDD 5.8: Strach -1 do morale).
        public int MoraleLossOnGrant { get; }
        // Członek wyprawy z tym statusem obniża szansę opcji z rzutem o tyle punktów procentowych
        // (GDD 5.8: Zmęczenie, wyższa szansa na urazy).
        public int ExpeditionChancePenaltyPercent { get; }
        // Nie może pracować na tym samym stanowisku co mieszkaniec z TargetId (GDD 4.9: Konflikt w osadzie).
        public bool BlocksWorkWithTarget { get; }

        public bool IsCareable
        {
            get { return CareShortensDays > 0 || RequiresCare; }
        }

        public StatusDefinition(string id, string name, bool isNegative, int dicePenalty = 0, int? durationDays = null,
            bool grantsProtection = true, IReadOnlyList<string> blockedPositionIds = null,
            int? durationMaxDays = null, int? restDaysToRemove = null, bool blocksAllWork = false,
            int pipBonus = 0, int negativeChancePercent = 0, int restShortensDays = 0,
            bool blocksExpedition = false, int careShortensDays = 0, bool requiresCare = false,
            string leadsToStatusId = null, int? leadsAfterDays = null, string causesStatusId = null,
            int causesChancePercent = 0, int moraleLossOnGrant = 0, int expeditionChancePenaltyPercent = 0,
            bool blocksWorkWithTarget = false, string familyId = null, int level = 1, string description = "",
            int pipPenalty = 0, int rerolls = 0)
        {
            if (level < 1 || (level == 1) != (familyId == null || familyId == id))
                throw new ArgumentException($"Status '{id}': stopien 1 jest glowa rodziny (bez familyId), wyzszy stopien wymaga rodziny.");
            if ((causesStatusId == null) != (causesChancePercent == 0) || causesChancePercent < 0 || causesChancePercent > 100)
                throw new ArgumentException($"Status '{id}': wywolanie innego statusu wymaga celu i szansy 1-100%.");
            if (causesStatusId == id)
                throw new ArgumentException($"Status '{id}': nie moze wywolywac sam siebie.");
            if (moraleLossOnGrant < 0 || expeditionChancePenaltyPercent < 0 || expeditionChancePenaltyPercent > 100)
                throw new ArgumentException($"Status '{id}': kara morale i kara szansy w wyprawie nie moga byc ujemne (kara szansy do 100).");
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
            if (dicePenalty < 0 || pipPenalty < 0 || pipBonus < 0 || rerolls < 0)
                throw new ArgumentException($"Status '{id}': kary i premie do kosci nie moga byc ujemne.");
            if (restDaysToRemove.HasValue && restDaysToRemove.Value < 1)
                throw new ArgumentException($"Status '{id}': liczba dni odpoczynku musi wynosić co najmniej 1.");

            Id = id;
            Name = name;
            FamilyId = familyId ?? id;
            Level = level;
            Description = description ?? "";
            IsNegative = isNegative;
            DicePenalty = dicePenalty;
            DurationDays = durationDays;
            DurationMaxDays = durationMaxDays;
            GrantsProtection = grantsProtection;
            BlockedPositionIds = blockedPositionIds ?? new string[0];
            RestDaysToRemove = restDaysToRemove;
            BlocksAllWork = blocksAllWork;
            PipBonus = pipBonus;
            PipPenalty = pipPenalty;
            Rerolls = rerolls;
            NegativeChancePercent = negativeChancePercent;
            RestShortensDays = restShortensDays;
            BlocksExpedition = blocksExpedition;
            CareShortensDays = careShortensDays;
            RequiresCare = requiresCare;
            LeadsToStatusId = leadsToStatusId;
            LeadsAfterDays = leadsAfterDays;
            CausesStatusId = causesStatusId;
            CausesChancePercent = causesChancePercent;
            MoraleLossOnGrant = moraleLossOnGrant;
            ExpeditionChancePenaltyPercent = expeditionChancePenaltyPercent;
            BlocksWorkWithTarget = blocksWorkWithTarget;
        }
    }
}
