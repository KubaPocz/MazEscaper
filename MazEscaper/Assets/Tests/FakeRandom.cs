using System.Collections.Generic;
using Core;

namespace Tests
{
    // Losowanie sterowane z testu: Chance zwraca ChanceResult i zapamiętuje pytane szanse,
    // NextInt zwraca minimum albo NextIntOverride (np. górny koniec zakresu).
    public class FakeRandom : IRandom
    {
        public bool ChanceResult { get; set; }
        public bool NextIntReturnsMax { get; set; }
        public List<float> ChanceRequests { get; } = new List<float>();

        public int Seed => 0;

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (maxExclusive <= minInclusive)
                return minInclusive;
            return NextIntReturnsMax ? maxExclusive - 1 : minInclusive;
        }

        public float NextFloat()
        {
            return 0f;
        }

        public bool Chance(float probability)
        {
            ChanceRequests.Add(probability);
            return ChanceResult;
        }
    }
}
