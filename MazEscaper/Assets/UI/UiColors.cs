using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: kolory interfejsu używane przez kod widoków (jedno miejsce zamiast wartości w każdym widoku).
    /// Kolory ustawione w scenie i prefabach zostają w Inspectorze; tu są tylko te, które kod zmienia w biegu.
    /// </summary>
    public static class UiColors
    {
        public static readonly Color ToggleOn = new Color32(0x4C, 0xAF, 0x50, 0xFF);
        public static readonly Color ToggleOff = new Color32(0x4A, 0x56, 0x64, 0xFF);

        // Kolory w tekście TMP (rich text). Każdy kolor ma jedno znaczenie:
        // - czerwony: zagrożenie (ryzyko stanowiska, niedobór);
        // - zielony: coś dobrego dla osoby (dobry status);
        // - pomarańczowy: premia do produkcji (cecha, Wprawa);
        // - szary: tekst pomocniczy.
        // Złe statusy nie mają własnego koloru: są pogrubione (UiText.Status), żeby czerwień zostala dla zagrożeń.
        public const string DangerHex = "#E57373";
        public const string PositiveStatusHex = "#81C784";
        public const string BonusHex = "#FFB74D";
        public const string MutedHex = "#9AA4AE";
    }
}
