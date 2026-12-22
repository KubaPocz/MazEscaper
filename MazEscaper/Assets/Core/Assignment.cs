namespace Core
{
    // Jedna kość mieszkańca przydzielona do celu (stanowisko, czynność albo odpoczynek).
    public class Assignment
    {
        public int ResidentId { get; }
        public int DieIndex { get; }
        public string TargetId { get; }

        public Assignment(int residentId, int dieIndex, string targetId)
        {
            ResidentId = residentId;
            DieIndex = dieIndex;
            TargetId = targetId;
        }
    }
}
