namespace Core
{
    /// <summary>
    /// Rola: id statusów, których szukają systemy w kodzie. Statusy wywoływane tylko przez treść
    /// (np. Oparzenie jako ryzyko stanowiska) nie muszą tu być.
    /// Te same id muszą mieć assety statusów (pilnuje tego GameContentAssetTests).
    /// </summary>
    public static class StatusIds
    {
        public const string Hunger = "hunger";
        public const string Thirst = "thirst";
        public const string Fatigue = "fatigue";
        public const string Exhaustion = "exhaustion";
        public const string Rested = "rested";
        public const string Skill = "skill";
        public const string Wounded = "wounded";
        public const string SevereWound = "severe_wound";
        public const string Conflict = "conflict";
        public const string Sickness = "sickness";

        public static readonly string[] UsedByCode = { Hunger, Thirst, Fatigue, Exhaustion, Rested, Skill, Wounded, SevereWound, Conflict, Sickness };
    }
}
