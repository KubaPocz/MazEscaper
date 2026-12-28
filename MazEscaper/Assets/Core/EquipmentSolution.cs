namespace Core
{
    /// <summary>
    /// Rola: czym ekipa rozwiąże zdarzenie: przedmiot i czy robi to jego ulepszenie (Żarówka, Hak), które nie zabiera użycia.
    /// Wybiera: EquipmentRules.Solver.
    /// </summary>
    public class EquipmentSolution
    {
        public EquipmentItem Item { get; }
        public bool ByUpgrade { get; }

        public EquipmentSolution(EquipmentItem item, bool byUpgrade)
        {
            Item = item;
            ByUpgrade = byUpgrade;
        }
    }
}
