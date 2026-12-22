using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: tworzy początkową grupę mieszkańców (imiona, po jednej cesze osadowej i labiryntowej, GDD 5.7).
    /// Wejście: liczba osób, treść gry, ile osób może mieć tę samą cechę, generator losowości.
    /// Zmienia: nic poza stanem generatora losowości.
    /// Używane przez: GameState.
    /// </summary>
    public static class ResidentGeneratorSystem
    {
        public static List<Resident> Generate(int count, GameContent content, int maxPerTrait, IRandom random)
        {
            List<string> names = PickNames(count,content,random);
            List<TraitDefinition> settlement = PickTraits(count, TraitKind.Settlement, content, maxPerTrait, random);
            List<TraitDefinition> labyrinth = PickTraits(count, TraitKind.Labyrinth, content, maxPerTrait, random);
            
            var residents = new List<Resident>();
            for(int i =0; i < count; i++)
                residents.Add(new Resident(i,names[i], settlement[i], labyrinth[i]));
            return residents;
        }

        private static List<string> PickNames(int count, GameContent content, IRandom random)
        {
            var pool = new List<string>(content.ResidentNames);
            Shuffle(pool, random);
            var names = new List<string>();
            for (int i = 0; i < count; i++)
                names.Add(i < pool.Count ? pool[i] : "Osadnik" + (i + 1));
            return names;
        }

        // Cechy jednego rodzaju dla każdej osoby: z talii, w której każda cecha jest MaxResidentsPerTrait razy,
        // więc zestaw jest zróżnicowany, ale ta sama cecha może się powtórzyć (drugi Wodonosz zastąpi wysłanego).
        private static List<TraitDefinition> PickTraits(int count, TraitKind kind, GameContent content, int copies, IRandom random)
        {
            var deck = new List<TraitDefinition>();
            foreach (TraitDefinition trait in content.Traits)
            {
                for (int i = 0; trait.Kind == kind && i < copies; i++)
                    deck.Add(trait);
            }
            Shuffle(deck, random);
            // Więcej osób niż kart: talia od początku. Pusta talia (treść bez tych cech): bez cechy.
            var result = new List<TraitDefinition>();
            for (int i = 0; i < count; i++)
                result.Add(deck.Count > 0 ? deck[i % deck.Count] : null);
            return result;
        }

        private static void Shuffle<T>(List<T> list, IRandom random)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.NextInt(0, i + 1);
                T temp = list[i];
                list[i] = list[j];
                list[j] = temp;
            }
        }
    }
}