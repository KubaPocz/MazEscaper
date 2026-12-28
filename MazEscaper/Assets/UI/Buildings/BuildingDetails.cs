using System.Collections.Generic;

namespace UI
{
    /// <summary>
    /// Rola: treść okienka jednego budynku: plon i skąd się bierze, progi premii, kto tu pracuje i ile to kosztuje.
    /// Tylko dane. Tworzy: BuildingDetailsBuilder. Używane przez: BuildingWindowView.
    /// </summary>
    public class BuildingDetails
    {
        public string PlaceId { get; set; }
        public string IconId { get; set; }
        public string Title { get; set; }
        /// <summary>Duża liczba, np. "+24"; pusta: budynek nic nie produkuje.</summary>
        public string Value { get; set; } = "";
        public string ValueCaption { get; set; } = "";
        public string ValueNote { get; set; } = "";
        public List<ThresholdRow> Thresholds { get; } = new List<ThresholdRow>();
        public List<BuildingWorker> Workers { get; } = new List<BuildingWorker>();
        public List<DetailRow> Notes { get; } = new List<DetailRow>();
    }

    /// <summary>Rola: jeden próg premii: od ilu oczek i co daje. Current: to on działa teraz (liczy się tylko najwyższy).</summary>
    public class ThresholdRow
    {
        public string Pips { get; set; }
        public string Bonus { get; set; }
        public string State { get; set; } = "";
        public bool Current { get; set; }
    }

    /// <summary>Rola: osoba w budynku, jej kości i co je zmienia (cecha, Wprawa, kara).</summary>
    public class BuildingWorker
    {
        public PlaceCrew Crew { get; set; }
        public string Note { get; set; } = "";
    }
}
