using System;

namespace Core
{
    /// <summary>
    /// Rola: jedna opcja gracza w zdarzeniu na wyprawie (GDD 7.4, kolumna "Opcje gracza"). Skutek jest pewny i znany
    /// przed wyborem; losowe są tylko kości w kulminacjach (Komora, brama).
    /// Czym się płaci (najwyżej jedno z trzech, poza tym czas w skutku):
    /// - NeedsMember: robi to wskazana osoba (raz na wyprawę) i dostaje Stress; osoba z cechą TraitId bez stresu,
    ///   a przy ExpertOnly tylko ona może to zrobić;
    /// - EquipmentId: zużywa zabrany przedmiot (Lina);
    /// - Requirement: kości z puli ekipy; tu cecha TraitId w ekipie obniża wymaganie o TraitPips.
    /// MinCrew: opcja tylko dla ekipy co najmniej tylu osób (0 = każda).
    /// </summary>
    public class ExpeditionOptionDefinition
    {
        public string Id { get; }
        public string Label { get; }
        public string Hint { get; }
        public ExpeditionEffect Effect { get; }
        public DiceRequirement Requirement { get; }
        public string TraitId { get; }
        public int TraitPips { get; }
        public int MinCrew { get; }
        public bool NeedsMember { get; }
        public int Stress { get; }
        public bool ExpertOnly { get; }
        public string EquipmentId { get; }

        // Zawsze dostępna: bez kości, osoby i przedmiotu, dla każdej ekipy.
        public bool IsFree
        {
            get { return Requirement.Kind == DiceRequirementKind.None && MinCrew == 0 && !NeedsMember && EquipmentId == null; }
        }

        public ExpeditionOptionDefinition(string id, string label, string hint, ExpeditionEffect effect,
            DiceRequirement requirement = null, string traitId = null, int traitPips = 0, int minCrew = 0,
            bool needsMember = false, int stress = 0, bool expertOnly = false, string equipmentId = null)
        {
            if (effect == null)
                throw new ArgumentException($"Opcja '{id}': brak skutku.");
            if (traitPips < 0 || minCrew < 0)
                throw new ArgumentException($"Opcja '{id}': ulga za ceche i wielkosc ekipy nie moga byc ujemne.");

            if (stress < 0 || (!needsMember && (stress > 0 || expertOnly)))
                throw new ArgumentException($"Opcja '{id}': stres i wymaganie specjalisty dotycza tylko opcji, ktora robi osoba.");
            if (expertOnly && traitId == null)
                throw new ArgumentException($"Opcja '{id}': opcja specjalisty musi wskazywac ceche.");
            bool needsDice = requirement != null && requirement.Kind != DiceRequirementKind.None;
            bool needsItem = !string.IsNullOrEmpty(equipmentId);
            if ((needsMember ? 1 : 0) + (needsDice ? 1 : 0) + (needsItem ? 1 : 0) > 1)
                throw new ArgumentException($"Opcja '{id}': placi sie osoba, przedmiotem albo koscmi, nie kilkoma naraz.");

            Id = id;
            Label = label;
            Hint = hint ?? "";
            Effect = effect;
            Requirement = requirement ?? DiceRequirement.None;
            TraitId = string.IsNullOrEmpty(traitId) ? null : traitId;
            TraitPips = traitPips;
            MinCrew = minCrew;
            NeedsMember = needsMember;
            Stress = stress;
            ExpertOnly = expertOnly;
            EquipmentId = needsItem ? equipmentId : null;
        }
    }
}
