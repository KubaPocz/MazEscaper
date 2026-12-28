using System;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: model ulepszenia osady: co pojawia się po zbudowaniu i co wtedy znika (np. płytka studnia).
    /// Ustawiane w Inspectorze. Używane przez: SettlementUpgradesModelsView.
    /// </summary>
    [Serializable]
    public struct UpgradeModel
    {
        public string UpgradeId;
        public GameObject Built;
        // Puste, gdy ulepszenie niczego nie zastępuje.
        public GameObject Replaced;
    }
}
