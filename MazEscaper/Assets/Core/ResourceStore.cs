using System;

namespace Core
{

    public class ResourceStore
    {
        private int capacity;
        private int currentAmount;

        public ResourceStore(int capacity)
        {
            if (capacity < 0)
                throw new System.ArgumentOutOfRangeException(nameof(capacity), "Capacity cannot be negative");

            this.capacity = capacity;
            this.currentAmount = 0;
        }

        public int Capacity
        {
            get { return capacity; }
        }

        public int CurrentAmount
        {
            get { return currentAmount; }
        }

        // Odtworzenie z zapisu: stan magazynu bez logiki dodawania (pojemność nadal obowiązuje).
        internal void SetAmount(int amount)
        {
            currentAmount = Math.Max(0, Math.Min(capacity, amount));
        }

        // Rozbudowa magazynu (ulepszenia osady): na stałe, zapas się nie zmienia.
        internal void Expand(int extra)
        {
            if (extra < 0)
                throw new ArgumentOutOfRangeException(nameof(extra), "Extra capacity cannot be negative");
            capacity += extra;
        }

        public int AddResource(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(nameof(amount),"Amount cannot be negative");
            int spaceLeft = capacity - currentAmount;
            int amountToAdd = Math.Min(spaceLeft, amount);
            currentAmount += amountToAdd;
            return amountToAdd;
        }

        public int RemoveResource(int amount)
        {
            int amountToRemove = PreviewRemove(amount);
            currentAmount -= amountToRemove;
            return amountToRemove;
        }

        public int PreviewRemove(int amount)
        {
            if (amount < 0)
                throw new ArgumentOutOfRangeException(nameof(amount), "Amount cannot be negative");
            return Math.Min(currentAmount, amount);
        }
    }
}
