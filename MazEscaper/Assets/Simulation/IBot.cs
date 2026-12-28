using System.Collections.Generic;
using Core;

namespace Simulation
{
    /// <summary>
    /// Rola: gracz komputerowy. Dostaje stan w danej fazie i zwraca komendy, takie same jak z interfejsu gracza.
    /// Komendy są pobierane leniwie: runner wykonuje każdą przed pobraniem następnej, więc bot widzi
    /// skutki swoich wcześniejszych decyzji (np. wolne punkty po przydziale). Przejścia fazy bot nie robi:
    /// to zadanie runnera (GameRunner), żeby każdy bot kończył fazę tak samo.
    /// </summary>
    public interface IBot
    {
        string Name { get; }
        IEnumerable<ICommand> Commands(GameState state);
    }
}
