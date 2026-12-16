using System;

namespace Core
{
    /// <summary>
    /// Rola: szansa na Strach (GDD 5.8, 5.9). Bazowa szansa ze źródła (śmierć towarzysza, noc w groźnym sektorze)
    /// razy morale osady: do FearLowMoraleMax x2, od FearHighMoraleMin o połowę mniej.
    /// Zmienia: nic. Używane przez: FearSystem, UI.
    /// </summary>
    public static class FearRules
    {
        public static int ChancePercent(GameState state, int basePercent)
        {
            GameConfig config = state.Config;
            int chance = basePercent;
            if (state.Morale <= config.FearLowMoraleMax)
                chance *= 2;
            else if (state.Morale >= config.FearHighMoraleMin)
                chance /= 2;
            return Math.Max(0, Math.Min(100, chance));
        }

        public static bool IsDangerousNight(GameState state, Expedition expedition)
        {
            return state.Labyrinth.Get(expedition.Target).Threat == ThreatLevel.High;
        }
    }
}
