using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: gotowa sztuka wyposażenia (GDD 4.10): przedmiot, jego ulepszenia i ile użyć zostało.
    /// Gotowego przedmiotu nie można zmienić: ubywa tylko użyć (ExpeditionSystem, ExpeditionEventSystem), a naprawa
    /// w Warsztacie przywraca wszystkie (WorkshopSystem).
    /// ReturnPart: część z przepisu, która wraca po ostatnim użyciu (ulepszenie Drut), albo null.
    /// Leży w EquipmentStore, a na czas wyprawy w Expedition.Items.
    /// </summary>
    public class EquipmentItem
    {
        public const int BaseUses = 2;

        public int Id { get; }
        public EquipmentDefinition Definition { get; }
        public IReadOnlyList<PartDefinition> Upgrades { get; }
        public PartDefinition ReturnPart { get; }
        public int UsesLeft { get; private set; }

        public string Name
        {
            get { return Definition.Name; }
        }

        public int MaxUses
        {
            get { return BaseUses + Sum(part => part.ExtraUses); }
        }

        public bool IsUsed
        {
            get { return UsesLeft < MaxUses; }
        }

        public bool IsWornOut
        {
            get { return UsesLeft <= 0; }
        }

        public int ExtraTime
        {
            get { return Definition.ExtraTime + Sum(part => part.ExtraTime); }
        }

        public int StressReliefPerDay
        {
            get { return Sum(part => part.StressReliefPerDay); }
        }

        public bool NeedsCrewSlot
        {
            get { return !Any(part => part.FreesCrewSlot); }
        }

        public bool RevealsSurprises
        {
            get { return Any(part => part.RevealsSurprises); }
        }

        public EquipmentItem(int id, EquipmentDefinition definition, IReadOnlyList<PartDefinition> upgrades = null,
            PartDefinition returnPart = null, int? usesLeft = null)
        {
            Id = id;
            Definition = definition ?? throw new ArgumentNullException(nameof(definition));
            Upgrades = new List<PartDefinition>(upgrades ?? new PartDefinition[0]);
            ReturnPart = returnPart;
            UsesLeft = usesLeft ?? MaxUses;
        }

        public bool HasUpgrade(string partId)
        {
            return partId != null && Any(part => part.Id == partId);
        }

        public void Use()
        {
            if (IsWornOut)
                throw new InvalidOperationException($"{Name}: brak uzyc.");
            UsesLeft--;
        }

        public void Repair()
        {
            if (IsWornOut)
                throw new InvalidOperationException($"{Name}: zuzytego przedmiotu nie da sie naprawic.");
            UsesLeft = MaxUses;
        }

        private int Sum(Func<PartDefinition, int> value)
        {
            int total = 0;
            foreach (PartDefinition part in Upgrades)
                total += value(part);
            return total;
        }

        private bool Any(Func<PartDefinition, bool> matches)
        {
            foreach (PartDefinition part in Upgrades)
            {
                if (matches(part))
                    return true;
            }
            return false;
        }
    }
}
