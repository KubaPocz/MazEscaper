using System;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: gdzie w osadzie powstaje dane ulepszenie. Ustawiane w Inspectorze. Używane przez: ConstructionPlotView.
    /// </summary>
    [Serializable]
    public struct ConstructionSite
    {
        public string UpgradeId;
        public Transform Point;
    }
}
