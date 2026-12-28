using System;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: którą osobę gracz teraz trzyma. Zgłasza ją PersonTokenView, a panel wyprawy słucha Changed i podświetla,
    /// gdzie można ją upuścić (to samo co DieDrag dla kości).
    /// Zmienia: tylko własny stan; stanu gry nie.
    /// </summary>
    public static class PersonDrag
    {
        /// <summary>Trzymana osoba albo null.</summary>
        public static PersonTokenView Current { get; private set; }

        public static event Action Changed;

        public static void Begin(PersonTokenView person)
        {
            Current = person;
            Changed?.Invoke();
        }

        public static void End(PersonTokenView person)
        {
            if (Current != person)
                return;
            Current = null;
            Changed?.Invoke();
        }

        // Pola statyczne przeżywają wejście w tryb gry, gdy edytor nie przeładowuje domeny.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Current = null;
            Changed = null;
        }
    }
}
