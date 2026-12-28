using System.Collections.Generic;
using System.Text.RegularExpressions;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: wyróżnia w gotowym tekście z Core (dziennik zdarzeń) nazwy statusów i słowa o zasobach,
    /// tym samym stylem co reszta UI (UiText.Status, UiText.Resource).
    /// Core pisze zwykły tekst bez znaczników (nie zna UI), więc wyróżnianie dzieje się tutaj,
    /// na podstawie nazw z treści gry i listy odmian słów zasobów.
    /// Zmienia: nic. Tworzy: EventLogView (raz na treść gry).
    /// </summary>
    public class LogHighlighter
    {
        // Odmiany słów o zasobach, które pojawiają się w tekstach Core.
        private static readonly Dictionary<string, ResourceType> ResourceWords = new Dictionary<string, ResourceType>
        {
            { "zywnosc", ResourceType.Food }, { "zywnosci", ResourceType.Food },
            { "jedzenia", ResourceType.Food }, { "jedzenie", ResourceType.Food },
            { "woda", ResourceType.Water }, { "wody", ResourceType.Water }, { "wode", ResourceType.Water },
        };

        private readonly Dictionary<string, string> replacements = new Dictionary<string, string>();
        private readonly Regex pattern;

        public LogHighlighter(GameContent content)
        {
            foreach (StatusDefinition status in content.Statuses)
                replacements[status.Name] = UiText.Status(status);
            foreach (KeyValuePair<string, ResourceType> word in ResourceWords)
                replacements[word.Key] = UiText.Resource(word.Value, word.Key);

            // Dłuższe słowa najpierw, żeby "zywnosci" nie zostało złapane jako "zywnosc".
            var keys = new List<string>(replacements.Keys);
            keys.Sort((a, b) => b.Length.CompareTo(a.Length));
            for (int i = 0; i < keys.Count; i++)
                keys[i] = Regex.Escape(keys[i]);
            pattern = new Regex($@"\b({string.Join("|", keys)})\b", RegexOptions.CultureInvariant);
        }

        public string Highlight(string text)
        {
            return pattern.Replace(text, match => replacements[match.Value]);
        }
    }
}
