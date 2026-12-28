using System;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: narzędzie, które postać trzyma w prawej dłoni w danej pozie. Położenie w dłoni ma zapisane prefab.
    /// Ustawiane w Inspectorze. Używane przez: SettlersView, SettlerFigure.
    /// </summary>
    [Serializable]
    public struct SettlerTool
    {
        public SettlerPose Pose;
        public GameObject Prefab;
    }
}
