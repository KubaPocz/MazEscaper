using Core;

namespace Simulation
{
    /// <summary>
    /// Rola: skąd bot wie, który sektor na granicy mapy zmapować (jedyna różnica między botami do porównania:
    /// gracz bez wiedzy o labiryncie i gracz, który zna położenie celów). Mniejszy priorytet = ważniejszy cel.
    /// </summary>
    public interface IExplorationPolicy
    {
        string Name { get; }

        // true: najpierw wyprawy jednodniowe, priorytet tylko wśród nich (bez wiedzy lepiej nie ryzykować nocy);
        // false: priorytet ważniejszy od długości wyprawy.
        bool PreferOneDayTrips { get; }
        double Priority(GameState state, Sector frontier);
    }
}
