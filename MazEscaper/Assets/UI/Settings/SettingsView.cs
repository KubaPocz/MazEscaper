using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace UI
{
    /// <summary>
    /// Rola: okno ustawień: głośność, obraz i samouczek. Każda zmiana działa od razu, bez przycisku "Zapisz".
    /// Zmienia: ustawienia przez SettingsService. Używane przez: MainMenuView, PauseView.
    /// </summary>
    public class SettingsView : MonoBehaviour
    {
        [SerializeField] private WindowView window;
        [SerializeField] private SettingsService service;
        [SerializeField] private VolumeRowView music;
        [SerializeField] private VolumeRowView ambience;
        [SerializeField] private VolumeRowView effects;
        [Tooltip("Pełny ekran, okno.")]
        [SerializeField] private TabStripView screenTabs;
        [Tooltip("W kolejności PictureQuality.")]
        [SerializeField] private TabStripView qualityTabs;
        [Tooltip("Włączony, wyłączony.")]
        [SerializeField] private TabStripView tutorialTabs;

        private void Awake()
        {
            music.Changed += value => service.Change(settings => settings.Music = value);
            ambience.Changed += value => service.Change(settings => settings.Ambience = value);
            effects.Changed += value => service.Change(settings => settings.Effects = value);
            screenTabs.Clicked += tab => service.Change(settings => settings.FullScreen = tab == 0);
            qualityTabs.Clicked += tab => service.Change(settings => settings.Quality = (PictureQuality)tab);
            tutorialTabs.Clicked += tab => service.Change(settings => settings.Tutorial = tab == 0);
            service.Changed += Refresh;
        }

        private void OnDestroy()
        {
            service.Changed -= Refresh;
        }

        public void Open()
        {
            Refresh();
            window.Open();
        }

        private void Refresh()
        {
            GameSettings settings = service.Current;
            music.Show(settings.Music);
            ambience.Show(settings.Ambience);
            effects.Show(settings.Effects);
            screenTabs.Select(settings.FullScreen ? 0 : 1);
            qualityTabs.Select((int)settings.Quality);
            tutorialTabs.Select(settings.Tutorial ? 0 : 1);
        }
    }
}
