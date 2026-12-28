using System.Collections.Generic;
using Core;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: jedno źródło kolorów ikonek (sprite'y w TMP Sprite Assets "ResourceIcons" i "StatusIcons").
    /// Każdy kolor należy do JEDNEGO elementu gry, więc ten sam status albo zasób wygląda tak samo na całym ekranie.
    /// Statusy po rodzinie (StatusDefinition.FamilyId): stopnie jednego stanu dzielą kolor, stopień widać cyfrą.
    /// Czerwień zostaje dla zagrożenia (UiColors.DangerHex), więc żadna ikonka nie jest czerwona.
    /// Zmienia: nic. Używane przez: builder atlasów ikonek (tekstury generowane z tych kolorów), testy unikalności.
    /// Nowy status: dopisz kolor tutaj i przebuduj atlas, inaczej status nie ma ikonki.
    /// </summary>
    public static class UiIconPalette
    {
        public static readonly IReadOnlyDictionary<string, Color32> Resources = new Dictionary<string, Color32>
        {
            ["food"] = new Color32(0xE0, 0xA0, 0x62, 0xFF),
            ["water"] = new Color32(0x5B, 0xA6, 0xF5, 0xFF)
        };

        // Ikony surowców w paskach i oknach (w tekście takie same); leki i części są białe.
        public static Color ResourceTint(ResourceType resource)
        {
            switch (resource)
            {
                case ResourceType.Food: return Resources["food"];
                case ResourceType.Water: return Resources["water"];
                case ResourceType.Wood: return new Color32(0xC4, 0x93, 0x55, 0xFF);
                case ResourceType.Stone: return new Color32(0xA7, 0xB0, 0xB9, 0xFF);
                default: return UiColors.Text;
            }
        }

        // Stres to nie status, tylko skala osadnika, ale jego ikonka stoi obok statusów i jest w tym samym atlasie.
        public const string Stress = "stress";

        public static readonly IReadOnlyDictionary<string, Color32> Statuses = new Dictionary<string, Color32>
        {
            [StatusIds.Hunger] = new Color32(0xFF, 0xA7, 0x26, 0xFF),     // pomarańcz
            [StatusIds.Thirst] = new Color32(0x00, 0xAC, 0xC1, 0xFF),     // cyjan
            [StatusIds.Fatigue] = new Color32(0xB0, 0xBE, 0xC5, 0xFF),    // jasnoszary
            [StatusIds.Rested] = new Color32(0x66, 0xBB, 0x6A, 0xFF),     // zieleń (dobry status)
            [StatusIds.Skill] = new Color32(0x26, 0xA6, 0x9A, 0xFF),      // morski
            [Stress] = new Color32(0xAB, 0x47, 0xBC, 0xFF),               // fiolet
            [StatusIds.Wounded] = new Color32(0xF4, 0x8F, 0xB1, 0xFF),    // róż
            ["burn"] = new Color32(0xFF, 0xEB, 0x3B, 0xFF),               // żółty
            ["sickness"] = new Color32(0xC0, 0xB2, 0x3A, 0xFF),           // oliwka
            [StatusIds.Conflict] = new Color32(0x5C, 0x6B, 0xC0, 0xFF)            // indygo
        };
    }
}
