using System;

namespace Core
{
    /// <summary>
    /// Rola: zapis nie pasuje do gry (inna wersja formatu albo id spoza obecnej treści).
    /// </summary>
    public class SaveFormatException : Exception
    {
        public SaveFormatException(string message) : base(message)
        {
        }
    }
}
