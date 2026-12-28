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
        [Tooltip("Ile kości dziennie na całą osadę.")]
        [SerializeField] private int diceLimitPerDay = 1;
        [SerializeField] private ResourceType costResource = ResourceType.Wood;
        [SerializeField] private int costPerDie;
        [Tooltip("Czynność dostępna tylko w dniu tego wydarzenia. Puste = zawsze.")]
        [SerializeField] private SettlementEventAsset availableDuringEvent;
        [Tooltip("Care: opieka nad rannymi (dostępna, gdy są ranni; limit = ranni x koszt opieki). Workshop: Warsztat (kość i cały dzień jednej osoby dają przedmiot wybrany w oknie Warsztatu). Talk: rozmowa z najbardziej zestresowaną osobą. Build: budowa ulepszenia osady (dostępna, gdy coś się buduje; limit = ile kości brakuje).")]
        [SerializeField] private ActionKind kind = ActionKind.EventResponse;
        [Tooltip("Najmniejsza wartość kości (Opieka: 4; 1 = dowolna kość).")]
        [SerializeField] private int minDieValue = 1;
        [Tooltip("O tyle procent spada wieczorem stres, gdy leży tu kość: każdego w osadzie (Ognisko) albo rozmówcy (Rozmowa).")]
        [SerializeField] private int stressRelief;

        public string Id => id;

        public ActionDefinition ToDefinition()
        {
            return new ActionDefinition(id, displayName, diceLimitPerDay, costResource, costPerDie,
                availableDuringEvent != null ? availableDuringEvent.Id : null, kind, minDieValue, stressRelief);
        }
    }
}
