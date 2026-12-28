using System.Collections.Generic;
using Core;
using UnityEngine;

namespace Data
{
    /// <summary>
    /// Rola: przedmiot z warsztatu zabierany na wyprawę (przepis, ulepszenia, działanie), do edycji w Inspectorze.
    /// Które zdarzenia rozwiązuje, mówią opcje w ExpeditionEventAsset. ToDefinition daje EquipmentDefinition dla Core.
    /// Używane przez: GameContentAsset.
    /// </summary>
    [CreateAssetMenu(fileName = "Equipment", menuName = "MazEscaper/Equipment")]
    public class EquipmentAsset : ScriptableObject
    {
        [SerializeField] private string id = "";
        [SerializeField] private string displayName = "";
        [Tooltip("Krotki opis w oknie Warsztatu.")]
        [SerializeField] private string description = "";
        [Tooltip("Przepis: dwie rozne czesci.")]
        [SerializeField] private List<PartAsset> recipe = new List<PartAsset>();
        [Tooltip("Przepis: surowiec i jego ilosc.")]
        [SerializeField] private ResourceType costResource = ResourceType.Wood;
        [SerializeField] private int costAmount;
        [Tooltip("Czesci, ktore mozna dolozyc jako ulepszenie.")]
        [SerializeField] private List<PartAsset> upgrades = new List<PartAsset>();
        [Tooltip("Czym staje sie ta czesc w przedmiocie (Pasek w Latarce to czolowka), w kolejnosci listy wyzej.")]
        [SerializeField] private List<string> upgradeNotes = new List<string>();
        [Tooltip("Dodatkowy czas misji (Latarka).")]
        [SerializeField] private int extraTime;
        [Tooltip("Wiecej zebranych surowcow: 50 = +50% (Plecak).")]
        [SerializeField] private int lootPercent;
        [Tooltip("Po mapowaniu widac lup w sasiednich sektorach (Luneta).")]
        [SerializeField] private bool scoutsNeighbours;
        [Tooltip("Zatrzymuje rane (Ochraniacze).")]
        [SerializeField] private bool stopsWound;
        [Tooltip("Nocleg bez Zmeczenia i dodatkowego stresu (Hamak).")]
        [SerializeField] private bool nightRest;

        public string Id => id;

        public EquipmentDefinition ToDefinition()
        {
            return new EquipmentDefinition(id, displayName, description, Ids(recipe), costResource, costAmount, Ids(upgrades), extraTime, lootPercent,
                scoutsNeighbours, stopsWound, nightRest, upgradeNotes);
        }

        // Puste pole w liscie daje puste id: GameContent zglosi je jako nieznana czesc.
        private static List<string> Ids(List<PartAsset> parts)
        {
            return parts.ConvertAll(part => part != null ? part.Id : "");
        }
    }
}
