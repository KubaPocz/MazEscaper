using Core;

namespace UI
{
    /// <summary>
    /// Rola: nazwy pojęć z Core do wyświetlenia graczowi (faza, zasób).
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
