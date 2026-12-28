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

        public string Id => id;

        public SettlementUpgradeDefinition ToDefinition()
        {
            return new SettlementUpgradeDefinition(id, displayName, description, woodCost, stoneCost,
                position != null ? position.Id : null, thresholdBonus, restStressRelief);
        }
    }
}
