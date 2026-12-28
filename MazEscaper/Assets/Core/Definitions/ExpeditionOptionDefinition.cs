using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: jedna opcja gracza w zdarzeniu na wyprawie (GDD 7.4, kolumna "Opcje gracza"). Skutek jest pewny i znany
    /// przed wyborem; losowe są tylko kości w kulminacjach (Komora, brama).
    /// Czym się płaci (najwyżej jedno z trzech, poza tym czas w skutku):
    /// - NeedsMember: robi to wskazana osoba (raz na wyprawę) i dostaje Stress; osoba z cechą TraitId bez stresu,
    ///   a przy ExpertOnly tylko ona może to zrobić;
    /// - EquipmentIds: robi to jeden z tych przedmiotów (Łom albo Rozpórka) i traci użycie, a przedmiot z ulepszeniem
    ///   UpgradePartId (Żarówka, Hak) zrobi to samo raz na wyprawę bez utraty użycia; wybiera EquipmentRules.Solver;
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
        public IReadOnlyList<string> EquipmentIds { get; }
        public string UpgradePartId { get; }

        public bool NeedsEquipment
        {
            get { return EquipmentIds.Count > 0; }
        }

        // Zawsze dostępna: bez kości, osoby i przedmiotu, dla każdej ekipy.
        public bool IsFree
        {
            get { return Requirement.Kind == DiceRequirementKind.None && MinCrew == 0 && !NeedsMember && !NeedsEquipment; }
        }

        public ExpeditionOptionDefinition(string id, string label, string hint, ExpeditionEffect effect,
            DiceRequirement requirement = null, string traitId = null, int traitPips = 0, int minCrew = 0,
            bool needsMember = false, int stress = 0, bool expertOnly = false,
            IReadOnlyList<string> equipmentIds = null, string upgradePartId = null)
        {
            if (effect == null)
                throw new ArgumentException($"Opcja '{id}': brak skutku.");
            if (traitPips < 0 || minCrew < 0)
                throw new ArgumentException($"Opcja '{id}': ulga za cechę i wielkość ekipy nie mogą być ujemne.");

            if (stress < 0 || (!needsMember && (stress > 0 || expertOnly)))
                throw new ArgumentException($"Opcja '{id}': stres i wymaganie specjalisty dotyczą tylko opcji, która robi osoba.");
            if (expertOnly && traitId == null)
                throw new ArgumentException($"Opcja '{id}': opcja specjalisty musi wskazywać cechę.");
            bool needsDice = requirement != null && requirement.Kind != DiceRequirementKind.None;
            bool needsItem = equipmentIds != null && equipmentIds.Count > 0;
            if (!needsItem && !string.IsNullOrEmpty(upgradePartId))
                throw new ArgumentException($"Opcja '{id}': ulepszenie zastępuje przedmiot, więc opcja musi go wymagać.");
            if ((needsMember ? 1 : 0) + (needsDice ? 1 : 0) + (needsItem ? 1 : 0) > 1)
                throw new ArgumentException($"Opcja '{id}': płaci się osobą, przedmiotem albo kośćmi, nie kilkoma naraz.");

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
            EquipmentIds = new List<string>(equipmentIds ?? new string[0]);
            UpgradePartId = string.IsNullOrEmpty(upgradePartId) ? null : upgradePartId;
        }

        public bool AcceptsEquipment(string equipmentId)
        {
            foreach (string id in EquipmentIds)
            {
                if (id == equipmentId)
                    return true;
            }
            return false;
        }
    }
}
