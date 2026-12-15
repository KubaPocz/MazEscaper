using System;

namespace Simulation
{
    /// <summary>
    /// Rola: bot zakończył swoje komendy, a fazy nadal nie da się zakończyć (błąd bota albo reguł).
    /// </summary>
    public class BotStuckException : Exception
    {
        public BotStuckException(string message) : base(message)
        {
        }
    }
}
