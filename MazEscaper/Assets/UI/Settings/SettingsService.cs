using System;
using System.Collections.Generic;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: jedyne miejsce, które trzyma ustawienia gracza, zapisuje je i stosuje do obrazu. Głośności i samouczek
    /// czytają stąd ci, których dotyczą.
    /// Zmienia: tryb okna, poziom jakości Unity i zapis ustawień. Używane przez: SettingsView, TutorialView, dźwięk.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class SettingsService : MonoBehaviour
    {
        // Nazwy poziomów z Project Settings > Quality, w kolejności PictureQuality.
        public static readonly IReadOnlyList<string> QualityNames = new[] { "Low", "Medium", "PC" };
        // Okno zajmuje tyle ekranu, żeby zmieściła się jeszcze jego belka.
        private const float WindowPart = 0.8f;

        private ISettingsStore store;

        public GameSettings Current { get; private set; }

        public event Action Changed;

        private void Awake()
        {
            store = new PlayerPrefsSettingsStore();
            Current = store.Load();
            ApplyScreen();
            ApplyQuality();
        }

        public void Change(Action<GameSettings> change)
        {
            bool fullScreen = Current.FullScreen;
            PictureQuality quality = Current.Quality;
            change(Current);
            store.Save(Current);
            if (Current.FullScreen != fullScreen)
                ApplyScreen();
            if (Current.Quality != quality)
                ApplyQuality();
            Changed?.Invoke();
        }

        private void ApplyScreen()
        {
            if (Screen.fullScreen == Current.FullScreen)
                return;
            Resolution desktop = Screen.currentResolution;
            if (Current.FullScreen)
                Screen.SetResolution(desktop.width, desktop.height, FullScreenMode.FullScreenWindow);
            else
                Screen.SetResolution((int)(desktop.width * WindowPart), (int)(desktop.height * WindowPart), FullScreenMode.Windowed);
        }

        private void ApplyQuality()
        {
            int level = Array.IndexOf(QualitySettings.names, QualityNames[(int)Current.Quality]);
            if (level >= 0 && level != QualitySettings.GetQualityLevel())
                QualitySettings.SetQualityLevel(level, true);
        }
    }
}
