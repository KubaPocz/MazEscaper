namespace Core
{
    /// <summary>
    /// Rola: faza dnia. Początek dnia (wydarzenia, wymarsz ekipy, rzut kośćmi) to nie osobna faza: PhaseSystem robi go
    /// przy wejściu w dzień. Liczby są w zapisie gry: 0 miał dawny Poranek (SaveMapper czyta go jako dzień).
    /// </summary>
    public enum Phase
    {
        Day = 1,
        Evening = 2
    }
}
