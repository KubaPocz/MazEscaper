using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: przedmiot z warsztatu zabierany na wyprawę (GDD 3.4, 4.10): przepis i działanie.
    /// Przepis: dwie różne części (RecipePartIds) i surowiec; UpgradePartIds: części, które można dołożyć jako ulepszenie.
    /// Działanie przez całą wyprawę (traci użycie na każdej): ExtraTime (Latarka), LootPercent (Plecak), ScoutsNeighbours (Luneta).
    /// Działanie samoczynne (traci użycie, gdy zadziała): StopsWound (Ochraniacze), NightRest (Hamak).
    /// Które zdarzenia rozwiązuje, mówią opcje zdarzeń (ExpeditionOptionDefinition.EquipmentIds).
    /// Tylko dane. Używają: EquipmentItem (gotowa sztuka), EquipmentRules, WorkshopRules, widoki.
    /// </summary>
    public class EquipmentDefinition
    {
        public const int RecipeParts = 2;

        public string Id { get; }
        public string Name { get; }
        // Krotko, do czego sluzy; dokladne dzialanie opisuje UI z pol ponizej i z opcji zdarzen.
        public string Description { get; }
        public IReadOnlyList<string> RecipePartIds { get; }
        public ResourceType CostResource { get; }
        public int CostAmount { get; }
        public IReadOnlyList<string> UpgradePartIds { get; }
        // Czym staje sie czesc w tym przedmiocie, np. Pasek w Latarce to "czolowka". Ta sama kolejnosc co UpgradePartIds.
        public IReadOnlyList<string> UpgradeNotes { get; }
        public int ExtraTime { get; }
        public int LootPercent { get; }
        public bool ScoutsNeighbours { get; }
        public bool StopsWound { get; }
        public bool NightRest { get; }

        // Działa przez całą drogę, więc zużywa się na każdej wyprawie, a nie dopiero przy zdarzeniu.
        public bool WorksWholeExpedition
        {
            get { return ExtraTime > 0 || LootPercent > 0 || ScoutsNeighbours; }
        }

        public EquipmentDefinition(string id, string name, string description, IReadOnlyList<string> recipePartIds, ResourceType costResource, int costAmount,
            IReadOnlyList<string> upgradePartIds = null, int extraTime = 0, int lootPercent = 0, bool scoutsNeighbours = false,
            bool stopsWound = false, bool nightRest = false, IReadOnlyList<string> upgradeNotes = null)
        {
            if (extraTime < 0 || lootPercent < 0 || costAmount < 0)
                throw new ArgumentException($"Wyposazenie '{id}': premia i koszt nie moga byc ujemne.");
            if (recipePartIds == null || recipePartIds.Count != RecipeParts || recipePartIds[0] == recipePartIds[1])
                throw new ArgumentException($"Wyposazenie '{id}': przepis to dwie rozne czesci.");
            UpgradeNotes = new List<string>(upgradeNotes ?? new string[0]);
            Id = id;
            Name = name;
            Description = description;
            RecipePartIds = new List<string>(recipePartIds);
            CostResource = costResource;
            CostAmount = costAmount;
            UpgradePartIds = new List<string>(upgradePartIds ?? new string[0]);
            ExtraTime = extraTime;
            LootPercent = lootPercent;
            ScoutsNeighbours = scoutsNeighbours;
            StopsWound = stopsWound;
            NightRest = nightRest;
        }

        public bool NeedsPart(string partId)
        {
            return RecipePartIds[0] == partId || RecipePartIds[1] == partId;
        }

        // Puste, gdy treść nie opisuje tego ulepszenia.
        public string UpgradeNote(string partId)
        {
            for (int i = 0; i < UpgradePartIds.Count && i < UpgradeNotes.Count; i++)
            {
                if (UpgradePartIds[i] == partId)
                    return UpgradeNotes[i];
            }
            return "";
        }

        public bool AcceptsUpgrade(string partId)
        {
            foreach (string id in UpgradePartIds)
            {
                if (id == partId)
                    return true;
            }
            return false;
        }
    }
}
