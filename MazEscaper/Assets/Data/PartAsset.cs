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
        [Tooltip("Krotki opis w oknie Warsztatu.")]
        [SerializeField] private string description = "";
        [Tooltip("Wiecej uzyc przedmiotu (Blacha: 1).")]
        [SerializeField] private int extraUses;
        [Tooltip("Po ostatnim uzyciu wraca jedna z czesci z przepisu (Drut).")]
        [SerializeField] private bool returnsRecipePart;
        [Tooltip("Przedmiot nie zajmuje miejsca w ekipie (Pasek).")]
        [SerializeField] private bool freesCrewSlot;
        [Tooltip("O tyle procent mniej stresu za dzien w labiryncie dla kazdego w ekipie (Plotno: 5).")]
        [SerializeField] private int stressReliefPerDay;
        [Tooltip("Dodatkowy czas misji (Sprezyna: 1).")]
        [SerializeField] private int extraTime;
        [Tooltip("Wszystkie niespodzianki widac od poczatku wyprawy (Szklo).")]
        [SerializeField] private bool revealsSurprises;

        public string Id => id;

        public PartDefinition ToDefinition()
        {
            return new PartDefinition(id, displayName, description, extraUses, returnsRecipePart, freesCrewSlot, stressReliefPerDay, extraTime,
                revealsSurprises);
        }
    }
}
