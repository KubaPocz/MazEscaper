namespace Core
{
    /// <summary>
    /// Rola: nazwy surowców w dopełniaczu do wpisów dziennika ("zuzyto 4 drewna"). Bez polskich znaków (czcionka UI).
    /// </summary>
    public static class ResourceWords
    {
        public static string Genitive(ResourceType resource)
        {
            switch (resource)
            {
                case ResourceType.Food: return "zywnosci";
                case ResourceType.Water: return "wody";
                case ResourceType.Wood: return "drewna";
                case ResourceType.Stone: return "kamienia";
                case ResourceType.Parts: return "czesci";
                case ResourceType.Medicine: return "lekow";
                default: return resource.ToString();
            }
        }

        // "miejsce na wode"
        public static string Accusative(ResourceType resource)
        {
            switch (resource)
            {
                case ResourceType.Food: return "zywnosc";
                case ResourceType.Water: return "wode";
                case ResourceType.Wood: return "drewno";
                case ResourceType.Stone: return "kamien";
                case ResourceType.Parts: return "czesci";
                case ResourceType.Medicine: return "leki";
                default: return resource.ToString();
            }
        }

        // "sektor z drewnem"
        public static string Instrumental(ResourceType resource)
        {
            switch (resource)
            {
                case ResourceType.Food: return "zywnoscia";
                case ResourceType.Water: return "woda";
                case ResourceType.Wood: return "drewnem";
                case ResourceType.Stone: return "kamieniem";
                case ResourceType.Parts: return "czesciami";
                case ResourceType.Medicine: return "lekami";
                default: return resource.ToString();
            }
        }
    }
}
