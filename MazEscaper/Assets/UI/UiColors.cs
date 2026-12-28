using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: paleta interfejsu (plansza "propozycja układu ekranu"): jedno miejsce dla kodu widoków i dla
    /// skórki nakładanej na scenę i prefaby. Powierzchnie z obwódką używają sprite'a UiSkin.Surface, który
    /// wnętrze rysuje ciemniej niż brzeg, więc kolor takiej powierzchni to kolor jej obwódki.
    /// </summary>
    public static class UiColors
    {
        // Powierzchnie.
        public static readonly Color Background = new Color32(0x16, 0x1B, 0x21, 0xFF);
        public static readonly Color Panel = new Color32(0x1F, 0x26, 0x2E, 0xFF);
        public static readonly Color PanelBorder = new Color32(0x2D, 0x37, 0x41, 0xFF);
        public static readonly Color Row = new Color32(0x25, 0x2E, 0x37, 0xFF);
        public static readonly Color RowDimmed = new Color32(0x1B, 0x22, 0x29, 0xFF);
        public static readonly Color ControlBorder = new Color32(0x3A, 0x46, 0x51, 0xFF);
        public static readonly Color Placeholder = new Color32(0x2A, 0x33, 0x3C, 0xFF);
        public static readonly Color Track = new Color32(0x2D, 0x37, 0x41, 0xFF);
        public static readonly Color Overlay = new Color32(0x0F, 0x13, 0x17, 0xE0);
        public static readonly Color Text = new Color32(0xE6, 0xEA, 0xEE, 0xFF);
        public static readonly Color TextSoft = new Color32(0xC9, 0xD1, 0xD8, 0xFF);
        // Ikona rzeczy, której osada nie ma.
        public static readonly Color IconDimmed = new Color32(0x6A, 0x75, 0x80, 0xFF);
        public static readonly Color Muted = new Color32(0x9A, 0xA4, 0xAE, 0xFF);

        // Zdjęcie osoby, której nie ma dziś w osadzie (mnożnik koloru zdjęcia).
        public static readonly Color PhotoDimmed = new Color32(0x6E, 0x78, 0x82, 0xFF);

        // Kartka z zeszytu i pismo na niej.
        public static readonly Color Paper = new Color32(0xE4, 0xE1, 0xD8, 0xFF);
        public static readonly Color Ink = new Color32(0x22, 0x28, 0x2F, 0xFF);
        public static readonly Color InkSoft = new Color32(0x5B, 0x61, 0x68, 0xFF);
        public static readonly Color Stress = new Color32(0xB5, 0x65, 0xC9, 0xFF);

        // Akcja główna i wybór (niebieski); niewybrany przełącznik to zwykły przycisk.
        public static readonly Color Primary = new Color32(0x4C, 0x8D, 0xD6, 0xFF);
        public static readonly Color ToggleOn = Primary;
        // Wnętrze wybranego kafelka z niebieską obwódką (tekst zostaje czytelny).
        public static readonly Color SelectedFill = new Color32(0x25, 0x38, 0x4C, 0xFF);
        public static readonly Color ToggleOff = ControlBorder;

        public static readonly Color Danger = new Color32(0xE5, 0x73, 0x73, 0xFF);

        // Kość: jasna ścianka z ciemną liczbą; premia oczek to pomarańczowa ramka (jak premia do produkcji).
        public static readonly Color DieFace = Text;
        public static readonly Color DieValue = Background;
        public static readonly Color Bonus = new Color32(0xFF, 0xB7, 0x4D, 0xFF);
        public static readonly Color Warning = new Color32(0xFF, 0xD5, 0x4F, 0xFF);
        public static readonly Color Good = new Color32(0x81, 0xC7, 0x84, 0xFF);
        // Postęp wyprawy: rozstrzygnięte, czekające na decyzję, przed ekipą. Po kolorach, z których korzysta: pola statyczne powstają po kolei.
        public static readonly Color StepDone = Good;
        public static readonly Color StepWaiting = Primary;
        public static readonly Color StepAhead = Track;

        // Miejsce, na które można upuścić przeciąganą kość: niebieska obwódka na półprzezroczystym tle.
        public static readonly Color DropTarget = new Color(Primary.r, Primary.g, Primary.b, 0.55f);

        // Mapa labiryntu: strefy, ściany (ciemniejsze tam, gdzie nic nie wiadomo) i strefa zgodna ze wskazówkami.
        public static readonly Color MapUnknown = new Color32(0x1A, 0x20, 0x27, 0xFF);
        public static readonly Color MapKnown = new Color32(0x2C, 0x36, 0x41, 0xFF);
        public static readonly Color MapSettlement = new Color32(0x3A, 0x46, 0x53, 0xFF);
        public static readonly Color MapClue = new Color32(0x4A, 0x33, 0x18, 0xFF);
        public static readonly Color MapWall = new Color32(0x6E, 0x7A, 0x87, 0xFF);
        public static readonly Color MapFaintWall = new Color32(0x30, 0x3A, 0x45, 0xFF);
        public static readonly Color MapGate = TextSoft;

        public static Color Of(CardTone tone)
        {
            return tone == CardTone.Warning ? Warning : tone == CardTone.Good ? Good : TextSoft;
        }

        public static string HexOf(CardTone tone)
        {
            return tone == CardTone.Warning ? WarningHex : tone == CardTone.Good ? PositiveStatusHex : TextHex;
        }

        // Kolory w tekście TMP (rich text). Każdy kolor ma jedno znaczenie:
        // - czerwony: zagrożenie (ryzyko stanowiska, niedobór);
        // - zielony: coś dobrego dla osoby (dobry status);
        // - pomarańczowy: premia do produkcji (cecha, Wprawa);
        // - żółty: ostrzeżenie (zapasu na niewiele dni);
        // - szary: tekst pomocniczy.
        // Złe statusy nie mają własnego koloru: są pogrubione (UiText.Status), żeby czerwień zostala dla zagrożeń.
        public const string DangerHex = "#E57373";
        public const string PositiveStatusHex = "#81C784";
        public const string BonusHex = "#FFB74D";
        public const string MutedHex = "#9AA4AE";
        public const string PrimaryHex = "#4C8DD6";
        public const string TextHex = "#E6EAEE";
        public const string SoftHex = "#C9D1D8";
        // Strefa, która pasuje do wskazówek (ten sam ciepły odcień co na mapie).
        public const string ClueHex = "#F0C78E";
        public const string WarningHex = "#FFD54F";
    }
}
