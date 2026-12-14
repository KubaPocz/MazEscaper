namespace Core
{
    /// <summary>
    /// Rola: status aktywny u konkretnego mieszkańca (definicja + ile dni zostało).
    /// DaysLeft: null = bez upływu czasu (zdejmowany warunkiem albo trwały).
    /// Zmienia go tylko StatusSystem.
    /// </summary>
    public class ResidentStatus
    {
        public StatusDefinition Definition { get; }
        public int? DaysLeft { get; set; }

        public ResidentStatus(StatusDefinition definition, int? daysLeft)
        {
            Definition = definition;
            DaysLeft = daysLeft;
        }
    }
}
