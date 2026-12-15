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
    }
}
