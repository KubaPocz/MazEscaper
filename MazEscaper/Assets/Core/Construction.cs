namespace Core
{
    /// <summary>
    /// Rola: trwająca budowa ulepszenia osady (GDD 4.2): co powstaje i ile kości pracy już w niej jest (z poprzednich dni;
    /// kości z dzisiejszego planu dolicza wieczorem ConstructionSystem). Surowce są zapłacone przy rozpoczęciu.
    /// Tworzy: StartConstructionCommand, SaveMapper.
    /// </summary>
    public class Construction
    {
        public string UpgradeId { get; }
        public int DiceDone { get; set; }

        public Construction(string upgradeId, int diceDone = 0)
        {
            UpgradeId = upgradeId;
            DiceDone = diceDone;
        }
    }
}
