using Core;
using UnityEngine;

namespace Data
{
    /// <summary>
    /// Rola: czynność pomocnicza w osadzie (np. Ognisko) do edycji w Inspectorze.
    /// ToDefinition daje ActionDefinition dla Core.
    /// </summary>
    [CreateAssetMenu(fileName = "Action", menuName = "MazEscaper/Action")]
    public class ActionAsset : ScriptableObject
    {
        [SerializeField] private string id = "";
        [SerializeField] private string displayName = "";
        [Tooltip("Ile kosci dziennie na cala osade.")]
        [SerializeField] private int diceLimitPerDay = 1;
        [SerializeField] private ResourceType costResource = ResourceType.Wood;
        [SerializeField] private int costPerDie;
        [Tooltip("Czynnosc dostepna tylko w dniu tego wydarzenia. Puste = zawsze.")]
        [SerializeField] private SettlementEventAsset availableDuringEvent;
        [Tooltip("Care: opieka nad rannymi (dostepna, gdy sa ranni; limit = ranni x koszt opieki). Workshop: Warsztat (kosc i caly dzien jednej osoby daja przedmiot wybrany w oknie Warsztatu). Talk: rozmowa z najbardziej zestresowana osoba. Build: budowa ulepszenia osady (dostepna, gdy cos sie buduje; limit = ile kosci brakuje).")]
        [SerializeField] private ActionKind kind = ActionKind.EventResponse;
        [Tooltip("Najmniejsza wartosc kosci (Opieka: 4; 1 = dowolna kosc).")]
        [SerializeField] private int minDieValue = 1;
        [Tooltip("O tyle procent spada wieczorem stres, gdy lezy tu kosc: kazdego w osadzie (Ognisko) albo rozmowcy (Rozmowa).")]
        [SerializeField] private int stressRelief;

        public string Id => id;

        public ActionDefinition ToDefinition()
        {
            return new ActionDefinition(id, displayName, diceLimitPerDay, costResource, costPerDie,
                availableDuringEvent != null ? availableDuringEvent.Id : null, kind, minDieValue, stressRelief);
        }
    }
}
