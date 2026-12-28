using System;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: czy gracz chce teraz widzieć szczegóły (nazwy i opisy zamiast samych ikon). Jedno miejsce dla całego interfejsu:
    /// włącza je DetailsKey, a każdy widok słucha Changed albo używa komponentu DetailsOnly.
    /// Zmienia: tylko własny stan; stanu gry nie.
    /// </summary>
    public static class DetailsMode
    {
        public static bool Shown { get; private set; }

        public static event Action<bool> Changed;

        public static void Set(bool shown)
        {
            if (Shown == shown)
                return;
            Shown = shown;
            Changed?.Invoke(shown);
        }

        // Pola statyczne przeżywają wejście w tryb gry, gdy edytor nie przeładowuje domeny.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Shown = false;
            Changed = null;
        }
    }
}
