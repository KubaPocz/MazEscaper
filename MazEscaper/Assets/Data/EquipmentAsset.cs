using Core;
using UnityEngine;

namespace Data
{
    /// <summary>
    /// Rola: przedmiot z warsztatu zabierany na wyprawę, do edycji w Inspectorze.
    /// ToDefinition daje EquipmentDefinition dla Core. Używane przez: GameContentAsset.
    /// </summary>
    [CreateAssetMenu(fileName = "Equipment", menuName = "MazEscaper/Equipment")]
    public class EquipmentAsset : ScriptableObject
    {
        [SerializeField] private string id = "";
        [SerializeField] private string displayName = "";
        [Tooltip("Dodatkowy czas misji (Latarka).")]
        [SerializeField] private int extraTime;
        [Tooltip("Dodatkowe kosci w puli ekipy przy kazdym rzucie (Lina).")]
        [SerializeField] private int extraDice;
        [Tooltip("Wiekszy lup z przeszukania: 50 = +50% (Plecak).")]
        [SerializeField] private int lootPercent;

        public string Id => id;

        public EquipmentDefinition ToDefinition()
        {
            return new EquipmentDefinition(id, displayName, extraTime, extraDice, lootPercent);
        }
    }
}
