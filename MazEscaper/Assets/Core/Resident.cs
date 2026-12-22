using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: konkretny mieszkaniec (dane zmienne w grze).
    /// Trait może być null (brak cechy, np. w testach). Experience to pole na później (GDD 5.2).
    /// Statusy i okres ochronny zmienia tylko StatusSystem.
    /// </summary>
    public class Resident
    {
        public int Id { get; }
        public string Name { get; }
        public TraitDefinition Trait { get; }
        public int Experience { get; set; }
        public List<ResidentStatus> Statuses { get; } = new List<ResidentStatus>();

        // Do tego dnia włącznie mieszkaniec nie dostaje negatywnych statusów z czynności (GDD 5.8). 0 = brak ochrony.
        public int ProtectedUntilDay { get; set; }

        // Przy niedoborze zaznaczony do jedzenia ("Je", GDD 4.5): dostaje dawkę przed innymi.
        // Zmienia ToggleRationCommand, czyści Poranek.
        public bool RationReserved { get; set; }

        // Stres 0..MaxStress (StressRules): od 2 gorsze kości, 3 to Strach. Zmienia tylko StressSystem.
        public int Stress { get; set; }

        // Ile dni pracuje bez dnia wolnego (FatigueWorkDaysThreshold = Zmęczenie). Zmienia ActivityStatusSystem.
        public int ConsecutiveWorkDays { get; set; }

        public Resident(int id, string name, TraitDefinition trait)
        {
            Id = id;
            Name = name;
            Trait = trait;
            Experience = 0;
        }
    }
}