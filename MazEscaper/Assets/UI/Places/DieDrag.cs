using System;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: którą kość osadnika gracz teraz trzyma. Jedno miejsce dla całego interfejsu: zgłasza ją DieView,
    /// a budynki, wydarzenia i lista osadników słuchają Changed i podświetlają, gdzie można ją położyć.
    /// Zmienia: tylko własny stan; stanu gry nie.
    /// </summary>
    public static class DieDrag
    {
        /// <summary>Trzymana kość albo null.</summary>
        public static DieView Current { get; private set; }

        public static event Action Changed;

        public static void Begin(DieView die)
        {
            Current = die;
            Changed?.Invoke();
        }

        public static void End(DieView die)
        {
            if (Current != die)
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
