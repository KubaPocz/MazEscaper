namespace Core
{
    /// <summary>
    /// Rola: miejsce przechowywania zapisu (GDD 10.4). Core zna tylko dane zapisu (SaveData);
    /// format (JSON) i nośnik (plik) to sprawa implementacji w warstwie Unity.
    /// </summary>
    public interface ISaveStore
    {
        bool HasSave { get; }
        void Save(SaveData data);
        SaveData Load();
        void Delete();
    }
}
