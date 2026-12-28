namespace Core
{
    /// <summary>Rola: co spełnia pragnienie osadnika (GDD 5.10).</summary>
    public enum WishKind
    {
        // Dojść z ekipą do wylosowanego punktu orientacyjnego.
        SeeLandmark,
        // Dojść z ekipą do trzeciego kręgu.
        ReachEdge,
        // Wrócić z wyprawy z noclegiem bez rany.
        SafeNight,
        // Zjeść obfitą porcję.
        Feast,
        // Wytworzyć przedmiot w Warsztacie.
        MakeItem,
        // Położyć kość na Budowie w dniu, w którym ulepszenie jest gotowe.
        FinishBuilding,
        DayOff,
        // Poprowadzić Rozmowę.
        LeadTalk
    }
}
