namespace Core
{
    public enum StatusChangeKind
    {
        Granted,
        Ended,
        Escalated
    }

    /// <summary>
    /// Rola: jedna zmiana statusu mieszkańca (do raportu wieczornego).
    /// Escalated: PreviousStatus przeszedł w Status (Zmęczenie -> Wyczerpanie).
    /// Tylko dane. Tworzy: StatusSystem.
    /// </summary>
    public class StatusChange
    {
        public int ResidentId { get; }
        public StatusChangeKind Kind { get; }
        public StatusDefinition Status { get; }
        public StatusDefinition PreviousStatus { get; }
        public int? DaysLeft { get; }

        public StatusChange(int residentId, StatusChangeKind kind, StatusDefinition status,
            int? daysLeft = null, StatusDefinition previousStatus = null)
        {
            ResidentId = residentId;
            Kind = kind;
            Status = status;
            DaysLeft = daysLeft;
            PreviousStatus = previousStatus;
        }
    }
}
