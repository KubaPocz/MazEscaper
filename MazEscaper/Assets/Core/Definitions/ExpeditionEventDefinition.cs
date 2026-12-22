using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: zdarzenie podczas wyprawy z wyborem gracza (GDD 7.1, 7.4). Nie zmienia się w grze.
    /// Weight: waga losowania; WeightPerThreat dokłada wagę za każdy poziom zagrożenia celu
    /// (np. pułapki częstsze w groźnych sektorach). Systemowe (Kind != Random) nie są losowane.
    /// Co najmniej jedna opcja jest zawsze dostępna (bez kości), żeby pusta pula nie zablokowała gry.
    /// </summary>
    public class ExpeditionEventDefinition
    {
        public string Id { get; }
        public string Name { get; }
        public string Description { get; }
        public ExpeditionEventKind Kind { get; }
        public ExpeditionEventCondition Condition { get; }
        public int Weight { get; }
        public int WeightPerThreat { get; }
        public IReadOnlyList<ExpeditionOptionDefinition> Options { get; }

        public ExpeditionEventDefinition(string id, string name, string description, ExpeditionEventKind kind,
            IReadOnlyList<ExpeditionOptionDefinition> options, ExpeditionEventCondition condition = ExpeditionEventCondition.Any,
            int weight = 1, int weightPerThreat = 0)
        {
            if (options == null || options.Count == 0)
                throw new ArgumentException($"Zdarzenie '{id}': brak opcji.");
            if (weight < 0 || weightPerThreat < 0)
                throw new ArgumentException($"Zdarzenie '{id}': waga nie moze byc ujemna.");
            var ids = new HashSet<string>();
            bool anyFree = false;
            foreach (ExpeditionOptionDefinition option in options)
            {
                if (!ids.Add(option.Id))
                    throw new ArgumentException($"Zdarzenie '{id}': powtorzona opcja '{option.Id}'.");
                anyFree |= option.IsFree;
            }
            if (!anyFree)
                throw new ArgumentException($"Zdarzenie '{id}': potrzebna opcja bez kosci, dostepna dla kazdej ekipy.");

            Id = id;
            Name = name;
            Description = description ?? "";
            Kind = kind;
            Condition = condition;
            Weight = weight;
            WeightPerThreat = weightPerThreat;
            Options = new List<ExpeditionOptionDefinition>(options);
        }

        public ExpeditionOptionDefinition FindOption(string optionId)
        {
            foreach (ExpeditionOptionDefinition option in Options)
            {
                if (option.Id == optionId)
                    return option;
            }
            return null;
        }
    }
}
