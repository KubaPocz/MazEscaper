namespace Core
{
    /// <summary>
    /// Rola: nazwy surowców w dopełniaczu do wpisów dziennika ("zużyto 4 drewna").
    /// </summary>
    public static class ResourceWords
    {
        public static string Genitive(ResourceType resource)
        {
            switch (resource)
            {
                case ResourceType.Food: return "żywności";
                case ResourceType.Water: return "wody";
                case ResourceType.Wood: return "drewna";
                case ResourceType.Stone: return "kamienia";
                case ResourceType.Parts: return "części";
                case ResourceType.Medicine: return "leków";
                default: return resource.ToString();
            }
        }

        // "miejsce na wode"
        public static string Accusative(ResourceType resource)
        {
            switch (resource)
            {
                case ResourceType.Food: return "żywność";
                case ResourceType.Water: return "wodę";
                case ResourceType.Wood: return "drewno";
                case ResourceType.Stone: return "kamień";
                case ResourceType.Parts: return "części";
                case ResourceType.Medicine: return "leki";
                default: return resource.ToString();
            }
        }

        // "sektor z drewnem"
        public static string Instrumental(ResourceType resource)
        {
            switch (resource)
            {
                case ResourceType.Food: return "żywnością";
                case ResourceType.Water: return "woda";
                case ResourceType.Wood: return "drewnem";
                case ResourceType.Stone: return "kamieniem";
                case ResourceType.Parts: return "częściami";
                case ResourceType.Medicine: return "lekami";
                default: return resource.ToString();
            }
        }
    }
}
