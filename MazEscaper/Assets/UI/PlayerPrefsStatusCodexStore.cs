using System.Collections.Generic;
using Core;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: poznane statusy w PlayerPrefs (profil gracza na tym komputerze, niezależnie od zapisu rozgrywki).
    /// </summary>
    public class PlayerPrefsStatusCodexStore : IStatusCodexStore
    {
        private const string Key = "MazEscaper.KnownStatuses";

        public IEnumerable<string> Load()
        {
            string value = PlayerPrefs.GetString(Key, "");
            return value.Length == 0 ? new string[0] : value.Split(',');
        }

        public void Save(IEnumerable<string> statusIds)
        {
            PlayerPrefs.SetString(Key, string.Join(",", statusIds));
            PlayerPrefs.Save();
        }
    }
}
