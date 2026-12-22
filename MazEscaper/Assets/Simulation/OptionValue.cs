using Core;

namespace Simulation
{
    /// <summary>
    /// Rola: ocena opcji decyzji w labiryncie dla bota: wartość skutku i wydanych kości.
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

        // Oczko wydane, gdy przed ekipą są jeszcze zdarzenia (na końcu dnia kości i tak przepadają).
        public const double PerPipKept = -0.15;
        public const double Stress = -4;
        public const double PerPart = 1;
        public const double PerMedicine = 1;
        public const double PerCommonFind = 0.15;

        // Skutek jest pewny (Etap 4), a koszt kości liczy się, dopóki mogą się jeszcze przydać.
        public static double Net(ExpeditionOptionDefinition option, int pipsSpent, bool moreAhead)
        {
            return Of(option.Effect) + (moreAhead ? pipsSpent * PerPipKept : 0);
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
            if (effect.FrightensMember)
                value += Stress;
            if (effect.FindResource.HasValue)
                value += effect.FindAmount * PerUnit(effect.FindResource.Value);
            if (effect.TakesElement)
                value += EscapeElement;
            return value;
        }

        private static double PerUnit(ResourceType resource)
        {
            switch (resource)
            {
                case ResourceType.Parts: return PerPart;
                case ResourceType.Medicine: return PerMedicine;
                default: return PerCommonFind;
            }
        }
    }
}
