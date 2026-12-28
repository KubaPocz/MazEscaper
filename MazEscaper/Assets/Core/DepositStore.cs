using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: złoża przy osadzie (GDD 4.6): ile surowca stanowisko może jeszcze dać z pełną wydajnością.
    /// Tylko stanowiska z PositionDefinition.HasDeposit. Same dane; plon liczy ProductionRules, zmienia DepositSystem.
    /// </summary>
    public class DepositStore
    {
        private readonly Dictionary<string, int> left = new Dictionary<string, int>();

        public DepositStore(GameConfig config, GameContent content)
        {
            foreach (PositionDefinition position in content.Positions)
            {
                if (position.HasDeposit)
                    left[position.Id] = config.DepositStart;
            }
        }

        public IReadOnlyDictionary<string, int> All => left;

        // null: stanowisko nie ma złoża (Uprawa, Studnia).
        public int? Left(string positionId)
        {
            return left.TryGetValue(positionId, out int amount) ? amount : (int?)null;
        }

        public void Set(string positionId, int amount)
        {
            if (left.ContainsKey(positionId))
                left[positionId] = System.Math.Max(0, amount);
        }
    }
}
