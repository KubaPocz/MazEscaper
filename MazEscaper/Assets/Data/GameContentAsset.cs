using System.Collections.Generic;
using Core;
using UnityEngine;

namespace Data
{
    /// <summary>
    /// Rola: cała treść gry w jednym assecie (listy cech, stanowisk, statusów, imion).
    /// ToContent buduje czysty GameContent; jego konstruktor sprawdza puste pola i powtórzone id.
    /// Używane przez: GameController.
    /// </summary>
    [CreateAssetMenu(fileName = "GameContent", menuName = "MazEscaper/Game Content")]
    public class GameContentAsset : ScriptableObject
    {
        [SerializeField] private List<TraitAsset> traits = new List<TraitAsset>();
        [SerializeField] private List<PositionAsset> positions = new List<PositionAsset>();
        [SerializeField] private List<StatusAsset> statuses = new List<StatusAsset>();
        [SerializeField] private List<ActionAsset> actions = new List<ActionAsset>();
        [SerializeField] private List<SettlementEventAsset> events = new List<SettlementEventAsset>();
        [SerializeField] private List<ExpeditionEventAsset> expeditionEvents = new List<ExpeditionEventAsset>();
        [SerializeField] private List<PartAsset> parts = new List<PartAsset>();
        [SerializeField] private List<EquipmentAsset> equipment = new List<EquipmentAsset>();
        [SerializeField] private List<SettlementUpgradeAsset> settlementUpgrades = new List<SettlementUpgradeAsset>();
        [SerializeField] private List<StartingSituationAsset> situations = new List<StartingSituationAsset>();
        [SerializeField] private List<WishAsset> wishes = new List<WishAsset>();
        [SerializeField] private List<DiaryPageAsset> pages = new List<DiaryPageAsset>();
        [SerializeField] private List<string> residentNames = new List<string>();

        public GameContent ToContent()
        {
            var traitDefinitions = new List<TraitDefinition>();
            foreach (TraitAsset trait in traits)
                traitDefinitions.Add(trait != null ? trait.ToDefinition() : null);

            var positionDefinitions = new List<PositionDefinition>();
            foreach (PositionAsset position in positions)
                positionDefinitions.Add(position != null ? position.ToDefinition() : null);

            var statusDefinitions = new List<StatusDefinition>();
            foreach (StatusAsset status in statuses)
                statusDefinitions.Add(status != null ? status.ToDefinition() : null);

            var actionDefinitions = new List<ActionDefinition>();
            foreach (ActionAsset action in actions)
                actionDefinitions.Add(action != null ? action.ToDefinition() : null);

            var eventDefinitions = new List<SettlementEventDefinition>();
            foreach (SettlementEventAsset settlementEvent in events)
                eventDefinitions.Add(settlementEvent != null ? settlementEvent.ToDefinition() : null);

            var expeditionEventDefinitions = new List<ExpeditionEventDefinition>();
            foreach (ExpeditionEventAsset expeditionEvent in expeditionEvents)
                expeditionEventDefinitions.Add(expeditionEvent != null ? expeditionEvent.ToDefinition() : null);

            var equipmentDefinitions = new List<EquipmentDefinition>();
            foreach (EquipmentAsset item in equipment)
                equipmentDefinitions.Add(item != null ? item.ToDefinition() : null);

            var partDefinitions = new List<PartDefinition>();
            foreach (PartAsset part in parts)
                partDefinitions.Add(part != null ? part.ToDefinition() : null);

            var settlementUpgradeDefinitions = new List<SettlementUpgradeDefinition>();
            foreach (SettlementUpgradeAsset upgrade in settlementUpgrades)
                settlementUpgradeDefinitions.Add(upgrade != null ? upgrade.ToDefinition() : null);

            return new GameContent(traitDefinitions, positionDefinitions, new List<string>(residentNames), statusDefinitions,
                actionDefinitions, eventDefinitions, expeditionEventDefinitions, equipmentDefinitions, partDefinitions,
                settlementUpgradeDefinitions, situations.ConvertAll(situation => situation != null ? situation.ToDefinition() : null),
                wishes.ConvertAll(wish => wish != null ? wish.ToDefinition() : null),
                pages.ConvertAll(page => page != null ? page.ToDefinition() : null));
        }
    }
}
