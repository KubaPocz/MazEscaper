namespace Core
{
    /// <summary>
    /// Rola: zdarzenie, które spotkało konkretną wyprawę: na które czeka decyzja gracza albo już rozstrzygnięte.
    /// SubjectId: członek ekipy, którego dotyczy (ranny w "Ranny członek ekipy"), albo null.
    /// Po wyborze: opcja, tekst wyniku, kto się tym zajął (ActorId) i kto został ranny (WoundedId).
    /// </summary>
    public class ExpeditionEventInstance
    {
        public ExpeditionEventDefinition Definition { get; }
        public int Day { get; }
        public int? SubjectId { get; }

        public ExpeditionOptionDefinition Chosen { get; private set; }
        public string Outcome { get; private set; }
        public int? WoundedId { get; private set; }
        public int? ActorId { get; private set; }

        public bool IsResolved
        {
            get { return Chosen != null; }
        }

        public ExpeditionEventInstance(ExpeditionEventDefinition definition, int day, int? subjectId = null)
        {
            Definition = definition;
            Day = day;
            SubjectId = subjectId;
        }

        public void Resolve(ExpeditionOptionDefinition chosen, string outcome, int? woundedId, int? actorId = null)
        {
            Chosen = chosen;
            Outcome = outcome;
            WoundedId = woundedId;
            ActorId = actorId;
        }
    }
}
