namespace Core
{
    /// <summary>
    /// Rola: jedyny generator losowości w grze, odtwarzalny z seeda (ARCHITECTURE 7).
    /// Algorytm SplitMix64 napisany ręcznie, bo System.Random nie gwarantuje tej samej sekwencji
    /// między wersjami .NET i platformami, a seed z logu musi odtworzyć błąd z playtestu.
    /// Zmienia: tylko własny stan (każde losowanie przesuwa sekwencję).
    /// </summary>
    public class SeededRandom : IRandom
    {
        private const ulong Increment = 0x9E3779B97F4A7C15UL;
        private const ulong Mix1 = 0xBF58476D1CE4E5B9UL;
        private const ulong Mix2 = 0x94D049BB133111EBUL;
        private const float FloatUnit = 1f / (1 << 24);

        private ulong state;

        public int Seed { get; }

        // Pozycja w sekwencji. Zapis gry (Część 6) zapamiętuje ją, a wczytanie przywraca,
        // żeby po wczytaniu losowanie szło dalej tak samo jak bez przerwy.
        public ulong State
        {
            get { return state; }
            set { state = value; }
        }

        public SeededRandom(int seed)
        {
            Seed = seed;
            state = (ulong)(uint)seed;
        }

        // Losowa liczba z [minInclusive, maxExclusive). Pusty przedział zwraca minInclusive.
        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
                return minInclusive;
            ulong range = (ulong)((long)maxExclusive - minInclusive);
            return (int)(minInclusive + (long)((NextUInt() * range) >> 32));
        }

        // Losowa liczba z [0, 1).
        public float NextFloat()
        {
            return (NextUInt() >> 8) * FloatUnit;
        }

        public bool Chance(float probability)
        {
            return NextFloat() < probability;
        }

        private ulong NextUInt()
        {
            state += Increment;
            ulong z = state;
            z = (z ^ (z >> 30)) * Mix1;
            z = (z ^ (z >> 27)) * Mix2;
            z ^= z >> 31;
            return z >> 32;
        }
    }
}
