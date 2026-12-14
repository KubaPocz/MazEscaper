using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: nazwy pojęć z Core do wyświetlenia graczowi (faza, zasób, efekty cechy).
    /// Bez polskich znaków, dopóki czcionka TMP nie ma ogonków.
    /// Zmienia: nic (zamienia wartość enuma na tekst).
    /// Używane przez: widoki.
    /// </summary>
    public static class UiText
    {
        public static string PhaseName(Phase phase)
        {
            switch (phase)
            {
                case Phase.Morning: return "Poranek";
                case Phase.Day: return "Dzien";
                case Phase.Evening: return "Wieczor";
                default: return phase.ToString();
            }
        }

        // Efekty cechy w skrócie, np. "+25% zywnosci" albo "-25% zuzycia". Cecha bez efektu daje "".
        public static string TraitEffects(TraitDefinition trait)
        {
            if (trait == null)
                return "";

            var parts = new List<string>();
            if (trait.FoodProductionPercent != 0)
                parts.Add($"{Percent(trait.FoodProductionPercent)} zywnosci");
            if (trait.WaterProductionPercent != 0)
                parts.Add($"{Percent(trait.WaterProductionPercent)} wody");
            if (trait.ConsumptionPercent != 0)
                parts.Add($"{Percent(trait.ConsumptionPercent)} zuzycia");
            return string.Join(", ", parts);
        }

        private static string Percent(int value)
        {
            return value.ToString("+0;-0;0") + "%";
        }

        public static string ResourceName(ResourceType type)
        {
            switch (type)
            {
                case ResourceType.Food: return "Zywnosc";
                case ResourceType.Water: return "Woda";
                case ResourceType.Wood: return "Drewno";
                case ResourceType.Stone: return "Kamien";
                case ResourceType.Parts: return "Czesci";
                case ResourceType.Medicine: return "Leki";
                default: return type.ToString();
            }
        }
    }
}
