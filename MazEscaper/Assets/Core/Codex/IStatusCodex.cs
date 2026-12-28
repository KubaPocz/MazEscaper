using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: wiedza gracza o statusach (które już spotkał). Należy do profilu gracza, nie do jednej rozgrywki:
    /// status objaśniony w pierwszej partii nie wraca jako nowość w kolejnych.
    /// Używane przez: StatusDiscoveryRules, UI (karta "Nowy status", słownik).
    /// </summary>
    public interface IStatusCodex
    {
        bool IsKnown(string statusId);
        void MarkKnown(string statusId);
    }

    /// <summary>Rola: trwałe miejsce na id, które gracz już poznał: statusy, odkrycia (plik, PlayerPrefs, pamięć w testach).</summary>
    public interface IKnownIdsStore
    {
        IEnumerable<string> Load();
        void Save(IEnumerable<string> ids);
    }
}
