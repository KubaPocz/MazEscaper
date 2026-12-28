using System.Collections.Generic;
using Core;
using UnityEngine;

namespace Data
{
    /// <summary>
    /// Rola: ulepszenie osady (koszt i działanie) do edycji w Inspectorze.
    /// ToDefinition daje SettlementUpgradeDefinition dla Core. Używane przez: GameContentAsset.
    /// </summary>
    [CreateAssetMenu(fileName = "SettlementUpgrade", menuName = "MazEscaper/Settlement Upgrade")]
    public class SettlementUpgradeAsset : ScriptableObject
    {
        [SerializeField] private string id = "";
        [SerializeField] private string displayName = "";
        [Tooltip("Krótki opis w oknie ulepszeń.")]
        [SerializeField] private string description = "";
        [SerializeField] private int woodCost;
        [SerializeField] private int stoneCost;
        [Tooltip("Stanowisko, na którym każdy próg daje więcej. Puste = nie dotyczy stanowiska.")]
        [SerializeField] private PositionAsset position;
        [Tooltip("O tyle więcej daje każdy próg sumy oczek na tym stanowisku.")]
        [SerializeField] private int thresholdBonus;
        [Tooltip("O tyle procent więcej stresu zdejmuje dzień wolny.")]
        [SerializeField] private int restStressRelief;
        [Tooltip("O tyle dni dłużej trwa Wypoczęty.")]
        [SerializeField] private int restedExtraDays;
        [Tooltip("O tyle mniej dni wolnych zdejmuje Silne zmęczenie.")]
        [SerializeField] private int restDaysReduction;
        [Header("Magazyn")]
        [SerializeField] private ResourceType storageResource = ResourceType.Food;
        [SerializeField] private int storageBonus;
        [Tooltip("Jaka część żywności się psuje (100 = jak zwykłe, 50 = o połowę mniej).")]
        [SerializeField] private int spoilagePercent = 100;
        [Header("Ochrona przed wydarzeniami")]
        [SerializeField] private List<SettlementEventAsset> immuneEvents = new List<SettlementEventAsset>();
        [Tooltip("Kara do produkcji z tego wydarzenia jest słabsza o softenPercent.")]
        [SerializeField] private SettlementEventAsset softenedEvent;
        [SerializeField] private int softenPercent;
        [Header("Mniejsze zużycie materiału")]
        [SerializeField] private PositionAsset upkeepPosition;
        [SerializeField] private int upkeepReduction;

        public string Id => id;

        public SettlementUpgradeDefinition ToDefinition()
        {
            return new SettlementUpgradeDefinition(id, displayName, description, woodCost, stoneCost,
                position != null ? position.Id : null, thresholdBonus, restStressRelief, restedExtraDays,
                storageResource, storageBonus, spoilagePercent, immuneEvents.ConvertAll(e => e.Id),
                softenedEvent != null ? softenedEvent.Id : null, softenPercent,
                upkeepPosition != null ? upkeepPosition.Id : null, upkeepReduction, restDaysReduction);
        }
    }
}
