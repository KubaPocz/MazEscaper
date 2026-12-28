using System.Collections.Generic;
using System.Linq;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: teksty wyprawy w toku: panel obok labiryntu (droga, nocleg), tabliczka obozu i łup po powrocie.
    /// Zmienia: nic (czyste funkcje na stanie gry). Używane przez: ExpeditionRoadView, ExpeditionPinsView.
    /// </summary>
    public static class UiExpeditionRoad
    {
        private const string Gap = "   ";

        public static bool IsCamping(GameState state, Expedition expedition)
        {
            return state.Phase == Phase.Evening && expedition.IsAwayOn(state.CurrentDay) && !expedition.IsFinished;
        }

        public static string Title(GameState state, Expedition expedition)
        {
            if (IsCamping(state, expedition))
                return "Nocleg w " + CampPlace(state, expedition);
            return $"{(expedition.Mission == MissionType.Escape ? "Ucieczka" : "Wyprawa")} do {state.Labyrinth.LabelOf(expedition.Target)}";
        }

        public static string Camp(GameState state, Expedition expedition)
        {
            return "Nocują w " + CampPlace(state, expedition);
        }

        // "1 z 4 zdarzen"; puste, gdy na drodze nic nie czeka albo ekipa jeszcze nie wyszła.
        public static string Events(Expedition expedition)
        {
            (int done, int waiting, int ahead) = UiExpeditionText.EventCounts(expedition);
            int total = done + waiting + ahead;
            return total > 0 ? $"{done} z {total} zdarzeń" : "";
        }

        // Liczby pod tytułem: przed wyjściem, w drodze albo na noclegu.
        public static List<(string caption, string value)> Rows(GameState state, Expedition expedition)
        {
            var rows = new List<(string, string)>();
            string supplies = $"{UiText.ResourceIcon(ResourceType.Food)} <b>{expedition.FoodLeft}</b>{Gap}{UiText.ResourceIcon(ResourceType.Water)} <b>{expedition.WaterLeft}</b>";
            if (expedition.DepartureDay > state.CurrentDay)
            {
                rows.Add(("Wyrusza", "<b>jutro rano</b>"));
                rows.Add(("Zapasy", supplies));
                return rows;
            }
            if (IsCamping(state, expedition))
            {
                rows.Add(("Wrócą", $"<b>{Return(state, expedition)}</b>"));
                rows.Add(("Zostało", supplies));
                return rows;
            }
            (int spent, int budget) = UiExpeditionText.MissionTime(state, expedition);
            string time = $"<b>{spent} z {budget}</b>";
            rows.Add(("Czas misji", spent > budget ? UiText.Colored(UiColors.DangerHex, time) : time));
            List<string> foreseen = UiExpeditionText.Foreseen(expedition);
            if (foreseen.Count > 0)
                rows.Add(("Przed ekipą", string.Join(", ", foreseen)));
            string finds = Finds(expedition);
            if (finds.Length > 0)
                rows.Add(("Zebrane", finds));
            return rows;
        }

        // Skutek ostatniej decyzji: zostaje na panelu, gdy ekipa idzie dalej.
        public static string LastOutcome(Expedition expedition)
        {
            ExpeditionEventInstance last = expedition.Events.LastOrDefault(instance => instance.IsResolved);
            if (last == null)
                return "";
            return last.WoundedId.HasValue ? UiText.Colored(UiColors.DangerHex, last.Outcome) : last.Outcome;
        }

        /// <summary>Zmiana stresu z tego wieczoru ("10% > 20%"); bez zmiany sama wartość.</summary>
        public static string NightStress(GameState state, Resident resident)
        {
            List<StressChange> changes = state.RecentStressChanges.FindAll(change => change.ResidentId == resident.Id);
            return changes.Count > 0 && changes[0].Before != resident.Stress ? $"{changes[0].Before}% > {resident.Stress}%" : $"{resident.Stress}%";
        }

        // Co ekipa już ma przy sobie; do osady trafi, gdy wróci.
        public static string Finds(Expedition expedition)
        {
            var parts = new List<string>();
            foreach (KeyValuePair<ResourceType, int> find in expedition.Finds)
                parts.Add(Amount(find.Key, find.Value));
            if (expedition.PartFinds.Count > 0)
                parts.Add(Amount(ResourceType.Parts, expedition.PartFinds.Count));
            if (expedition.SchematicFinds.Count > 0)
                parts.Add(Good($"schemat +{expedition.SchematicFinds.Count}"));
            if (expedition.BonusLootPercent > 0)
                parts.Add(Good($"łup +{expedition.BonusLootPercent}%"));
            if (expedition.CarriesElement)
                parts.Add(Good("element ucieczki"));
            return string.Join(Gap, parts);
        }

        // Tabliczka nad ekipą, która wróciła: co przyniosła i czy strefa jest już na mapie.
        public static string Loot(GameState state, Expedition expedition)
        {
            ExpeditionResult result = expedition.Result;
            var stored = new Dictionary<ResourceType, int>(expedition.Finds);
            // Części z wyprawy liczy lista PartIds, a nie zebrany surowiec.
            if (result.LootStored > 0 && result.LootResource != ResourceType.Parts)
                stored[result.LootResource] = result.LootStored + (stored.TryGetValue(result.LootResource, out int found) ? found : 0);
            if (result.PartIds.Count > 0)
                stored[ResourceType.Parts] = result.PartIds.Count;
            var parts = stored.Where(entry => entry.Value > 0).Select(entry => Amount(entry.Key, entry.Value)).ToList();
            if (result.Schematics.Count > 0)
                parts.Add(Good($"schemat +{result.Schematics.Count}"));
            if (result.FoundEscapeElement)
                parts.Add(Good("element ucieczki"));
            if (result.Mapped)
                parts.Add($"{state.Labyrinth.LabelOf(expedition.Target)} na mapie");
            if (parts.Count == 0)
                parts.Add(result.TurnedBack ? "Zawrócili z drogi" : "Wrócili z niczym");
            return string.Join(Gap, parts);
        }

        private static string CampPlace(GameState state, Expedition expedition)
        {
            return expedition.TurnedBack ? "labiryncie" : state.Labyrinth.LabelOf(expedition.Target);
        }

        private static string Return(GameState state, Expedition expedition)
        {
            return expedition.ReturnDay == state.CurrentDay + 1 ? "jutro wieczorem" : $"dnia {expedition.ReturnDay} wieczorem";
        }

        private static string Amount(ResourceType type, int amount)
        {
            // Drewno i kamień nie mają ikonki w tekście, więc mówi o nich słowo.
            string icon = UiText.ResourceIcon(type);
            return icon.Length > 0 ? $"{icon} {Good("+" + amount)}" : Good("+" + UiText.Amount(amount, type));
        }

        private static string Good(string text)
        {
            return UiText.Colored(UiColors.PositiveStatusHex, $"<b>{text}</b>");
        }
    }
}
