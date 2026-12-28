namespace UI
{
    /// <summary>
    /// Rola: skala tekstu interfejsu (hierarchia: na czym gracz ma się skupić).
    /// - Title: tytuł panelu.
    /// - Key: liczba lub fakt, od którego zależy decyzja (wolne kości, czas wyprawy, ryzyko).
    /// - Body: zwykły tekst.
    /// - Secondary: objaśnienia i szczegóły (mniejsze i wyciszone, do przeczytania tylko w razie potrzeby).
    /// - Caption: nagłówek sekcji (WIELKIE LITERY, wyciszony), porządkuje panel bez przyciągania wzroku.
    /// Rozmiary w tagach &lt;size&gt; są bezwzględne (px przy 1920x1080), żeby wyglądały tak samo w każdym polu tekstu.
    /// </summary>
    public static class UiStyle
    {
        public const int TitleSize = 26;
        public const int KeySize = 24;
        public const int BodySize = 18;
        public const int SecondarySize = 15;
        public const int CaptionSize = 14;

        public static string Key(string text)
        {
            return $"<size={KeySize}><b>{text}</b></size>";
        }

        public static string Secondary(string text)
        {
            return $"<size={SecondarySize}><color={UiColors.MutedHex}>{text}</color></size>";
        }

        public static string Caption(string text)
        {
            return $"<size={CaptionSize}><b><color={UiColors.MutedHex}>{text.ToUpperInvariant()}</color></b></size>";
        }

        // Wiersz "ETYKIETA   wartość" z wartością wyrównaną do kolumny, także w zawiniętych liniach.
        public static string Row(string caption, string value, int valueColumnPercent = 30)
        {
            return $"{Caption(caption)}<indent={valueColumnPercent}%>{value}</indent>";
        }
    }
}
