using System;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: ustawienia w PlayerPrefs jako JSON. Brak albo uszkodzony zapis daje ustawienia domyślne,
    /// a pole dodane w nowszej wersji gry swoją wartość domyślną.
    /// </summary>
    public class PlayerPrefsSettingsStore : ISettingsStore
    {
        public const string DefaultKey = "MazEscaper.Settings";

        private readonly string key;

        public PlayerPrefsSettingsStore(string key = DefaultKey)
        {
            this.key = key;
        }

        public GameSettings Load()
        {
            var settings = new GameSettings();
            try
            {
                JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(key, "{}"), settings);
                return settings;
            }
            catch (ArgumentException)
            {
                return new GameSettings();
            }
        }

        public void Save(GameSettings settings)
        {
            PlayerPrefs.SetString(key, JsonUtility.ToJson(settings));
        }
    }
}
