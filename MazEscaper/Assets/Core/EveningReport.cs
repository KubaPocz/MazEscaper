using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: wynik rozliczenia wieczoru (tylko do odczytu).
    /// Brak = potrzeba minus zużycie. Lost = nadwyżka, która przepadła przez pojemność magazynu.
    /// EventLostFood: żywność zabrana przez wydarzenie (Szczury). UsedWood, UsedStone: materiał stanowisk, czynności i Warsztat.
    /// Portion: porcja, którą osada naprawdę zjadła. UnsuppliedPositionIds: stanowiska, które pracowały bez materiału.
    /// Hungry/ThirstyResidentIds: kto nie dostał pełnej dawki (dostaje Głód/Pragnienie, GDD 4.5).
    /// </summary>
    public class EveningReport
    {
        public int NeededFood { get; }
        public int UsedFood { get; }
        public int SpoiledFood { get; }
        public int NeededWater { get; }
        public int UsedWater { get; }
        public int ProducedFood { get; }
        public int ProducedWater { get; }
        public int LostFood { get; }
        public int LostWater { get; }
        public int ProducedWood { get; }
        public int ProducedStone { get; }
        public int LostWood { get; }
        public int LostStone { get; }
        public int EventLostFood { get; }
        public int UsedWood { get; }
        public int UsedStone { get; }
        public FoodPortion Portion { get; }
        public IReadOnlyList<string> UnsuppliedPositionIds { get; }
        public IReadOnlyList<int> HungryResidentIds { get; }
        public IReadOnlyList<int> ThirstyResidentIds { get; }

        public int MissingFood
        {
            get { return NeededFood - UsedFood; }
        }

        public int MissingWater
        {
            get { return NeededWater - UsedWater; }
        }

        public EveningReport(int neededFood, int usedFood, int spoiledFood, int neededWater, int usedWater)
            : this(neededFood, usedFood, spoiledFood, neededWater, usedWater, 0, 0, 0, 0, null, null)
        {
        }

        public EveningReport(int neededFood, int usedFood, int spoiledFood, int neededWater, int usedWater,
            int producedFood, int producedWater, int lostFood, int lostWater,
            IReadOnlyList<int> hungryResidentIds = null, IReadOnlyList<int> thirstyResidentIds = null,
            int producedWood = 0, int producedStone = 0, int lostWood = 0, int lostStone = 0,
            int eventLostFood = 0, int usedWood = 0, int usedStone = 0, FoodPortion portion = FoodPortion.Normal,
            IReadOnlyList<string> unsuppliedPositionIds = null)
        {
            NeededFood = neededFood;
            UsedFood = usedFood;
            SpoiledFood = spoiledFood;
            NeededWater = neededWater;
            UsedWater = usedWater;
            ProducedFood = producedFood;
            ProducedWater = producedWater;
            LostFood = lostFood;
            LostWater = lostWater;
            ProducedWood = producedWood;
            ProducedStone = producedStone;
            LostWood = lostWood;
            LostStone = lostStone;
            EventLostFood = eventLostFood;
            UsedWood = usedWood;
            UsedStone = usedStone;
            Portion = portion;
            UnsuppliedPositionIds = unsuppliedPositionIds ?? new string[0];
            HungryResidentIds = hungryResidentIds ?? new int[0];
            ThirstyResidentIds = thirstyResidentIds ?? new int[0];
        }
    }
}