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
        [Header("Materiał zużywany w każdym dniu pracy (0 = nic)")]
        [SerializeField] private ResourceType upkeepResource = ResourceType.Wood;
        [SerializeField] private int upkeepAmount;
        [Tooltip("Tyle surowca daje oczko, gdy brakuje materiału.")]
        [SerializeField] private int unitsWithoutUpkeep;
        [Header("Premie za wyrzucone kości")]
        [Tooltip("Za każdą parę kości z tym samym wynikiem (Wyrąb).")]
        [SerializeField] private int pairBonus;
        [Tooltip("Za każdą kość z co najmniej takim wynikiem (Kamieniołom).")]
        [SerializeField] private int highDieMin;
        [SerializeField] private int highDieBonus;
        [Tooltip("Stanowisko wydobywa ze złoża, które się kończy.")]
        [SerializeField] private bool hasDeposit;
        [Tooltip("Status, który może dostać pracujący tu mieszkaniec (GDD 5.6). Puste = bez ryzyka.")]
        [SerializeField] private StatusAsset riskStatus;

        public string Id => id;

        public PositionDefinition ToDefinition()
        {
            return new PositionDefinition(id, displayName, resource, diceLimitPerDay,
                riskStatus != null ? riskStatus.Id : null, unitsPerPip, upkeepResource, upkeepAmount, unitsWithoutUpkeep,
                pairBonus, highDieMin, highDieBonus, hasDeposit);
        }
    }
}
