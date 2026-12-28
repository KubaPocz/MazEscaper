namespace Core
{
    /// <summary>
    /// Rola: wyjście diagnostyczne (np. seed na starcie). Core nie zna Debug.Log, implementacja jest w UI.
    /// Nie mylić z EventLog (log zdarzeń dla gracza).
    /// </summary>
    public interface ILogSink
    {
        void Log(string message);
    }
}