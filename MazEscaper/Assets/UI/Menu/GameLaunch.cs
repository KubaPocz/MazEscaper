using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: czy po wczytaniu sceny pokazać menu główne. Nowa gra wczytuje scenę od nowa i wtedy menu ma się nie pojawić.
    /// Zmienia: tylko własny znacznik. Używane przez: GameController.
    /// </summary>
    public static class GameLaunch
    {
        private static bool skipMenu;

        public static void SkipMenuOnce()
        {
            skipMenu = true;
        }

        public static bool TakeSkipMenu()
        {
            bool skip = skipMenu;
            skipMenu = false;
            return skip;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            skipMenu = false;
        }
    }
}
