using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: konkretny mieszkaniec (dane zmienne w grze).
    /// Cechy: jedna osadowa i jedna labiryntowa (każdej może nie być, np. w testach). Experience to pole na później (GDD 5.2).
    /// Statusy i okres ochronny zmienia tylko StatusSystem.
    /// </summary>
    public class Resident
    {
        public int Id { get; }
        public string Name { get; }
        public IReadOnlyList<TraitDefinition> Traits { get; }
        public int Experience { get; set; }
        public List<ResidentStatus> Statuses { get; } = new List<ResidentStatus>();

        // Do tego dnia włącznie mieszkaniec nie dostaje negatywnych statusów z czynności (GDD 5.8). 0 = brak ochrony.
        public int ProtectedUntilDay { get; set; }

        // Przy niedoborze zaznaczony do jedzenia ("Je", GDD 4.5): dostaje dawkę przed innymi.
        // Zmienia ToggleRationCommand, czyści nowy dzień.
        public bool RationReserved { get; set; }

        // Stres w procentach, 0..MaxStress (StressRules). Zmienia tylko StressSystem.
        public int Stress { get; set; }

        // Ile dni pracuje bez dnia wolnego (FatigueWorkDaysThreshold = Zmęczenie). Zmienia ActivityStatusSystem.
        public int ConsecutiveWorkDays { get; set; }

        // Pragnienie (GDD 5.10); null = bez pragnienia. Rozdaje i liczy WishSystem.
        public ResidentWish Wish { get; set; }

        public Resident(int id, string name, params TraitDefinition[] traits)
        {
            var known = new List<TraitDefinition>();
            foreach (TraitDefinition trait in traits ?? Array.Empty<TraitDefinition>())
            {
                if (trait == null)
                    continue;
                if (known.Exists(other => other.Kind == trait.Kind))
                    throw new ArgumentException($"Osadnik '{name}': dwie cechy tego samego rodzaju ({trait.Kind}).");
                known.Add(trait);
            }
            Id = id;
            Name = name;
            Traits = known;
            Experience = 0;
        }

        public bool HasTrait(string traitId)
        {
            return traitId != null && FindTrait(trait => trait.Id == traitId) != null;
        }

        // Cecha tego rodzaju albo null.
        public TraitDefinition TraitOf(TraitKind kind)
        {
            return FindTrait(trait => trait.Kind == kind);
        }

        private TraitDefinition FindTrait(Predicate<TraitDefinition> match)
        {
            foreach (TraitDefinition trait in Traits)
            {
                if (match(trait))
                    return trait;
            }
            return null;
        }
    }
}