using System.Collections.Generic;
using Core;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: poznane id w PlayerPrefs, osobny klucz na każdy rodzaj wiedzy (profil gracza na tym komputerze, niezależnie od zapisu rozgrywki).
    /// </summary>
    public class PlayerPrefsKnownIdsStore : IKnownIdsStore
    {
        public const string Statuses = "MazEscaper.KnownStatuses";
        public const string Discoveries = "MazEscaper.Discoveries";

        private readonly string key;

        public PlayerPrefsKnownIdsStore(string key)
        {
            this.key = key;
        }

        public IEnumerable<string> Load()
        {
            string value = PlayerPrefs.GetString(key, "");
            return value.Length == 0 ? new string[0] : value.Split(',');
        }

        public void Save(IEnumerable<string> ids)
        {
            PlayerPrefs.SetString(key, string.Join(",", ids));
            PlayerPrefs.Save();
        }
    }
}
