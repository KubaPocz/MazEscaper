using System.Collections.Generic;
using Core;
using UnityEngine;

namespace Data
{
    /// <summary>
    /// Rola: status mieszkańca jako asset (katalog GDD 5.8). Grze daje czystą StatusDefinition.
    /// hasDuration wyłączone = status bez czasu trwania (znika przez warunek, np. Głód po posiłku).
    /// Używane przez: GameContentAsset.
    /// </summary>
    [CreateAssetMenu(fileName = "Status", menuName = "MazEscaper/Status")]
    public class StatusAsset : ScriptableObject
    {
        [SerializeField] private string id = "";
        [SerializeField] private string displayName = "";
        [SerializeField] private bool isNegative = true;
        [SerializeField] private int apPenalty;
        [SerializeField] private bool hasDuration;
        [SerializeField] private int durationDays = 1;
        [SerializeField] private bool grantsProtection = true;
        [SerializeField] private List<PositionAsset> blockedPositions = new List<PositionAsset>();

        public StatusDefinition ToDefinition()
        {
            var blocked = new List<string>();
            foreach (PositionAsset position in blockedPositions)
            {
                if (position != null)
                    blocked.Add(position.Id);
            }
            int? duration = hasDuration ? durationDays : (int?)null;
            return new StatusDefinition(id, displayName, isNegative, apPenalty, duration, grantsProtection, blocked);
        }
    }
}
