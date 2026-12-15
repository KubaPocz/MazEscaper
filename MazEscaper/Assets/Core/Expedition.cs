using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: wysłana wyprawa (GDD 2.2): kto, dokąd, kiedy wraca, ile zapasów niesie.
    /// Ekipa jest poza osadą od DepartureDay do ReturnDay włącznie (bez PA, je własne zapasy, GDD 3.4).
    /// ReturnDay może przesunąć się o dzień przez wypadek (nieplanowany nocleg, GDD 3.5).
    /// Result jest null, dopóki ekipa nie wróci.
    /// Zmienia: ExpeditionSystem (zapasy, czas, powrót, wynik).
    /// </summary>
    public class Expedition
    {
        public int Id { get; }
        public MissionType Mission { get; }
        public GridPosition Target { get; }
        public IReadOnlyList<int> MemberIds { get; }
        public int DepartureDay { get; }
        public int PlannedReturnDay { get; }
        public int PlannedTime { get; }
        public int FoodPacked { get; }
        public int WaterPacked { get; }

        public int ReturnDay { get; set; }
        public int TimeSpent { get; set; }
        public int FoodLeft { get; set; }
        public int WaterLeft { get; set; }
        public bool AccidentRolled { get; set; }
        public bool HadAccident { get; set; }
        public ExpeditionResult Result { get; set; }

        public bool IsFinished
        {
            get { return Result != null; }
        }

        public Expedition(int id, ExpeditionPlan plan, ExpeditionEstimate estimate)
        {
            Id = id;
            Mission = plan.Mission;
            Target = plan.Target;
            MemberIds = new List<int>(plan.MemberIds);
            DepartureDay = estimate.DepartureDay;
            PlannedReturnDay = estimate.ReturnDay;
            ReturnDay = estimate.ReturnDay;
            PlannedTime = estimate.TotalTime;
            TimeSpent = estimate.TotalTime;
            FoodPacked = estimate.Food;
            WaterPacked = estimate.Water;
            FoodLeft = estimate.Food;
            WaterLeft = estimate.Water;
        }

        public bool Includes(int residentId)
        {
            foreach (int id in MemberIds)
            {
                if (id == residentId)
                    return true;
            }
            return false;
        }

        // Czy ekipa jest poza osadą w danym dniu (cały dzień, także dzień powrotu: wraca wieczorem).
        public bool IsAwayOn(int day)
        {
            return day >= DepartureDay && day <= ReturnDay;
        }
    }
}
