using Core;
using UnityEngine;

namespace Data
{
    /// <summary>
    /// Rola: stanowisko produkcyjne jako asset (co produkuje, ile kości dziennie przyjmuje, ile surowca daje oczko).
    /// Grze daje czystą PositionDefinition.
    /// Używane przez: GameContentAsset.
    /// </summary>
    [CreateAssetMenu(fileName = "Position", menuName = "MazEscaper/Position")]
    public class PositionAsset : ScriptableObject
    {
        [SerializeField] private string id = "";
        [SerializeField] private string displayName = "";
        [SerializeField] private ResourceType resource;
        [SerializeField] private int diceLimitPerDay = 6;
        [Tooltip("Tyle surowca daje jedno oczko.")]
        [SerializeField] private int unitsPerPip = 1;
        [Tooltip("Status, ktory moze dostac pracujacy tu mieszkaniec (GDD 5.6). Puste = bez ryzyka.")]
        [SerializeField] private StatusAsset riskStatus;

        public string Id => id;

        public PositionDefinition ToDefinition()
        {
            return new PositionDefinition(id, displayName, resource, diceLimitPerDay,
                riskStatus != null ? riskStatus.Id : null, unitsPerPip);
        }
    }
}
