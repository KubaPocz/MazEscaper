namespace UI
{
    /// <summary>
    /// Rola: miejsce jednego zdarzenia na drodze wyprawy. Part: 0 to brama osady, 1 cel, 2 znowu brama (powrót).
    /// Używane przez: ExpeditionStops, ExpeditionPinsView.
    /// </summary>
    public readonly struct ExpeditionStop
    {
        public float Part { get; }
        public ExpeditionStopState State { get; }

        public ExpeditionStop(float part, ExpeditionStopState state)
        {
            Part = part;
            State = state;
        }
    }

    /// <summary>Rola: czy zdarzenie jest za ekipą, czeka na decyzję, czy dopiero przed nią.</summary>
    public enum ExpeditionStopState
    {
        Done,
        Waiting,
        Ahead
    }
}
