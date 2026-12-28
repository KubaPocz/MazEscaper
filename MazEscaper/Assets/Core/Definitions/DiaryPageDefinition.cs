namespace Core
{
    /// <summary>
    /// Rola: kartka z dziennika poprzedniej osady (GDD 8.2): leży przy swoim punkcie orientacyjnym.
    /// Text dzieli akapity znakiem nowej linii; w miejsce CluePlaceholder wchodzi prawdziwa wskazówka z tej gry (DiaryWords).
    /// Tylko dane. Tworzy: GameContent. Używają: DiarySystem, widoki.
    /// </summary>
    public class DiaryPageDefinition
    {
        public const string CluePlaceholder = "{clue}";

        public Landmark Landmark { get; }
        // Dzień poprzedniej osady, z którego pochodzi wpis.
        public int WrittenDay { get; }
        public string Text { get; }
        public string Author { get; }

        public DiaryPageDefinition(Landmark landmark, int writtenDay, string text, string author)
        {
            Landmark = landmark;
            WrittenDay = writtenDay;
            Text = text;
            Author = author;
        }
    }
}
