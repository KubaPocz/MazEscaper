using Core;
using UnityEngine;

namespace Data
{
    /// <summary>
    /// Rola: sytuacja startowa (jeden plus, jeden minus) do edycji w Inspectorze.
    /// ToDefinition daje StartingSituationDefinition dla Core. Używane przez: GameContentAsset.
    /// </summary>
    [CreateAssetMenu(fileName = "StartingSituation", menuName = "MazEscaper/Starting Situation")]
    public class StartingSituationAsset : ScriptableObject
    {
        [SerializeField] private string id = "";
        [SerializeField] private string displayName = "";
        [TextArea] [SerializeField] private string description = "";
        [Tooltip("Minus jednym zdaniem, bez kropki.")]
        [SerializeField] private string harderText = "";
        [Tooltip("Plus jednym zdaniem, bez kropki.")]
        [SerializeField] private string easierText = "";
        [Header("Stanowisko")]
        [SerializeField] private PositionAsset position;
        [Tooltip("Jaka czesc premii z progow zostaje na tym stanowisku (100 = cala).")]
        [SerializeField] private int thresholdBonusPercent = 100;
        [Header("Labirynt")]
        [Tooltip("O tyle wiecej czesci w kazdej strefie z czesciami.")]
        [SerializeField] private int extraPartsPerSector;
        [Tooltip("O tyle dni dluzszy licznik zamykania (ujemne = krotszy).")]
        [SerializeField] private int closingDaysChange;
        [Header("Wydarzenia i ulepszenia")]
        [SerializeField] private SettlementEventAsset frequentEvent;
        [Tooltip("Waga tego wydarzenia (200 = dwa razy czesciej).")]
        [SerializeField] private int eventWeightPercent = 100;
        [SerializeField] private SettlementUpgradeAsset cheaperUpgrade;
        [Tooltip("Cena tego ulepszenia (50 = polowa).")]
        [SerializeField] private int upgradeCostPercent = 100;
        [Header("Start")]
        [SerializeField] private int knownItemSchematics;
        [Tooltip("Pojemnosc magazynu zywnosci i wody (0 = jak zwykle).")]
        [SerializeField] private int foodWaterCapacity;
        [Tooltip("Zapas zywnosci i wody na start (0 = jak zwykle).")]
        [SerializeField] private int startingSupplies;

        public string Id => id;

        public StartingSituationDefinition ToDefinition()
        {
            return new StartingSituationDefinition(id, displayName, description, harderText, easierText,
                position != null ? position.Id : null, thresholdBonusPercent, extraPartsPerSector,
                frequentEvent != null ? frequentEvent.Id : null, eventWeightPercent,
                cheaperUpgrade != null ? cheaperUpgrade.Id : null, upgradeCostPercent,
                knownItemSchematics, foodWaterCapacity, startingSupplies, closingDaysChange);
        }
    }
}
