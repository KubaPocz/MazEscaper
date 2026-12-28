using System.Collections.Generic;
using Core;

namespace Simulation
{
    /// <summary>
    /// Rola: kogo bot wysyła na wyprawę. Osobna strategia, żeby zmierzyć, czy dobór składu do celu opłaca się bardziej
    /// niż ciągłe wysyłanie tych samych osób.
    /// Zwraca size osób, mniej (gdy brak chętnych), albo null, gdy nie ma kogo wysłać.
    /// </summary>
    public interface ICrewPolicy
    {
        string Name { get; }

        List<int> Choose(GameState state, MissionType mission, Sector target, int size);
    }
}
