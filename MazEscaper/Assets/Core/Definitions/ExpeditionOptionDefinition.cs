using System;

namespace Core
{
    /// <summary>
    /// Rola: jedna opcja gracza w zdarzeniu na wyprawie (GDD 7.4, kolumna "Opcje gracza"). Skutek jest pewny i znany
    /// przed wyborem; losowe są tylko kości ekipy (prototyp 2.0, Etap 4).
    /// Requirement: kości, które trzeba wydać (None = opcja bez kości). TraitId/TraitPips: cecha w ekipie obniża wymaganie.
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

        // Zawsze dostępna: bez kości i dla każdej ekipy.
        public bool IsFree
        {
            get { return Requirement.Kind == DiceRequirementKind.None && MinCrew == 0; }
        }

        public ExpeditionOptionDefinition(string id, string label, string hint, ExpeditionEffect effect,
            DiceRequirement requirement = null, string traitId = null, int traitPips = 0, int minCrew = 0)
        {
            if (effect == null)
                throw new ArgumentException($"Opcja '{id}': brak skutku.");
            if (traitPips < 0 || minCrew < 0)
                throw new ArgumentException($"Opcja '{id}': ulga za ceche i wielkosc ekipy nie moga byc ujemne.");

            Id = id;
            Label = label;
            Hint = hint ?? "";
            Effect = effect;
            Requirement = requirement ?? DiceRequirement.None;
            TraitId = traitId;
            TraitPips = traitPips;
            MinCrew = minCrew;
        }
    }
}
