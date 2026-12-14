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
        public int RestPoints { get; }
        public bool FullWorkDay { get; }
        public bool Rested { get; }
        public string SkillPositionId { get; }
        public IReadOnlyList<string> RiskStatusIds { get; }

        public ActivityOutcome(int residentId, int restPoints, bool fullWorkDay, bool rested,
            string skillPositionId, IReadOnlyList<string> riskStatusIds)
        {
            ResidentId = residentId;
            RestPoints = restPoints;
            FullWorkDay = fullWorkDay;
            Rested = rested;
            SkillPositionId = skillPositionId;
            RiskStatusIds = riskStatusIds ?? new string[0];
        }
    }
}
