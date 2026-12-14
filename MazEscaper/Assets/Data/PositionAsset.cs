using Core;
using UnityEngine;

namespace Data
{
    /// <summary>
    /// Rola: stanowisko produkcyjne jako asset (co produkuje, ile punktów dziennie przyjmuje).
    /// Grze daje czystą PositionDefinition.
    /// Używane przez: GameContentAsset.
    /// </summary>
    [CreateAssetMenu(fileName = "Position", menuName = "MazEscaper/Position")]
    public class PositionAsset : ScriptableObject
    {
        [SerializeField] private string id = "";
        [SerializeField] private string displayName = "";
        [SerializeField] private ResourceType resource;
        [SerializeField] private int pointLimitPerDay = 6;
        [Tooltip("Status, ktory moze dostac pracujacy tu mieszkaniec (GDD 5.6). Puste = bez ryzyka.")]
        [SerializeField] private StatusAsset riskStatus;

        public string Id => id;

        public PositionDefinition ToDefinition()
        {
            return new PositionDefinition(id, displayName, resource, pointLimitPerDay,
                riskStatus != null ? riskStatus.Id : null);
        }
    }
}
