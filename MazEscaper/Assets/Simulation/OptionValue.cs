using Core;

namespace Simulation
{
    /// <summary>
    /// Rola: ocena opcji decyzji w labiryncie dla bota: wartość skutku minus czas, stres i zużyty przedmiot.
    /// Wagi są proste i jawne (ROBOCZE): rana jest dużo gorsza od straty czasu, zawrócenie przekreśla cel misji.
    /// </summary>
    public static class OptionValue
    {
        // Czas w granicach dnia kosztuje mało; przekroczenie go oznacza noc albo drogę po ciemku.
        public const double PerTimeUnit = -0.6;
        public const double OutOfTime = -6;
        public const double Wound = -10;
        public const double WorseWound = -15;
        public const double PerBonusLootPercent = 0.2;
        public const double TurnBack = -8;
        public const double Night = -3;
        // Element ucieczki to cel etapu: wart każdej rozsądnej straty czasu.
        public const double EscapeElement = 50;

        public const double PerStress = -0.12;
        // Osoba, której stres dojdzie do Strachu, wypada z następnych wypraw i wstrzymuje ucieczkę.
        public const double Fear = -4;
        // Każdy zajmuje się jednym zdarzeniem na wyprawę.
        public const double MemberUsed = -0.5;
        public const double ItemUsed = -1.5;
        public const double Clue = 5;
        public const double PerPart = 1;
        public const double PerMedicine = 1;
        public const double PerCommonFind = 0.15;

        // member: kto się tym zajmie (null, gdy opcja nie wymaga osoby); slack: ile czasu zostało do nocy.
        public static double Net(GameState state, ExpeditionOptionDefinition option, Resident member, int slack)
        {
            double value = Of(option.Effect);
            if (option.Effect.TimeCost > 0 && option.Effect.TimeCost > slack)
                value += OutOfTime;
            if (option.EquipmentId != null)
                value += ItemUsed;
            if (member == null)
                return value;
            int stress = ExpeditionEventRules.StressFor(option, member);
            value += MemberUsed + stress * PerStress;
            if (stress > 0 && member.Stress + stress >= state.Config.StressFearMin)
                value += Fear;
            return value;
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
            if (effect.FindResource.HasValue)
                value += effect.FindAmount * PerUnit(effect.FindResource.Value);
            if (effect.GivesClue)
                value += Clue;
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
