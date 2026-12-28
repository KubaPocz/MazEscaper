using Core;

namespace UI
{
    /// <summary>
    /// Rola: zagrożenie na drodze wyprawy i kto albo co z ekipy sobie z nim poradzi.
    /// Używane przez: UiExpeditionPlanText, HazardRowView.
    /// </summary>
    public readonly struct HazardAnswer
    {
        public ExpeditionEventDefinition Hazard { get; }
        /// <summary>Osoba albo przedmiot; null, gdy ekipa nie ma odpowiedzi.</summary>
        public string By { get; }
        /// <summary>Czego brakuje, gdy nie ma odpowiedzi: przedmioty i cechy, które ją dają.</summary>
        public string Missing { get; }

        public HazardAnswer(ExpeditionEventDefinition hazard, string by, string missing)
        {
            Hazard = hazard;
            By = by;
            Missing = missing;
        }
    }
}
