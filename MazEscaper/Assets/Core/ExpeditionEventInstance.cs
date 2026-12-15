namespace Core
{
    /// <summary>
    /// Rola: zdarzenie, które spotkało konkretną wyprawę: na które czeka decyzja gracza albo już rozstrzygnięte.
    /// SubjectId: członek ekipy, którego dotyczy (ranny w "Ranny członek ekipy"), albo null.
    /// Po wyborze: opcja, czy się udało, tekst wyniku i kto został ranny (WoundedId).
    /// </summary>
    public class ExpeditionEventInstance
    {
        public ExpeditionEventDefinition Definition { get; }
        public int Day { get; }
        public int? SubjectId { get; }

        public ExpeditionOptionDefinition Chosen { get; private set; }
        public bool Succeeded { get; private set; }
        public string Outcome { get; private set; }
        public int? WoundedId { get; private set; }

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

        public void Resolve(ExpeditionOptionDefinition chosen, bool succeeded, string outcome, int? woundedId)
        {
            Chosen = chosen;
            Succeeded = succeeded;
            Outcome = outcome;
            WoundedId = woundedId;
        }
    }
}
