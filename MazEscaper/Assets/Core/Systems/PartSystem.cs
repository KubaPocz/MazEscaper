using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: części w labiryncie (GDD 4.10): na początku gry losuje rodzaje, które się w niej trafią, i rozkłada konkretne
    /// sztuki po sektorach z częściami. Losuje też komplety startowe do wyboru. Rozdaje je jak karty z potasowanej talii, więc każdy rodzaj trafia się podobnie często.
    /// Zmienia: GameState.PartKinds i StartingKits, Sector.PartIds. Używane przez: GameState, ExpeditionSystem, ExpeditionEventSystem.
    /// </summary>
    public static class PartSystem
    {
        public static void Setup(GameState state, IRandom random)
        {
            state.PartKinds.Clear();
            List<List<string>> sets = PartKindRules.GoodSets(state.Content, state.Config);
            state.PartKinds.AddRange(sets[random.NextInt(0, sets.Count)]);
            if (state.PartKinds.Count == 0)
                return;

            var deck = new List<string>();
            foreach (Sector sector in state.Labyrinth.All)
            {
                if (sector.IsBase || sector.LootResource != ResourceType.Parts)
                    continue;
                var parts = new List<string>();
                while (parts.Count < sector.LootRemaining)
                    parts.Add(Deal(state, deck, random));
                sector.SetParts(parts);
            }
            RollStartingKits(state, random);
        }

        // Komplety na start: przedmioty z części tej gry, w miarę możliwości bez wspólnych części, żeby wybór był różny.
        private static void RollStartingKits(GameState state, IRandom random)
        {
            state.StartingKits.Clear();
            var candidates = new List<EquipmentDefinition>();
            foreach (EquipmentDefinition item in state.Content.Equipment)
            {
                if (state.PartKinds.Contains(item.RecipePartIds[0]) && state.PartKinds.Contains(item.RecipePartIds[1]))
                    candidates.Add(item);
            }
            while (state.StartingKits.Count < state.Config.StartingKitChoices && candidates.Count > 0)
            {
                EquipmentDefinition picked = candidates[random.NextInt(0, candidates.Count)];
                state.StartingKits.Add(picked.Id);
                candidates.Remove(picked);
                List<EquipmentDefinition> different = candidates.FindAll(item => !SharesPart(item, picked));
                if (different.Count > 0)
                    candidates = different;
            }
        }

        private static bool SharesPart(EquipmentDefinition a, EquipmentDefinition b)
        {
            return a.NeedsPart(b.RecipePartIds[0]) || a.NeedsPart(b.RecipePartIds[1]);
        }

        // Losowa część z rodzajów tej gry (rozbrojona pułapka, skrzynia w sektorze z częściami) albo null, gdy treść nie ma części.
        public static string RandomPart(GameState state)
        {
            return state.PartKinds.Count > 0 ? state.PartKinds[state.Random.NextInt(0, state.PartKinds.Count)] : null;
        }

        private static string Deal(GameState state, List<string> deck, IRandom random)
        {
            if (deck.Count == 0)
                deck.AddRange(state.PartKinds);
            int index = random.NextInt(0, deck.Count);
            string part = deck[index];
            deck.RemoveAt(index);
            return part;
        }
    }
}
