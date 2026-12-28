using Core;
using UnityEngine;

namespace Data
{
    /// <summary>
    /// Rola: wydarzenie w osadzie (GDD 4.9) do edycji w Inspectorze. ToDefinition daje SettlementEventDefinition.
    /// </summary>
    [CreateAssetMenu(fileName = "SettlementEvent", menuName = "MazEscaper/Settlement Event")]
    public class SettlementEventAsset : ScriptableObject
    {
        [SerializeField] private string id = "";
        [SerializeField] private string displayName = "";
        [SerializeField] private bool isNegative = true;
        [Tooltip("Announced: zapowiedź rano, zachodzi następnego dnia (pogoda). Immediate: od razu.")]
        [SerializeField] private EventTiming timing = EventTiming.Immediate;
        [SerializeField] private EventCondition condition = EventCondition.None;
        [SerializeField] private int weight = 1;
        [Tooltip("Waga w drugiej części gry (GameConfig.LateEventsFromDay).")]
        [SerializeField] private int lateWeight = 1;
        [SerializeField] private int durationDays = 1;
        [SerializeField] private int durationMaxDays = 1;

        [Header("Skutki na każdy dzień trwania")]
        [SerializeField] private int foodProductionPercent;
        [SerializeField] private int waterProductionPercent;
        [SerializeField] private int waterConsumptionPercent;

        [Header("Skutki wieczorem (drugie liczby: gdy ktoś odpowiedział)")]
        [SerializeField] private int foodLossPercent;
        [SerializeField] private int counteredFoodLossPercent;
        [SerializeField] private StatusAsset eveningStatus;
        [SerializeField] private int eveningStatusCount;
        [SerializeField] private int counteredStatusCount;

        [Header("Skutki nocne (wieczorem każdego dnia trwania)")]
        [SerializeField] private StatusAsset nightStatus;
        [SerializeField] private int nightStatusChancePercent;
        [Tooltip("Odpowiedź: czynność, która wykonana tego dnia łagodzi skutki.")]
        [SerializeField] private ActionAsset counterAction;

        public string Id => id;

        public SettlementEventDefinition ToDefinition()
        {
            return new SettlementEventDefinition(id, displayName, isNegative, timing, weight, condition,
                durationDays, durationMaxDays, foodProductionPercent, waterProductionPercent, waterConsumptionPercent,
                foodLossPercent, eveningStatus != null ? eveningStatus.Id : null, eveningStatusCount,
                nightStatus != null ? nightStatus.Id : null, nightStatusChancePercent,
                counterAction != null ? counterAction.Id : null, counteredFoodLossPercent, counteredStatusCount, lateWeight);
        }
    }
}
