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
        [Tooltip("Settlement: dziala w osadzie. Labyrinth: w zdarzeniach wyprawy. Osadnik ma po jednej z kazdego rodzaju.")]
        [SerializeField] private TraitKind kind;
        [Tooltip("Dodatkowe oczka na kazdej kosci na stanowisku zywnosci (Rolnik: 1).")]
        [SerializeField] private int foodPipBonus;
        [Tooltip("Dodatkowe oczka na kazdej kosci na stanowisku wody (Wodonosz: 1).")]
        [SerializeField] private int waterPipBonus;
        [SerializeField] private int consumptionPercent;
        [Tooltip("Dodatkowe miejsca na ulepszenia w przedmiocie z Warsztatu (Majsterkowicz: 1).")]
        [SerializeField] private int workshopUpgradeSlots;
        [Tooltip("Dodatkowe oczka na kosci w Opiece i Rozmowie (Opiekun: 1).")]
        [SerializeField] private int carePipBonus;

        public string Id => id;

        public TraitDefinition ToDefinition()
        {
            return new TraitDefinition(id, displayName, kind, foodPipBonus, waterPipBonus, consumptionPercent,
                workshopUpgradeSlots, carePipBonus);
        }
    }
}
