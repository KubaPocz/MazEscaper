namespace UI
{
    /// <summary>Rola: gdzie leżą ustawienia gracza. Używane przez: SettingsService.</summary>
    public interface ISettingsStore
    {
        GameSettings Load();
        void Save(GameSettings settings);
    }
}
