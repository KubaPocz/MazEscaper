using Core;
using UnityEngine;

namespace Data
{
    /// <summary>
    /// Rola: cecha pasywna jako asset (edycja w Inspectorze). Grze daje czystą TraitDefinition.
    /// Procenty: 25 = +25%, -25 = -25%. Efekty, których jeszcze nie ma w grze, zostają zerem.
    /// Używane przez: GameContentAsset.
    /// </summary>
    [CreateAssetMenu(fileName = "Trait", menuName = "MazEscaper/Trait")]
    public class TraitAsset : ScriptableObject
    {
        [SerializeField] private string id = "";
        [SerializeField] private string displayName = "";
        [SerializeField] private TraitDomain domain;
        [Tooltip("Dodatkowe oczka na kazdej kosci na stanowisku zywnosci (Rolnik: 1).")]
        [SerializeField] private int foodPipBonus;
        [Tooltip("Dodatkowe oczka na kazdej kosci na stanowisku wody (Wodonosz: 1).")]
        [SerializeField] private int waterPipBonus;
        [SerializeField] private int consumptionPercent;
        [Tooltip("Dodatkowe oczka na kosci w warsztacie (Majsterkowicz: 1).")]
        [SerializeField] private int workshopPipBonus;

        public string Id => id;

        public TraitDefinition ToDefinition()
        {
            return new TraitDefinition(id, displayName, domain, foodPipBonus, waterPipBonus, consumptionPercent,
                workshopPipBonus);
        }
    }
}
