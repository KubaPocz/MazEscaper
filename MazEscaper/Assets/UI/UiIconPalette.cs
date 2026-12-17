using System.Collections.Generic;
using Core;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: jedno źródło kolorów ikonek-placeholderów (kwadraty w TMP Sprite Assets "ResourceIcons" i "StatusIcons").
    /// Każdy kolor należy do JEDNEGO elementu gry, więc ten sam status albo zasób wygląda tak samo na całym ekranie.
    /// Czerwień tylko dla zagrożenia życia (Ciężko ranny), jak w UiColors.
    /// Zmienia: nic. Używane przez: builder atlasów ikonek (tekstury generowane z tych kolorów), testy unikalności.
    /// Nowy status: dopisz kolor tutaj i przebuduj atlas, inaczej status nie ma ikonki.
    /// </summary>
    public static class UiIconPalette
    {
        public static readonly IReadOnlyDictionary<string, Color32> Resources = new Dictionary<string, Color32>
        {
            ["food"] = new Color32(141, 90, 43, 255),
            ["water"] = new Color32(47, 128, 237, 255)
        };

        public static readonly IReadOnlyDictionary<string, Color32> Statuses = new Dictionary<string, Color32>
        {
            [StatusIds.Hunger] = new Color32(0xFF, 0xA7, 0x26, 0xFF),     // pomarańcz
            [StatusIds.Thirst] = new Color32(0x00, 0xAC, 0xC1, 0xFF),     // cyjan
            [StatusIds.Fatigue] = new Color32(0xB0, 0xBE, 0xC5, 0xFF),    // jasnoszary
            [StatusIds.Exhaustion] = new Color32(0x54, 0x6E, 0x7A, 0xFF), // łupek
            [StatusIds.Rested] = new Color32(0x66, 0xBB, 0x6A, 0xFF),     // zieleń (dobry status)
            [StatusIds.Skill] = new Color32(0x26, 0xA6, 0x9A, 0xFF),      // morski
            [StatusIds.Fear] = new Color32(0xAB, 0x47, 0xBC, 0xFF),       // fiolet
            [StatusIds.Wounded] = new Color32(0xF4, 0x8F, 0xB1, 0xFF),    // róż
            [StatusIds.SevereWound] = new Color32(0xD3, 0x2F, 0x2F, 0xFF), // czerwień: grozi śmiercią
            ["burn"] = new Color32(0xFF, 0xEB, 0x3B, 0xFF),               // żółty
            ["cold"] = new Color32(0x90, 0xCA, 0xF9, 0xFF),               // błękit
            ["sickness"] = new Color32(0x82, 0x77, 0x17, 0xFF),           // oliwka
            ["conflict"] = new Color32(0x5C, 0x6B, 0xC0, 0xFF)            // indygo
        };
    }
}
