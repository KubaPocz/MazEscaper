using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: decyzje gracza przy planowaniu wyprawy (GDD 3.1-3.4): cel, rodzaj misji, ekipa,
    /// zapas na dodatkowy dzień (asekuracja przed nieplanowanym noclegiem), zabrane wyposażenie. Tylko dane, bez reguł.
    /// Ocenia ExpeditionRules.Estimate, wysyła PlanExpeditionCommand.
    /// </summary>
    public class ExpeditionPlan
    {
        public MissionType Mission { get; }
        public GridPosition Target { get; }
        public IReadOnlyList<int> MemberIds { get; }
        public bool ExtraSupplyDay { get; }
        // Numery sztuk z EquipmentStore.
        public IReadOnlyList<int> ItemIds { get; }

        public ExpeditionPlan(MissionType mission, GridPosition target, IEnumerable<int> memberIds, bool extraSupplyDay = false,
            IEnumerable<int> itemIds = null)
        {
            Mission = mission;
            Target = target;
            MemberIds = new List<int>(memberIds ?? new int[0]);
            ExtraSupplyDay = extraSupplyDay;
            ItemIds = new List<int>(itemIds ?? new int[0]);
        }
    }
}
