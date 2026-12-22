using System.Collections.Generic;
using Core;
using UnityEngine;

namespace Data
{
    /// <summary>
    /// Rola: status mieszkańca jako asset (katalog GDD 5.8). Grze daje czystą StatusDefinition.
    /// hasDuration wyłączone = status bez czasu trwania (znika przez warunek, np. Głód po posiłku).
    /// hasDurationRange: czas losowany od durationDays do durationMaxDays (Oparzenie 1-2).
    /// removedByRest: znika po restDaysToRemove wieczorach z odpoczynkiem (Zmęczenie, Wyczerpanie).
    /// Używane przez: GameContentAsset.
    /// </summary>
    [CreateAssetMenu(fileName = "Status", menuName = "MazEscaper/Status")]
    public class StatusAsset : ScriptableObject
    {
        [SerializeField] private string id = "";
        [SerializeField] private string displayName = "";
        [SerializeField] private bool isNegative = true;
        [Tooltip("Krotki opis dla gracza: skad sie bierze i co znaczy (podpowiedz nad ikonka, slownik).")]
        [TextArea(2, 4)]
        [SerializeField] private string description = "";
        [Tooltip("Wyzszy stopien tego stanu (Silne zmeczenie -> Zmeczenie): wspolna ikonka i wpis w slowniku. Puste = stopien 1.")]
        [SerializeField] private StatusAsset family;
        [SerializeField] private int level = 2;
        [Tooltip("O tyle kosci mniej rano (Zmeczenie, Glod: 1).")]
        [SerializeField] private int dicePenalty;
        [Tooltip("O tyle oczek mniej na kazdej kosci (Choroba: 1).")]
        [SerializeField] private int pipPenalty;
        [Tooltip("Przerzuty kosci na dzien (Wypoczety: 1).")]
        [SerializeField] private int rerolls;
        [SerializeField] private bool hasDuration;
        [SerializeField] private int durationDays = 1;
        [SerializeField] private bool hasDurationRange;
        [SerializeField] private int durationMaxDays = 2;
        [SerializeField] private bool removedByRest;
        [SerializeField] private int restDaysToRemove = 1;
        [SerializeField] private bool grantsProtection = true;
        [SerializeField] private List<PositionAsset> blockedPositions = new List<PositionAsset>();
        [SerializeField] private bool blocksAllWork;
        [Tooltip("Dodatkowe oczka na kazdej kosci na stanowisku, ktorego dotyczy status (Wprawa: 1).")]
        [SerializeField] private int pipBonus;
        [Tooltip("Zmiana szansy na statusy negatywne z czynnosci (Wypoczety: -50).")]
        [SerializeField] private int negativeChancePercent;
        [Tooltip("O ile dni skraca status kazdy dzien z odpoczynkiem (Przeziebienie: 1). Wymaga czasu trwania.")]
        [SerializeField] private int restShortensDays;
        [Tooltip("Nie moze isc na wyprawe (Ranny, Ciezko ranny).")]
        [SerializeField] private bool blocksExpedition;
        [Tooltip("O ile dni dodatkowo skraca status kazdy dzien z opieka (Ranny: 1). Wymaga czasu trwania.")]
        [SerializeField] private int careShortensDays;
        [Tooltip("Czas plynie tylko w dni z opieka; dni bez opieki z rzedu zabijaja (Ciezko ranny).")]
        [SerializeField] private bool requiresCare;
        [Tooltip("Zaniedbany status prowadzi do tego (Glod -> Ranny, Ranny bez opieki -> Ciezko ranny). Puste = nic.")]
        [SerializeField] private StatusAsset leadsTo;
        [Tooltip("Po tylu dniach (Glod: dniach trwania, status leczony opieka: dniach bez opieki w osadzie).")]
        [SerializeField] private int leadsAfterDays = 2;
        [Tooltip("Kazdego wieczoru szansa na ten status (Pragnienie -> Choroba). Puste = nic.")]
        [SerializeField] private StatusAsset causes;
        [SerializeField] private int causesChancePercent = 25;
        [Tooltip("Nadanie obniza morale osady o tyle (Strach: 1).")]
        [SerializeField] private int moraleLossOnGrant;
        [Tooltip("Kazdy czlonek wyprawy z tym statusem obniza szanse opcji z rzutem o tyle pp (Zmeczenie: 10).")]
        [SerializeField] private int expeditionChancePenaltyPercent;
        [Tooltip("Nie pracuje na jednym stanowisku ze wskazanym mieszkancem (Konflikt).")]
        [SerializeField] private bool blocksWorkWithTarget;

        public string Id => id;

        public StatusDefinition ToDefinition()
        {
            var blocked = new List<string>();
            foreach (PositionAsset position in blockedPositions)
            {
                if (position != null)
                    blocked.Add(position.Id);
            }
            int? duration = hasDuration ? durationDays : (int?)null;
            int? durationMax = hasDuration && hasDurationRange ? durationMaxDays : (int?)null;
            int? restDays = removedByRest ? restDaysToRemove : (int?)null;
            return new StatusDefinition(id, displayName, isNegative, dicePenalty, duration, grantsProtection, blocked,
                durationMax, restDays, blocksAllWork, pipBonus, negativeChancePercent, restShortensDays,
                blocksExpedition, careShortensDays, requiresCare,
                leadsTo != null ? leadsTo.Id : null, leadsTo != null ? leadsAfterDays : (int?)null,
                causes != null ? causes.Id : null, causes != null ? causesChancePercent : 0,
                moraleLossOnGrant, expeditionChancePenaltyPercent, blocksWorkWithTarget,
                family != null ? family.Id : null, family != null ? level : 1, description,
                pipPenalty, rerolls);
        }
    }
}
