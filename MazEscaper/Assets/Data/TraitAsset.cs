using Core;
using UnityEngine;

namespace Data
{
    /// <summary>
    /// Rola: cecha pasywna jako asset (edycja w Inspectorze). Grze daje czystą TraitDefinition.
    /// Procenty: 25 = +25%, -25 = -25%. Efekty, których jeszcze nie ma w grze, zostają zerem.
    /// Używane przez: GameContentAsset.
    /// </summary>
    [CreateAssetMenu(fileName = "Trait", menuName = "MazEscaper/Trait")]
    public class TraitAsset : ScriptableObject
    {
        [SerializeField] private string id = "";
        [SerializeField] private string displayName = "";
        [SerializeField] private TraitDomain domain;
        [SerializeField] private int foodProductionPercent;
        [SerializeField] private int waterProductionPercent;
        [SerializeField] private int consumptionPercent;
        [SerializeField] private int expeditionAccidentPercent;

        public string Id => id;

        public TraitDefinition ToDefinition()
        {
            return new TraitDefinition(id, displayName, domain, foodProductionPercent, waterProductionPercent, consumptionPercent,
                expeditionAccidentPercent);
        }
    }
}
