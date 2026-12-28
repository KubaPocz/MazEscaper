namespace Core
{
    /// <summary>
    /// Rola: status aktywny u konkretnego mieszkańca.
    /// DaysLeft: ile dni zostało (null = bez upływu czasu). DaysActive: ile końców dnia przetrwał.
    /// RestDays: ile wieczorów z odpoczynkiem już zaliczył (dla statusów zdejmowanych odpoczynkiem).
    /// TargetId: stanowisko, którego dotyczy (Wprawa); null dla pozostałych.
    /// Zmienia go tylko StatusSystem.
    /// </summary>
    public class ResidentStatus
    {
        public StatusDefinition Definition { get; }
        public int? DaysLeft { get; set; }
        public int DaysActive { get; set; }
        public int RestDays { get; set; }
        public string TargetId { get; set; }
        // Opieka przydzielona dziś wieczorem (CareSystem); zużywa ją koniec dnia (StatusSystem.EndOfDay).
        public bool CaredToday { get; set; }
        // Dni bez opieki z rzędu dla statusów wymagających opieki (Ciężko ranny); próg śmierci w configu.
        public int UntreatedDays { get; set; }

        public ResidentStatus(StatusDefinition definition, int? daysLeft, string targetId = null)
        {
            Definition = definition;
            DaysLeft = daysLeft;
            TargetId = targetId;
        }
    }
}
