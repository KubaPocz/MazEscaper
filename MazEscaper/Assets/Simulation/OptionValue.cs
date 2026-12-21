using Core;

namespace Simulation
{
    /// <summary>
    /// Rola: ocena opcji decyzji w labiryncie dla bota: wartość oczekiwana skutku udanego i nieudanego.
    /// Wagi są proste i jawne (ROBOCZE): rana jest dużo gorsza od straty czasu, zawrócenie przekreśla cel misji.
    /// </summary>
    public static class OptionValue
    {
        public const double PerTimeUnit = -1;
        public const double Wound = -10;
        public const double WorseWound = -15;
        public const double PerBonusLootPercent = 0.2;
        public const double TurnBack = -8;
        public const double Night = -3;
        // Element ucieczki to cel etapu: wart każdej rozsądnej straty czasu.
        public const double EscapeElement = 50;

        public static double Expected(GameState state, Expedition expedition, ExpeditionOptionDefinition option)
        {
            float? chance = ExpeditionEventRules.SuccessChance(state, expedition, option);
            if (!chance.HasValue)
                return Of(option.Success);
            return chance.Value * Of(option.Success) + (1 - chance.Value) * Of(option.Failure);
        }

        public static double Of(ExpeditionEffect effect)
        {
            double value = effect.TimeCost * PerTimeUnit + effect.BonusLootPercent * PerBonusLootPercent;
            if (effect.WoundsMember)
                value += Wound;
            if (effect.WorsensWound)
                value += WorseWound;
            if (effect.TurnBack)
                value += TurnBack;
            if (effect.StaysNight)
                value += Night;
            if (effect.TakesElement)
                value += EscapeElement;
            return value;
        }
    }
}
