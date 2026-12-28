using System;
using System.Collections.Generic;

namespace UI
{
    /// <summary>
    /// Rola: rejestr źródeł treści podpowiedzi dla linków TMP ("status:hunger" -> opis statusu).
    /// Widok, który zna stan gry, rejestruje źródło dla prefiksu; TmpLinkTooltip pyta o treść po id linku.
    /// Zmienia: tylko własną listę źródeł.
    /// </summary>
    public static class LinkTooltips
    {
        private static readonly Dictionary<string, Func<string, string>> Sources = new Dictionary<string, Func<string, string>>();

        public static void Register(string prefix, Func<string, string> source)
        {
            Sources[prefix] = source;
        }

        public static void Unregister(string prefix)
        {
            Sources.Remove(prefix);
        }

        // Treść dla linku albo null, gdy prefiks nieznany lub źródło nic nie zwraca.
        public static string Resolve(string linkId)
        {
            foreach (KeyValuePair<string, Func<string, string>> source in Sources)
            {
                if (linkId.StartsWith(source.Key, StringComparison.Ordinal))
                    return source.Value(linkId.Substring(source.Key.Length));
            }
            return null;
        }
    }
}
