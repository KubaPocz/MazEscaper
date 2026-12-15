using System;

namespace Core
{
    /// <summary>
    /// Rola: czynność pomocnicza w osadzie (GDD 4.3, np. Ognisko): cel przydziału bez produkcji,
    /// z limitem punktów na całą osadę i kosztem w surowcu za każdy punkt (płaconym wieczorem).
    /// AvailableDuringEventId: czynność jest dostępna tylko w dniu tego wydarzenia (null = zawsze).
    /// Tylko dane. Tworzy: GameContent. Używają: AssignmentRules, ActionRules, SettlementEventRules.
    /// </summary>
    public class ActionDefinition
    {
        public string Id { get; }
        public string Name { get; }
        public int PointLimitPerDay { get; }
        public ResourceType CostResource { get; }
        public int CostPerPoint { get; }
        public string AvailableDuringEventId { get; }
        public ActionKind Kind { get; }

        public ActionDefinition(string id, string name, int pointLimitPerDay, ResourceType costResource = ResourceType.Wood,
            int costPerPoint = 0, string availableDuringEventId = null, ActionKind kind = ActionKind.EventResponse)
        {
            if (kind == ActionKind.Care && availableDuringEventId != null)
                throw new ArgumentException($"Czynnosc '{id}': opieka jest dostepna wtedy, gdy sa ranni, nie w dniu wydarzenia.");
            if (pointLimitPerDay < 1)
                throw new ArgumentException($"Czynnosc '{id}': limit punktow musi wynosic co najmniej 1.");
            if (costPerPoint < 0)
                throw new ArgumentException($"Czynnosc '{id}': koszt nie moze byc ujemny.");

            Id = id;
            Name = name;
            PointLimitPerDay = pointLimitPerDay;
            CostResource = costResource;
            CostPerPoint = costPerPoint;
            AvailableDuringEventId = availableDuringEventId;
            Kind = kind;
        }
    }
}
