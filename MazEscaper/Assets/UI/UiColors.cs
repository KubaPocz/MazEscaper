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
        public static readonly Color ToggleOff = new Color32(0x3A, 0x44, 0x50, 0xFF);

        // Kolory w tekście TMP (rich text).
        public const string NegativeStatusHex = "#E57373";
        public const string PositiveStatusHex = "#81C784";
    }
}
