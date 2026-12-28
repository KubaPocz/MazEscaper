using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: wysłana wyprawa (GDD 2.2): kto, dokąd, kiedy wraca, ile zapasów niesie.
    /// Ekipa jest poza osadą od DepartureDay do ReturnDay włącznie (bez PA, je własne zapasy, GDD 3.4).
    /// ReturnDay może przesunąć się o dzień przez nocleg (Zapada noc, GDD 3.5).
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
        public bool ExtraSupplyDay { get; }
        // Zabrane przedmioty (na czas wyprawy nie ma ich w osadzie) i czas misji, który dają.
        public IReadOnlyList<EquipmentItem> Items { get; }
        public int ExtraTime { get; }
        // Kości ekipy na bieżącą kulminację (Komora, brama); poza nią puste albo wydane.
        public ExpeditionDicePool Dice { get; } = new ExpeditionDicePool();

        public int ReturnDay { get; set; }
        public int TimeSpent { get; set; }
        public int FoodLeft { get; set; }
        public int WaterLeft { get; set; }
        public ExpeditionResult Result { get; set; }
        // Zdarzenia w trakcie wyprawy (GDD 7): rozstrzygnięte i czekające na decyzję, w kolejności.
        public List<ExpeditionEventInstance> Events { get; } = new List<ExpeditionEventInstance>();
        // Skutki decyzji: misja przerwana (bez mapy i łupu), dodatkowy łup ze skrzyni.
        public bool TurnedBack { get; set; }
        // Ekipa wyjęła element ucieczki w Komorze mechanizmu; trafia do osady, gdy ktoś wróci.
        public bool CarriesElement { get; set; }
        public int BonusLootPercent { get; set; }
        // Znaleziska ze zdarzeń (GDD 6.3, 7.4): trafiają do magazynu, gdy ekipa wróci.
        public Dictionary<ResourceType, int> Finds { get; } = new Dictionary<ResourceType, int>();

        // Znalezione części (Saper rozbraja pułapkę) i niespodzianki kolejnych dni, które ekipa zna z góry (Szkło).
        public List<string> PartFinds { get; } = new List<string>();
        // Schematy ze Skrytki rzemieślnika; osada pozna je, gdy ekipa wróci.
        public List<Schematic> SchematicFinds { get; } = new List<Schematic>();
        public List<ExpeditionEventDefinition> Foreseen { get; } = new List<ExpeditionEventDefinition>();

        public void AddFind(ResourceType resource, int amount)
        {
            Finds.TryGetValue(resource, out int current);
            Finds[resource] = current + amount;
        }

        // Każdy może zająć się jednym zdarzeniem na wyprawę.
        public bool HasActed(int residentId)
        {
            return Events.Exists(instance => instance.ActorId == residentId);
        }

        // Czy ten przedmiot rozwiązał już na tej wyprawie zdarzenie: sam albo swoim ulepszeniem.
        public bool HasSolved(int itemId, bool byUpgrade)
        {
            return Events.Exists(instance => instance.ItemId == itemId && instance.ByUpgrade == byUpgrade);
        }

        // Pierwsze zdarzenie czekające na decyzję gracza albo null.
        public ExpeditionEventInstance PendingEvent
        {
            get
            {
                foreach (ExpeditionEventInstance instance in Events)
                {
                    if (!instance.IsResolved)
                        return instance;
                }
                return null;
            }
        }

        // Ile czasu mieści się w dniach do obecnego dnia powrotu.
        public int TimeBudgetDays
        {
            get { return ReturnDay - DepartureDay + 1; }
        }

        public bool IsFinished
        {
            get { return Result != null; }
        }

        public Expedition(int id, ExpeditionPlan plan, ExpeditionEstimate estimate, IReadOnlyList<EquipmentItem> items)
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
            ExtraSupplyDay = plan.ExtraSupplyDay;
            Items = new List<EquipmentItem>(items);
            ExtraTime = estimate.ExtraTime;
            FoodLeft = estimate.Food;
            WaterLeft = estimate.Water;
        }

        // Odtworzenie z zapisu (SaveMapper): pola stałe wprost, zmienne ustawia mapper.
        internal Expedition(int id, MissionType mission, GridPosition target, IEnumerable<int> memberIds, int departureDay,
            int plannedReturnDay, int plannedTime, int foodPacked, int waterPacked, bool extraSupplyDay,
            IEnumerable<EquipmentItem> items, int extraTime)
        {
            Id = id;
            Mission = mission;
            Target = target;
            MemberIds = new List<int>(memberIds);
            DepartureDay = departureDay;
            PlannedReturnDay = plannedReturnDay;
            ReturnDay = plannedReturnDay;
            PlannedTime = plannedTime;
            TimeSpent = plannedTime;
            FoodPacked = foodPacked;
            WaterPacked = waterPacked;
            ExtraSupplyDay = extraSupplyDay;
            Items = new List<EquipmentItem>(items);
            ExtraTime = extraTime;
        }

        // Plan, z którego powstała wyprawa: po odwołaniu gracz może go poprawić i wysłać ponownie.
        public ExpeditionPlan ToPlan()
        {
            var itemIds = new List<int>();
            foreach (EquipmentItem item in Items)
                itemIds.Add(item.Id);
            return new ExpeditionPlan(Mission, Target, MemberIds, ExtraSupplyDay, itemIds);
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
