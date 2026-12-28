using System;
using UnityEngine;

namespace World
{
    /// <summary>
    /// Rola: punkt w osadzie, na którym staje jedna postać: przy czym (te same id co kości), w jakiej pozie i w którą stronę
    /// patrzy (oś Z). Ustawiane w scenie. Używane przez: SettlersView, SettlerFigure.
    /// </summary>
    public class SettlerSpot : MonoBehaviour
    {
        [SerializeField] private string[] placeIds;
        [SerializeField] private SettlerPose pose;
        [Tooltip("Kto tu dojdzie, znika z osady (brama).")]
        [SerializeField] private bool leavesSettlement;

        public SettlerPose Pose => pose;
        public bool LeavesSettlement => leavesSettlement;

        public bool Serves(string placeId)
        {
            return Array.IndexOf(placeIds, placeId) >= 0;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, 0.3f);
            Gizmos.DrawRay(transform.position + Vector3.up, transform.forward);
        }
    }
}
