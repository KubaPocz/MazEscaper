using System;

namespace Core
{
    /// <summary>
    /// Rola: czynność pomocnicza w osadzie (GDD 4.3, np. Ognisko): cel przydziału bez produkcji,
    /// z limitem punktów na całą osadę i kosztem w surowcu za każdy punkt (płaconym wieczorem).
    /// AvailableDuringEventId: czynność jest dostępna tylko w dniu tego wydarzenia (null = zawsze).
    /// MinDieValue: najmniejsza wartość kości, którą można tu przydzielić (Opieka: 4; 1 = dowolna kość).
    /// StressRelief: o tyle spada wieczorem stres, gdy leży tu kość: każdego w osadzie (Ognisko) albo rozmówcy (Rozmowa).
    /// Tylko dane. Tworzy: GameContent. Używają: AssignmentRules, ActionRules, SettlementEventRules.
    /// </summary>
    public class ActionDefinition
    {
        public string Id { get; }
        public string Name { get; }
        public int DiceLimitPerDay { get; }
        public ResourceType CostResource { get; }
        public int CostPerDie { get; }
        public string AvailableDuringEventId { get; }
        public ActionKind Kind { get; }
        public int MinDieValue { get; }
        public int StressRelief { get; }

        public ActionDefinition(string id, string name, int diceLimitPerDay, ResourceType costResource = ResourceType.Wood,
            int costPerDie = 0, string availableDuringEventId = null, ActionKind kind = ActionKind.EventResponse, int minDieValue = 1,
            int stressRelief = 0)
        {
            if (kind == ActionKind.Care && availableDuringEventId != null)
                throw new ArgumentException($"Czynnosc '{id}': opieka jest dostepna wtedy, gdy sa ranni, nie w dniu wydarzenia.");
            if (diceLimitPerDay < 1)
                throw new ArgumentException($"Czynnosc '{id}': limit punktow musi wynosic co najmniej 1.");
            if (minDieValue < 1)
                throw new ArgumentException($"Czynnosc '{id}': wymagana wartosc kosci musi wynosic co najmniej 1.");
            if (stressRelief < 0)
                throw new ArgumentException($"Czynnosc '{id}': ulga w stresie nie moze byc ujemna.");
            if (costPerDie < 0)
                throw new ArgumentException($"Czynnosc '{id}': koszt nie moze byc ujemny.");

            Id = id;
            Name = name;
            DiceLimitPerDay = diceLimitPerDay;
            CostResource = costResource;
            CostPerDie = costPerDie;
            AvailableDuringEventId = availableDuringEventId;
            Kind = kind;
            MinDieValue = minDieValue;
            StressRelief = stressRelief;
        }
    }
}
