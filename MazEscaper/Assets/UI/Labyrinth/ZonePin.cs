using Core;

namespace UI
{
    /// <summary>
    /// Rola: treść jednej tabliczki nad makietą labiryntu: co widać zawsze (łup, znak wskazówki) i co dopiero ze szczegółami.
    /// Tylko dane; składa je UiZonePins, pokazuje ZonePinView.
    /// </summary>
    public class ZonePin
    {
        public int SectorId { get; set; }
        /// <summary>Tylko ze szczegółami: "1B Posag".</summary>
        public string Name { get; set; } = "";
        /// <summary>Znak widoczny zawsze: "?" albo "Komora"; puste, gdy strefa go nie ma.</summary>
        public string Mark { get; set; } = "";
        /// <summary>Znak rozpisany słowem: "Komora?".</summary>
        public string FullMark { get; set; } = "";
        public ResourceType? Loot { get; set; }
        public string Amount { get; set; } = "";
        public bool Clue { get; set; }
        public bool Selected { get; set; }
        public string Tooltip { get; set; } = "";

        /// <summary>Bez łupu i znaku strefa ma tylko nazwę, więc tabliczka pojawia się dopiero ze szczegółami.</summary>
        public bool NameOnly => Mark.Length == 0 && !Loot.HasValue;
    }
}
