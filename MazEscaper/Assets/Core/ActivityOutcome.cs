using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: wynik dnia pracy jednego mieszkańca, policzony wieczorem PRZED upływem czasu statusów
    /// (bo Wypoczęty i Wprawa z dzisiaj jeszcze działają), a zastosowany PO nim.
    /// Tylko dane. Tworzy: ActivityStatusSystem.Roll.
    /// </summary>
    public class ActivityOutcome
    {
        public int ResidentId { get; }
        public bool DayOff { get; }
        public bool Worked { get; }
        public bool Rested { get; }
        public string SkillPositionId { get; }
        public IReadOnlyList<string> RiskStatusIds { get; }
        public bool Crafted { get; }

        public ActivityOutcome(int residentId, bool dayOff, bool worked, bool rested,
            string skillPositionId, IReadOnlyList<string> riskStatusIds, bool crafted = false)
        {
            ResidentId = residentId;
            DayOff = dayOff;
            Worked = worked;
            Rested = rested;
            SkillPositionId = skillPositionId;
            RiskStatusIds = riskStatusIds ?? new string[0];
            Crafted = crafted;
        }
    }
}
