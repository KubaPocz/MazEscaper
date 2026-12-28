using Core;
using UnityEngine;

namespace Data
{
    /// <summary>
    /// Rola: rodzaj części z labiryntu i jego działanie jako ulepszenie, do edycji w Inspectorze.
    /// ToDefinition daje PartDefinition dla Core. Używane przez: GameContentAsset, EquipmentAsset, ExpeditionEventAsset.
    /// </summary>
    [CreateAssetMenu(fileName = "Part", menuName = "MazEscaper/Part")]
    public class PartAsset : ScriptableObject
    {
        [SerializeField] private string id = "";
        [SerializeField] private string displayName = "";
        [Tooltip("Krótki opis w oknie Warsztatu.")]
        [SerializeField] private string description = "";
        [Tooltip("Więcej użyć przedmiotu (Blacha: 1).")]
        [SerializeField] private int extraUses;
        [Tooltip("Po ostatnim użyciu wraca jedna z części z przepisu (Drut).")]
        [SerializeField] private bool returnsRecipePart;
        [Tooltip("Przedmiot nie zajmuje miejsca w ekipie (Pasek).")]
        [SerializeField] private bool freesCrewSlot;
        [Tooltip("O tyle procent mniej stresu za dzień w labiryncie dla każdego w ekipie (Płótno: 5).")]
        [SerializeField] private int stressReliefPerDay;
        [Tooltip("Dodatkowy czas misji (Sprężyna: 1).")]
        [SerializeField] private int extraTime;
        [Tooltip("Wszystkie niespodzianki widać od początku wyprawy (Szkło).")]
        [SerializeField] private bool revealsSurprises;

        public string Id => id;

        public PartDefinition ToDefinition()
        {
            return new PartDefinition(id, displayName, description, extraUses, returnsRecipePart, freesCrewSlot, stressReliefPerDay, extraTime,
                revealsSurprises);
        }
    }
}
