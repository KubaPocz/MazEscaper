using System;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: czy gra stoi, bo gracz otworzył pauzę. Zatrzymuje czas świata; kamera i dźwięk sprawdzają Active same,
    /// bo nie zależą od czasu świata.
    /// Zmienia: Time.timeScale. Używane przez: PauseView, World.SettlementCamera.
    /// </summary>
    public static class GamePause
    {
        public static bool Active { get; private set; }

        public static event Action<bool> Changed;

        public static void Set(bool active)
        {
            if (Active == active)
                return;
            Active = active;
            Time.timeScale = active ? 0 : 1;
            Changed?.Invoke(active);
        }

        // Pola statyczne przeżywają wejście w tryb gry, gdy edytor nie przeładowuje domeny.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Active = false;
            Changed = null;
            Time.timeScale = 1;
        }
    }
}
