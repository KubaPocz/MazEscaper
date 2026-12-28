using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: które rodzaje części mogą trafić się razem w jednej grze (GDD 4.10): zestaw jest dobry, gdy przedmioty,
    /// które da się z niego zrobić, pomagają na co najmniej MinHazardsAnswered zagrożeń.
    /// Zmienia: nic. Używane przez: PartSystem, testy.
    /// </summary>
    public static class PartKindRules
    {
        // Zestawy po PartKindsPerGame rodzajów; gdy żaden nie spełnia wymagania (treść testowa), wszystkie.
        public static List<List<string>> GoodSets(GameContent content, GameConfig config)
        {
            var all = new List<List<string>>();
            Combine(content.Parts, System.Math.Min(config.PartKindsPerGame, content.Parts.Count), 0, new List<string>(), all);
            List<List<string>> good = all.FindAll(set => HazardsAnswered(content, set) >= config.MinHazardsAnswered);
            return good.Count > 0 ? good : all;
        }

        public static int HazardsAnswered(GameContent content, ICollection<string> partIds)
        {
            int answered = 0;
            foreach (ExpeditionEventDefinition definition in content.ExpeditionEvents)
            {
                if (HazardRules.IsHazard(definition) && IsAnswered(content, definition, partIds))
                    answered++;
            }
            return answered;
        }

        private static bool IsAnswered(GameContent content, ExpeditionEventDefinition hazard, ICollection<string> partIds)
        {
            foreach (ExpeditionOptionDefinition option in hazard.Options)
            {
                foreach (string equipmentId in option.EquipmentIds)
                {
                    EquipmentDefinition item = content.FindEquipment(equipmentId);
                    if (partIds.Contains(item.RecipePartIds[0]) && partIds.Contains(item.RecipePartIds[1]))
                        return true;
                }
            }
            return false;
        }

        private static void Combine(IReadOnlyList<PartDefinition> parts, int size, int from, List<string> current, List<List<string>> result)
        {
            if (current.Count == size)
            {
                result.Add(new List<string>(current));
                return;
            }
            for (int i = from; i < parts.Count; i++)
            {
                current.Add(parts[i].Id);
                Combine(parts, size, i + 1, current, result);
                current.RemoveAt(current.Count - 1);
            }
        }
    }
}
