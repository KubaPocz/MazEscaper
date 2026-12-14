using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: nazwy pojęć z Core do wyświetlenia graczowi (faza, zasób, efekty cechy, status).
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

        // Status z tym, co gracz musi wiedzieć: ile dni zostało, ile odpoczynku brakuje, którego stanowiska dotyczy.
        public static string StatusLabel(GameState state, ResidentStatus status)
        {
            StatusDefinition definition = status.Definition;
            string label = definition.Name;
            if (status.TargetId != null)
            {
                PositionDefinition position = state.Content.FindPosition(status.TargetId);
                label += ": " + (position != null ? position.Name : status.TargetId);
            }
            if (status.DaysLeft.HasValue)
                label += $" {status.DaysLeft}d";
            else if (definition.RestDaysToRemove.HasValue)
                label += $" odp {status.RestDays}/{definition.RestDaysToRemove}";
            return label;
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
