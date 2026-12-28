namespace UI
{
    /// <summary>
    /// Rola: treść wiersza "ikona albo zdjęcie, tytuł, opis pod nim i wartość z prawej", wspólna dla okien
    /// (zmiany w nocy, raport, magazyn, pomoc, karta osadnika). Kolory są już w tekście.
    /// Tylko dane. Używane przez: DetailRowView i klasy, które układają treść okien.
    /// </summary>
    public class DetailRow
    {
        /// <summary>Ikona z UiItemIcons; pusta, gdy wiersz ma zdjęcie albo ikonkę statusu.</summary>
        public string IconId { get; set; } = "";
        /// <summary>Ikonka statusu albo stresu (tag TMP).</summary>
        public string IconText { get; set; } = "";
        public SettlerPortrait? Portrait { get; set; }
        /// <summary>Kolor ikony: zwykły, ostrzeżenie albo coś dobrego.</summary>
        public CardTone Tone { get; set; }
        public string Title { get; set; } = "";
        public string Text { get; set; } = "";
        public string Side { get; set; } = "";
    }
}
