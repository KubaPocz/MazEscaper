using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: zmiana stresu osadnika do raportu wieczornego: z ilu na ile i dlaczego. Tylko dane.
    /// Tworzy: StressSystem.
    /// </summary>
    public class StressChange
    {
        public int ResidentId { get; }
        public int Before { get; }
        public int After { get; }
        public IReadOnlyList<StressReason> Reasons { get; }

        public StressChange(int residentId, int before, int after, IReadOnlyList<StressReason> reasons)
        {
            ResidentId = residentId;
            Before = before;
            After = after;
            Reasons = reasons;
        }
    }
}
