using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>Rola: co wiadomo o jednym celu (Komora, Wyjście). SectorId: znana już strefa celu.</summary>
    public class GoalCard
    {
        public string IconId { get; set; }
        public string Title { get; set; }
        /// <summary>Ile stref jeszcze pasuje, np. "3 strefy"; puste bez tropu.</summary>
        public string Count { get; set; } = "";
        public List<(string Text, string Source)> Lines { get; } = new List<(string Text, string Source)>();
        public string Summary { get; set; } = "";
        public int? SectorId { get; set; }
    }

    /// <summary>Rola: wiersz pragnienia jednej osoby w Dzienniku.</summary>
    public class WishLine
    {
        public SettlerPortrait Portrait { get; set; }
        public string Name { get; set; }
        public string Wish { get; set; }
        public string Progress { get; set; }
    }

    /// <summary>Rola: miejsce na jedną kartkę w Dzienniku; Landmark None = jeszcze nieznaleziona.</summary>
    public class PageEntry
    {
        public Landmark Landmark { get; set; }
        // Kolejność według dnia wpisu, od 1.
        public int Number { get; set; }
        public string Title { get; set; }
        public string Note { get; set; }

        public bool IsFound => Landmark != Landmark.None;
    }

    /// <summary>Rola: treść okna jednej kartki.</summary>
    public class DiaryPageDetails
    {
        public string Zone { get; set; }
        public string Title { get; set; }
        public string Caption { get; set; }
        public string Text { get; set; }
        public string ClueTitle { get; set; }
        public string ClueNote { get; set; }
        public string CountText { get; set; }
        public int SectorId { get; set; }
        public bool IsNew { get; set; }
        // Kartki po kolei według dnia wpisu: true = znaleziona.
        public List<bool> Collection { get; } = new List<bool>();
    }
}
