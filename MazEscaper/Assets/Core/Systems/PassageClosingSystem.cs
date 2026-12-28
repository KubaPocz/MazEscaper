using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: zamykanie przejść labiryntu (GDD 6.4), wieczorem po powrocie wypraw: zamyka zapowiedziane na dziś, a przejście
    /// na jutro zapowiada dziś, więc gracz planuje wyprawę, znając je. Kiedy ekipa idzie tą drogą, zamknięcie czeka do jutra.
    /// Zmienia: przejścia labiryntu, GameState.NextClosing i ClosedPassages, EventLog. Używane przez: EveningPhaseSystem.
    /// </summary>
    public static class PassageClosingSystem
    {
        public static void Evening(GameState state)
        {
            if (state.IsOver)
                return;
            CloseAnnounced(state);
            if (state.NextClosing == null && PassageClosingRules.NextDay(state) == state.CurrentDay + 1)
                Announce(state);
        }

        private static void CloseAnnounced(GameState state)
        {
            PassageClosing closing = state.NextClosing;
            if (closing == null || closing.Day > state.CurrentDay)
                return;
            // Od zapowiedzi mogło się zmienić, co gracz zna i którędy idzie ekipa.
            if (PassageClosingRules.IsOnRoute(state, closing.Passage))
            {
                state.NextClosing = new PassageClosing(closing.Passage, state.CurrentDay + 1);
                return;
            }
            state.NextClosing = null;
            if (!PassageClosingRules.CanClose(state, closing.Passage))
                return;
            state.Labyrinth.Disconnect(closing.Passage.First, closing.Passage.Second);
            state.ClosedPassages.Add(new PassageClosing(closing.Passage, state.CurrentDay));
            ChronicleSystem.Add(state, ChronicleKind.PassageClosed);
            state.EventLog.Add(state.CurrentDay, state.Phase, $"Zamknęło się przejście {PassageWords.Name(state.Labyrinth, closing.Passage)}.");
        }

        private static void Announce(GameState state)
        {
            List<SectorPair> candidates = PassageClosingRules.Candidates(state);
            if (candidates.Count == 0)
                return;
            SectorPair picked = candidates[state.Random.NextInt(0, candidates.Count)];
            state.NextClosing = new PassageClosing(picked, state.CurrentDay + 1);
            state.EventLog.Add(state.CurrentDay, state.Phase, $"Jutro wieczorem zamknie się przejście {PassageWords.Name(state.Labyrinth, picked)}.");
        }
    }
}
