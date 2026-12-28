using Core;

namespace UI
{
    /// <summary>
    /// Rola: labirynt bez tajemnic na koniec gry: kopia stanu, w której każda strefa jest zmapowana. Prawdziwego stanu nie rusza,
    /// bo liczby na ekranie końca mówią, ile gracz odkrył sam. Używane przez: EndingView.
    /// </summary>
    public static class EndingMap
    {
        public static GameState Revealed(GameState state)
        {
            GameState copy = SaveMapper.ToState(SaveMapper.ToData(state), state.Content);
            foreach (Sector sector in copy.Labyrinth.All)
            {
                if (!sector.IsKnown)
                    sector.State = SectorState.Mapped;
            }
            return copy;
        }
    }
}
