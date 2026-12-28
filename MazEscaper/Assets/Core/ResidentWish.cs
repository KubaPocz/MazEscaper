namespace Core
{
    /// <summary>
    /// Rola: pragnienie konkretnej osoby: treść, wylosowany punkt orientacyjny (tylko SeeLandmark) i postęp.
    /// Zmienia tylko WishSystem.
    /// </summary>
    public class ResidentWish
    {
        public WishDefinition Definition { get; }
        public Landmark Landmark { get; }
        public int Progress { get; internal set; }

        public bool IsFulfilled
        {
            get { return Progress >= Definition.Count; }
        }

        public ResidentWish(WishDefinition definition, Landmark landmark = Landmark.None, int progress = 0)
        {
            Definition = definition;
            Landmark = landmark;
            Progress = progress;
        }
    }
}
