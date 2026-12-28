using System.Collections.Generic;

namespace UI
{
    /// <summary>
    /// Rola: treść okna Warsztatu gotowa do pokazania (bez reguł i bez Unity): wiersze listy, kafelki i prawy panel.
    /// Tworzą: WorkshopRows, WorkshopDetailsBuilder. Pokazują: widoki okna Warsztatu.
    /// </summary>
    public class WorkshopDetails
    {
        public string IconId = "";
        public string Title = "";
        public string Description = "";
        // Liczba, od której zależy decyzja, z prawej strony nagłówka, np. "2 uzycia".
        public string Badge = "";
        public List<RecipeBox> Recipe = new List<RecipeBox>();
        // Naprawa: użycia teraz i po naprawie.
        public string Uses = "";
        public string SourceTitle = "";
        public string SourceText = "";
        public int? SourceSectorId;
        public string Effect = "";
        public string UpgradesTitle = "";
        public List<TileContent> Upgrades = new List<TileContent>();
        public string ReturnPart = "";
        public string UsefulTitle = "";
        public List<TileContent> Useful = new List<TileContent>();
        public string Warning = "";
        public string CraftersTitle = "";
        public List<TileContent> Crafters = new List<TileContent>();
        public string Button = "";
        public bool CanClick;
    }

    // Składnik przepisu: ramka zielona, gdy osada go ma, żółta przerywana, gdy brakuje.
    public class RecipeBox
    {
        // Część do wybrania przy naprawie; puste = ramka tylko do czytania.
        public string PartId = "";
        public string IconId = "";
        public string Name = "";
        public string Note = "";
        // Znak przed ramką: "+", "albo" albo nic.
        public string Separator = "";
        public bool Owned;
        public bool Selected;
    }

    // Kafelek albo linia: ikona, nazwa i dopisek (z kolorem w tekście).
    public class TileContent
    {
        public string Key = "";
        public string IconId = "";
        // Zdjęcie zamiast ikony, gdy kafelek to osoba.
        public SettlerPortrait? Portrait;
        public string Name = "";
        public string Note = "";
        public bool Selected;
        public bool Enabled = true;
    }

    // Wiersz listy po lewej.
    public class WorkshopRow
    {
        public WorkshopEntry Entry;
        public string IconId = "";
        public string Name = "";
        public string Note = "";
        public string Status = "";
        // Małe ikony części z przepisu; brakujące są wyszarzone.
        public List<(string partId, bool owned)> Parts = new List<(string, bool)>();
        public int Uses;
        public int MaxUses;
        public bool Selected;
    }

    // Lista pod jednym nagłówkiem.
    public class WorkshopSection
    {
        public string Title = "";
        public List<WorkshopRow> Rows = new List<WorkshopRow>();
    }

    // Strona jednej części: do czego się przyda.
    public class PartPage
    {
        public string IconId = "";
        public string Title = "";
        public string Description = "";
        public string Stock = "";
        public string Effect = "";
        public List<TileContent> MakesTiles = new List<TileContent>();
        public List<TileContent> UpgradesTiles = new List<TileContent>();
    }
}
