using System.Collections.Generic;
using System.Linq;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: teksty panelu planowania wyprawy (GDD 3, 10.1): nagłówek strefy, wiersze z liczbami, ocena planu
    /// jednym, dwoma zdaniami i napis na przycisku. Kolory: czerwony tylko dla rany i noclegu bez ostrzeżenia,
    /// żółty dla tego, czego brakuje, zielony dla osoby albo przedmiotu, które mają odpowiedź.
    /// Zmienia: nic (czyste funkcje na stanie gry). Używane przez: ExpeditionPanelView, UiZoneCard.
    /// </summary>
    public static class UiExpeditionPlanText
    {
        // Mniejszy zapas czasu może zniknąć po jednym zdarzeniu (obejścia kosztują 2-4).
        private const int ThinMargin = 3;

        public const string Route = "Droga";
        public const string Time = "Czas misji";
        public const string Supplies = "Zapasy";

        public static string Title(GameState state, Sector sector)
        {
            string location = UiExpeditionText.LocationName(state, sector);
            return location != null ? $"{location} {sector.Label}" : $"Strefa {sector.Label}";
        }

        // "Nieznana, moze byc tu Komora", "Nieznana, na pewno jest tu Wyjscie", "Zmapowana, Posag", "Przeszukana".
        public static string Subtitle(GameState state, Sector sector)
        {
            string text = UiExpeditionText.StateName(sector.State);
            text = UiText.Capitalized(text);
            if (sector.IsLarge)
                text += ", duza";
            if (sector.IsKnown && sector.Landmark != Landmark.None)
                text += $", {ClueWords.Name(sector.Landmark)}";
            List<SectorLocation> possible = UiClueText.PossibleGoals(state, sector);
            if (possible.Count == 1 && ClueRules.Candidates(state, possible[0]).Count == 1)
                return UiText.Colored(UiColors.ClueHex, $"{text}, na pewno jest tu {ClueWords.Goal(possible[0])}");
            return possible.Count > 0
                ? UiText.Colored(UiColors.ClueHex, $"{text}, moze byc tu {string.Join(" albo ", possible.ConvertAll(ClueWords.Goal))}")
                : text;
        }

        // Co wiadomo o planie, od najważniejszego: droga, czas, zagrożenia z odpowiedzią, łup, kości, zapasy.
        public static List<(string caption, string value)> Rows(GameState state, ExpeditionPlan plan, ExpeditionEstimate estimate)
        {
            Sector target = state.Labyrinth.Get(plan.Target);
            string night = estimate.Days > 1 ? ", z noclegiem" : "";
            var rows = new List<(string, string)>
            {
                (Route, Passages(estimate.TravelTime / System.Math.Max(1, state.Config.TravelTimePerSector))),
                (Time, $"<b>{estimate.TotalTime}</b> z {estimate.TimeLimit}{night}")
            };
            List<HazardAnswer> hazards = Hazards(state, plan);
            if (hazards.Count > 0)
                rows.Add(("Zagrozenia", string.Join("\n", hazards.Select(hazard => HazardLine(state, hazard)))));
            if (Loot(state, plan, estimate, target) is string loot)
                rows.Add(("Lup", loot));
            if (HasClimax(state, plan) && estimate.CrewDice > 0)
                rows.Add(("Kosci", $"<b>{estimate.CrewDice}</b> {(plan.Mission == MissionType.Escape ? "na brame" : "na mechanizm")}"));
            rows.Add((Supplies, $"{UiText.Amount(estimate.Food, ResourceType.Food)}, {UiText.Amount(estimate.Water, ResourceType.Water)}"));
            return rows;
        }

        // Zdania pod planem: co grozi ekipie i kiedy wróci.
        public static string Assessment(GameState state, ExpeditionPlan plan, ExpeditionEstimate estimate)
        {
            var sentences = new List<string>();
            List<HazardAnswer> hazards = Hazards(state, plan);
            int open = hazards.Count(hazard => hazard.By == null);
            if (hazards.Count > 0)
                sentences.Add(open == 0
                    ? hazards.Count == 1 ? "Zagrozenie ma odpowiedz." : "Kazde zagrozenie ma odpowiedz."
                    : UiText.Colored(UiColors.WarningHex, open == 1 ? "Jedno zagrozenie bez odpowiedzi." : $"Zagrozenia bez odpowiedzi: {open}."));
            string strained = hazards.Count > 0 ? StrainedMembers(state, plan) : "";
            if (strained.Length > 0)
                sentences.Add($"{UiText.Colored(UiColors.DangerHex, $"Ryzyko rany: {strained}")} (zagrozenie bez swojej cechy"
                    + $"{UiExpeditionText.ShieldNote(EquipmentRules.Items(state, plan.ItemIds))}).");
            if (estimate.TimeLimit - estimate.TotalTime < ThinMargin)
                sentences.Add(UiText.Colored(UiColors.WarningHex, estimate.Days > 1
                    ? "Malo czasu w zapasie: obejscia moga przerwac misje." : "Malo czasu w zapasie: zdarzenie grozi noclegiem."));
            string back = estimate.ReturnDay == state.CurrentDay + 1 ? "jutro wieczorem" : $"dnia {estimate.ReturnDay} wieczorem";
            sentences.Add($"{UiExpeditionText.ArrivalName(plan.Mission)} {back}{(estimate.Days > 1 ? $", nocleg: {NightCost(state, plan)}" : "")}.");
            if (plan.Mission == MissionType.Escape)
                sentences.Add("Dotarcie do Wyjscia konczy gre wygrana.");
            return string.Join(" ", sentences);
        }

        public static string SendLabel(GameState state, ExpeditionPlan plan)
        {
            string label = state.Labyrinth.LabelOf(plan.Target);
            switch (plan.Mission)
            {
                case MissionType.Mapping: return $"Wyslij na mapowanie {label}";
                case MissionType.Escape: return "Wyruszamy cala osada";
                default: return $"Wyslij po lup do {label}";
            }
        }

        // Pod nazwą przedmiotu: co załatwi w tej strefie (albo krótko: ile użyć zostało).
        public static string ItemDetail(GameState state, EquipmentItem item, Sector target)
        {
            string uses = item.UsesLeft == 1 ? "1 uzycie" : $"{item.UsesLeft} uzycia";
            ExpeditionEventDefinition hazard = target == null ? null
                : HazardRules.Of(state.Content, target).Find(definition => Answers(item, definition));
            return hazard != null ? $"{UiText.Colored(UiColors.PositiveStatusHex, hazard.Name)} · {uses}" : uses;
        }

        private static string Passages(int count)
        {
            return count == 1 ? "1 przejscie" : count <= 4 ? $"{count} przejscia" : $"{count} przejsc";
        }

        private static string Loot(GameState state, ExpeditionPlan plan, ExpeditionEstimate estimate, Sector target)
        {
            if (plan.Mission == MissionType.Mapping)
                return target.IsScouted ? UiExpeditionText.Loot(state, target) : null;
            if (plan.Mission != MissionType.Gathering || estimate.LootMax == 0)
                return null;
            if (target.LootResource == ResourceType.Parts)
                return UiExpeditionText.Loot(state, target);
            string range = estimate.LootMin == estimate.LootMax ? $"{estimate.LootMax}" : $"{estimate.LootMin}-{estimate.LootMax}";
            return $"<b>{range}</b> {UiText.Resource(target.LootResource, UiText.ResourceShort(target.LootResource))}";
        }

        // Zagrożenie i kto albo co ma na nie odpowiedź w tym planie (By: null, gdy nikt).
        private readonly struct HazardAnswer
        {
            public ExpeditionEventDefinition Hazard { get; }
            public string By { get; }

            public HazardAnswer(ExpeditionEventDefinition hazard, string by)
            {
                Hazard = hazard;
                By = by;
            }
        }

        // Każda osoba i każdy przedmiot zajmuje się jednym zdarzeniem, więc przy dwóch zagrożeniach potrzeba dwóch odpowiedzi.
        private static List<HazardAnswer> Hazards(GameState state, ExpeditionPlan plan)
        {
            var answers = new List<HazardAnswer>();
            List<Resident> crew = plan.MemberIds.Select(id => AssignmentRules.FindResident(state, id)).Where(member => member != null).ToList();
            List<EquipmentItem> items = EquipmentRules.Items(state, plan.ItemIds);
            foreach (ExpeditionEventDefinition hazard in HazardRules.Of(state.Content, state.Labyrinth.Get(plan.Target)))
            {
                List<string> experts = HazardRules.ExpertTraitIds(hazard);
                Resident expert = crew.Find(member => experts.Exists(member.HasTrait));
                EquipmentItem item = expert == null ? items.Find(candidate => Answers(candidate, hazard)) : null;
                crew.Remove(expert);
                items.Remove(item);
                answers.Add(new HazardAnswer(hazard, expert != null ? expert.Name : item?.Name));
            }
            return answers;
        }

        private static bool Answers(EquipmentItem item, ExpeditionEventDefinition hazard)
        {
            return UiExpeditionText.IsAnsweredBy(hazard, item.Definition.Id)
                || hazard.Options.Any(option => item.HasUpgrade(option.UpgradePartId));
        }

        private static string HazardLine(GameState state, HazardAnswer answer)
        {
            return $"<b>{answer.Hazard.Name}</b> " + (answer.By != null
                ? UiText.Colored(UiColors.PositiveStatusHex, answer.By)
                : UiStyle.Secondary($"brak: {UiExpeditionText.ExpertNames(state, answer.Hazard)}"));
        }

        // Kto z ekipy nie jest w formie: zagrożenie bez jego cechy skończy się raną.
        private static string StrainedMembers(GameState state, ExpeditionPlan plan)
        {
            return string.Join(", ", plan.MemberIds.Select(id => AssignmentRules.FindResident(state, id))
                .Where(member => member != null && StressRules.IsStrained(state.Config, member)).Select(member => member.Name));
        }

        // Kulminacja na kości, o której gracz już wie: brama ucieczki albo odkryta Komora z elementem.
        private static bool HasClimax(GameState state, ExpeditionPlan plan)
        {
            Sector target = state.Labyrinth.Get(plan.Target);
            return plan.Mission == MissionType.Escape
                || EscapeRules.IsLocationVisible(target) && target.Location == SectorLocation.MechanismChamber && target.HasEscapeElement;
        }

        // Co kosztuje planowany nocleg: Zmęczenie i stres (w znanej groźnej strefie większy).
        private static string NightCost(GameState state, ExpeditionPlan plan)
        {
            EquipmentItem hammock = EquipmentRules.NightRest(EquipmentRules.Items(state, plan.ItemIds));
            if (hammock != null)
                return $"{hammock.Name}, bez Zmeczenia i dodatkowego stresu";
            bool dangerous = state.Labyrinth.Get(plan.Target).IsKnown && StressRules.IsDangerousNight(state, plan.Target);
            return $"{UiText.Status(state.Content, StatusIds.Fatigue)}, "
                + UiText.StressDelta(dangerous ? state.Config.StressFromDangerousNight : state.Config.StressFromLabyrinthNight);
        }
    }
}
