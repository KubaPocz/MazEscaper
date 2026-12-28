using System.Collections.Generic;
using UnityEngine;

namespace UI
{
    /// <summary>
    /// Rola: lista wyglądów osadników do edycji w Inspectorze. Nowy model: dopisz wygląd i imiona, kod się nie zmienia.
    /// Używane przez: UiPortraits (wczytuje jedyny taki plik z Resources).
    /// </summary>
    [CreateAssetMenu(menuName = "MazEscaper/Settler Looks")]
    public class SettlerLooksAsset : ScriptableObject
    {
        [SerializeField] private List<SettlerLook> looks = new List<SettlerLook>();

        public IReadOnlyList<SettlerLook> Looks => looks;
    }
}
