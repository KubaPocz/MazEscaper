using System;

namespace Core
{
    /// <summary>
    /// Rola: jedna kość w puli ekipy: czyja (OwnerId null = z wyposażenia, np. Lina), ile oczek i czy już wydana.
    /// Oczka są po karach właściciela z chwili rzutu (Choroba, stres).
    /// Zmienia: ExpeditionDiceSystem.
    /// </summary>
    public class PoolDie
    {
        public int? OwnerId { get; }
        public int Value { get; internal set; }
        public bool Spent { get; internal set; }

        public PoolDie(int? ownerId, int value, bool spent = false)
        {
            if (value < 1)
                throw new ArgumentException("Kosc ma co najmniej 1 oczko.");
            OwnerId = ownerId;
            Value = value;
            Spent = spent;
        }
    }
}
