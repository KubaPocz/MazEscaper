using System.Collections.Generic;

namespace UI
{
    /// <summary>
    /// Rola: treść tabliczki nad budynkiem albo wydarzenia z prawej kolumny. Normalnie widać ikonę i liczbę,
    /// a nazwę i szczegóły dopiero z klawiszem szczegółów. Tylko dane.
    /// Tworzy: PlaceBadges. Używane przez: PlaceBadgeView.
    /// </summary>
    public class PlaceBadge
    {
        /// <summary>Id miejsca w osadzie (BuildingPlace) albo wydarzenia.</summary>
        public string PlaceId { get; set; }
        /// <summary>Cel przydziału kości; null, gdy miejsce kości nie przyjmuje.</summary>
        public string TargetId { get; set; }
        public string IconId { get; set; }
        public CardTone Tone { get; set; }
        /// <summary>Krótka wartość obok ikony, np. "+24", "1/3", "jutro"; kolory są już w tekście.</summary>
        public string Value { get; set; } = "";
        /// <summary>Szczegóły mówią to samo co Value, więc przy nich liczba znika.</summary>
        public bool DetailsReplaceValue { get; set; }
        /// <summary>Pasek do następnego progu premii (0-1); null: bez paska.</summary>
        public float? Progress { get; set; }
        /// <summary>Puste złoże: tylko część plonu.</summary>
        public bool Depleted { get; set; }
        /// <summary>Wymagana kość, np. "4+"; pusty, gdy dowolna.</summary>
        public string Requirement { get; set; } = "";
        /// <summary>Czy stale pokazać puste miejsce na kość (wydarzenia: nie mają budynku, który by je podpowiadał).</summary>
        public bool ShowsSlot { get; set; }
        public string Title { get; set; }
        public string Details { get; set; } = "";
        public string Tooltip { get; set; } = "";
        public PlaceAction Action { get; set; }
        /// <summary>Podpis dużego przycisku, gdy miejsce czeka na decyzję gracza; pusty: bez przycisku.</summary>
        public string ButtonLabel { get; set; } = "";
        public List<PlaceCrew> Crew { get; } = new List<PlaceCrew>();
    }

    /// <summary>Rola: jedna osoba w danym miejscu i jej kości (bez kości: ekipa w labiryncie).</summary>
    public class PlaceCrew
    {
        public int ResidentId { get; set; }
        public SettlerPortrait Portrait { get; set; }
        public List<PlacedDie> Dice { get; } = new List<PlacedDie>();
    }

    /// <summary>Rola: kość leżąca w danym miejscu. Delta: różnica względem rzutu.</summary>
    public readonly struct PlacedDie
    {
        public int Index { get; }
        public int Value { get; }
        public int Delta { get; }
        public bool Draggable { get; }

        public PlacedDie(int index, int value, int delta, bool draggable)
        {
            Index = index;
            Value = value;
            Delta = delta;
            Draggable = draggable;
        }
    }
}
