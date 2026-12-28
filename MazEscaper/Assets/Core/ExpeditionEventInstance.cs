using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: zdarzenie, które spotkało konkretną wyprawę: na które czeka decyzja gracza albo już rozstrzygnięte.
    /// SubjectId: członek ekipy, którego dotyczy (ranny w "Ranny członek ekipy"), albo null.
    /// Schematics: co leży w Skrytce rzemieślnika (w innych zdarzeniach puste); gracz widzi to przed wyborem.
    /// Po wyborze: opcja, tekst wyniku, kto się tym zajął (ActorId) i kto został ranny (WoundedId).
    /// </summary>
    public class ExpeditionEventInstance
    {
        public ExpeditionEventDefinition Definition { get; }
        public int Day { get; }
        public int? SubjectId { get; }
        public IReadOnlyList<Schematic> Schematics { get; }

        public ExpeditionOptionDefinition Chosen { get; private set; }
        public string Outcome { get; private set; }
        public int? WoundedId { get; private set; }
        public int? ActorId { get; private set; }
        // Przedmiot, który rozwiązał zdarzenie, i czy zrobiło to jego ulepszenie (bez utraty użycia).
        public int? ItemId { get; private set; }
        public bool ByUpgrade { get; private set; }

        public bool IsResolved
        {
            get { return Chosen != null; }
        }

        public ExpeditionEventInstance(ExpeditionEventDefinition definition, int day, int? subjectId = null,
            IEnumerable<Schematic> schematics = null)
        {
            Definition = definition;
            Day = day;
            SubjectId = subjectId;
            Schematics = new List<Schematic>(schematics ?? new Schematic[0]);
        }

        // Schemat, który daje ten skutek, albo null.
        public Schematic SchematicFor(ExpeditionEffect effect)
        {
            int index = effect.SchematicOffer - 1;
            return index >= 0 && index < Schematics.Count ? Schematics[index] : null;
        }

        public void Resolve(ExpeditionOptionDefinition chosen, string outcome, int? woundedId, int? actorId = null,
            int? itemId = null, bool byUpgrade = false)
        {
            Chosen = chosen;
            Outcome = outcome;
            WoundedId = woundedId;
            ActorId = actorId;
            ItemId = itemId;
            ByUpgrade = byUpgrade;
        }
    }
}
