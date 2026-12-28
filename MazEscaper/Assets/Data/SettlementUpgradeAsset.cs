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
        [Tooltip("Krotki opis w oknie ulepszen.")]
        [SerializeField] private string description = "";
        [SerializeField] private int woodCost;
        [SerializeField] private int stoneCost;
        [Tooltip("Stanowisko, na ktorym kazdy prog daje wiecej. Puste = nie dotyczy stanowiska.")]
        [SerializeField] private PositionAsset position;
        [Tooltip("O tyle wiecej daje kazdy prog sumy oczek na tym stanowisku.")]
        [SerializeField] private int thresholdBonus;
        [Tooltip("O tyle procent wiecej stresu zdejmuje dzien wolny.")]
        [SerializeField] private int restStressRelief;
        [Tooltip("O tyle dni dluzej trwa Wypoczety.")]
        [SerializeField] private int restedExtraDays;
        [Tooltip("O tyle mniej dni wolnych zdejmuje Silne zmeczenie.")]
        [SerializeField] private int restDaysReduction;
        [Header("Magazyn")]
        [SerializeField] private ResourceType storageResource = ResourceType.Food;
        [SerializeField] private int storageBonus;
        [Tooltip("Jaka czesc zywnosci sie psuje (100 = jak zwykle, 50 = o polowe mniej).")]
        [SerializeField] private int spoilagePercent = 100;
        [Header("Ochrona przed wydarzeniami")]
        [SerializeField] private List<SettlementEventAsset> immuneEvents = new List<SettlementEventAsset>();
        [Tooltip("Kara do produkcji z tego wydarzenia jest slabsza o softenPercent.")]
        [SerializeField] private SettlementEventAsset softenedEvent;
        [SerializeField] private int softenPercent;
        [Header("Mniejsze zuzycie materialu")]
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
