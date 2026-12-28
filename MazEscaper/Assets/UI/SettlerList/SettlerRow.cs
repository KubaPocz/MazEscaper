using System.Collections.Generic;

namespace UI
{
    /// <summary>
    /// Rola: treść jednego wiersza listy osadników, policzona ze stanu gry. Używane przez: SettlerRowBuilder, SettlerRowView.
    /// </summary>
    public class SettlerRow
    {
        public int ResidentId { get; set; }
        public string Name { get; set; }
        public SettlerPortrait Portrait { get; set; }
        /// <summary>Część paska stresu od 0 do 1.</summary>
        public float Stress { get; set; }
        /// <summary>Progi na pasku stresu od 0 do 1: gorsze kości i Strach.</summary>
        public float[] StressMarks { get; set; }
        /// <summary>Same ikonki statusów (tekst TMP z linkami do opisów).</summary>
        public string Statuses { get; set; }
        /// <summary>Strefa, do której osoba poszła albo ma pójść z ekipą; null, gdy zostaje w osadzie.</summary>
        public string AwayZone { get; set; }
        /// <summary>Dlaczego nie może iść na planowaną wyprawę; null, gdy może albo nikt jej nie planuje.</summary>
        public string BlockedReason { get; set; }
        /// <summary>Czy można ją teraz przeciągnąć do ekipy.</summary>
        public bool CanJoinCrew { get; set; }
        public List<SettlerDie> Dice { get; } = new List<SettlerDie>();
        public int Rerolls { get; set; }
        /// <summary>Racja: null, gdy jedzenia i wody starcza dla wszystkich.</summary>
        public SettlerRation Ration { get; set; }
        /// <summary>Nazwy i skutki, widoczne po przytrzymaniu klawisza szczegółów.</summary>
        public string Details { get; set; }
        public string PersonTooltip { get; set; }
        public string DiceTooltip { get; set; }

        public bool IsAway => AwayZone != null;
    }

    /// <summary>Rola: jedna kość w wierszu: wolna z oczkami albo położona, z ikoną miejsca, na którym leży.</summary>
    public class SettlerDie
    {
        public int Index { get; set; }
        public int Value { get; set; }
        /// <summary>Różnica względem rzutu; dodatnia daje pomarańczową ramkę.</summary>
        public int Delta { get; set; }
        /// <summary>Ikona miejsca położonej kości; null, gdy kość jest wolna.</summary>
        public string PlaceIconId { get; set; }
        public string PlaceName { get; set; }
        public bool Wasted { get; set; }
        public bool Draggable { get; set; }
        public bool CanReroll { get; set; }
        public bool CanTakeBack { get; set; }

        public bool IsPlaced => PlaceIconId != null;
    }

    /// <summary>Rola: przycisk racji przy niedoborze.</summary>
    public class SettlerRation
    {
        public bool Reserved { get; set; }
        public bool CanToggle { get; set; }
        public string Tooltip { get; set; }
    }
}
