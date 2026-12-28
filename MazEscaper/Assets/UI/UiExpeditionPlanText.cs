using System.Collections.Generic;
using System.Linq;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: teksty planu wyprawy (GDD 3, 10.1): nagłówek strefy, liczby, zagrożenia z odpowiedziami i ocena planu
    /// jednym, dwoma zdaniami. Kolory: czerwony tylko dla rany i noclegu bez ostrzeżenia,
    /// żółty dla tego, czego brakuje, zielony dla osoby albo przedmiotu, które mają odpowiedź.
    /// Zmienia: nic (czyste funkcje na stanie gry). Używane przez: ExpeditionPlanView, UiZoneCard, ZoneCardView.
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
                text += ", duża";
            if (sector.IsKnown && sector.Landmark != Landmark.None)
                text += $", {ClueWords.Name(sector.Landmark)}";
            List<SectorLocation> possible = UiClueText.PossibleGoals(state, sector);
            if (possible.Count == 1 && ClueRules.Candidates(state, possible[0]).Count == 1)
                return UiText.Colored(UiColors.ClueHex, $"{text}, na pewno jest tu {ClueWords.Goal(possible[0])}");
            return possible.Count > 0
                ? UiText.Colored(UiColors.ClueHex, $"{text}, może być tu {string.Join(" albo ", possible.ConvertAll(ClueWords.Goal))}")
                : text;
        }

        // Co wiadomo o planie, od najważniejszego: droga, czas, łup, kości, zapasy.
        public static List<(string caption, string value)> Rows(GameState state, ExpeditionPlan plan, ExpeditionEstimate estimate)
        {
            string night = estimate.Days > 1 ? ", z noclegiem" : "";
            var rows = new List<(string, string)>
            {
                (Route, Passages(estimate.TravelTime / System.Math.Max(1, state.Config.TravelTimePerSector))),
                (Time, $"<b>{estimate.TotalTime}</b> z {estimate.TimeLimit}{night}")
            };
            rows.AddRange(Gains(state, plan, estimate));
            rows.Add((Supplies, $"{UiText.Amount(estimate.Food, ResourceType.Food)}, {UiText.Amount(estimate.Water, ResourceType.Water)}"));
            return rows;
        }

        // Po co iść: łup, a przy bramie i mechanizmie kości ekipy. Puste, gdy nic z tego jeszcze nie wiadomo.
        public static List<(string caption, string value)> Gains(GameState state, ExpeditionPlan plan, ExpeditionEstimate estimate)
        {
            Sector target = state.Labyrinth.Get(plan.Target);
            var rows = new List<(string, string)>();
            if (Loot(state, plan, estimate, target) is string loot)
                rows.Add(("Łup", loot));
            if (HasClimax(state, plan) && estimate.CrewDice > 0)
                rows.Add(("Kości", $"<b>{estimate.CrewDice}</b> {(plan.Mission == MissionType.Escape ? "na bramę" : "na mechanizm")}"));
            return rows;
        }

        public static string PanelTitle(GameState state, ExpeditionPlan plan)
        {
            return $"{(plan.Mission == MissionType.Escape ? "Ucieczka" : "Wyprawa")} do {state.Labyrinth.LabelOf(plan.Target)}";
        }

        // Jedna linia nad ekipą: czas misji i zapasy. next: ten sam plan z trzymaną osobą ("5 > 10") albo null.
        public static string Summary(ExpeditionEstimate estimate, ExpeditionEstimate next)
        {
            return $"{UiStyle.Secondary("Czas")} <b>{estimate.TotalTime} z {estimate.TimeLimit}</b>    "
                + $"{UiText.ResourceIcon(ResourceType.Food)} <b>{Change(estimate.Food, next?.Food)}</b>    "
                + $"{UiText.ResourceIcon(ResourceType.Water)} <b>{Change(estimate.Water, next?.Water)}</b>";
        }

        public static string ReserveCost(GameConfig config)
        {
            return $"+{config.ExpeditionFoodPerPersonPerDay} {UiText.ResourceIcon(ResourceType.Food)} "
                + $"+{config.ExpeditionWaterPerPersonPerDay} {UiText.ResourceIcon(ResourceType.Water)} na osobę";
        }

        private static string Change(int now, int? next)
        {
            return next.HasValue && next.Value != now ? $"{now} > {next}" : now.ToString();
        }

        // Zdania pod planem: tylko to, co grozi ekipie, i planowany nocleg. Pusty tekst: nie ma o czym mówić.
        public static string Assessment(GameState state, ExpeditionPlan plan, ExpeditionEstimate estimate)
        {
            var sentences = new List<string>();
            bool threatened = Hazards(state, plan).Count > 0;
            string strained = threatened ? StrainedMembers(state, plan) : "";
            if (strained.Length > 0)
                sentences.Add($"{UiText.Colored(UiColors.DangerHex, $"Ryzyko rany: {strained}")} (zagrożenie bez swojej cechy"
                    + $"{UiExpeditionText.ShieldNote(EquipmentRules.Items(state, plan.ItemIds))}).");
            if (estimate.TimeLimit - estimate.TotalTime < ThinMargin)
                sentences.Add(UiText.Colored(UiColors.WarningHex, estimate.Days > 1
                    ? "Mało czasu w zapasie: obejścia mogą przerwać misję." : "Mało czasu w zapasie: zdarzenie grozi noclegiem."));
            // Zwykły powrót tego samego dnia nie wymaga słów.
            if (estimate.Days > 1)
                sentences.Add($"{UiExpeditionText.ArrivalName(plan.Mission)} dnia {estimate.ReturnDay} wieczorem, nocleg: {NightCost(state, plan)}.");
            if (plan.Mission == MissionType.Escape)
                sentences.Add("Dotarcie do Wyjścia kończy grę wygraną.");
            return string.Join(" ", sentences);
        }

        // Pod nazwą przedmiotu: co załatwi w tej strefie (albo krótko: ile użyć zostało).
        public static string ItemDetail(GameState state, EquipmentItem item, Sector target)
        {
            string uses = item.UsesLeft == 1 ? "1 użycie" : $"{item.UsesLeft} użycia";
            ExpeditionEventDefinition hazard = target == null ? null
                : HazardRules.Of(state.Content, target).Find(definition => Answers(item, definition));
            return hazard != null ? $"{UiText.Colored(UiColors.PositiveStatusHex, hazard.Name)} · {uses}" : uses;
        }

        private static string Passages(int count)
        {
            return count == 1 ? "1 przejście" : count <= 4 ? $"{count} przejścia" : $"{count} przejść";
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

        // Każda osoba i każdy przedmiot zajmuje się jednym zdarzeniem, więc przy dwóch zagrożeniach potrzeba dwóch odpowiedzi.
        public static List<HazardAnswer> Hazards(GameState state, ExpeditionPlan plan)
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
                answers.Add(new HazardAnswer(hazard, expert != null ? expert.Name : item?.Name, Solutions(state, hazard)));
            }
            return answers;
        }

        private static bool Answers(EquipmentItem item, ExpeditionEventDefinition hazard)
        {
            return UiExpeditionText.IsAnsweredBy(hazard, item.Definition.Id)
                || hazard.Options.Any(option => item.HasUpgrade(option.UpgradePartId));
        }

        // Przedmioty i cechy, które dają odpowiedź.
        private static string Solutions(GameState state, ExpeditionEventDefinition hazard)
        {
            List<string> names = state.Content.Equipment.Where(item => UiExpeditionText.IsAnsweredBy(hazard, item.Id)).Select(item => item.Name).ToList();
            string experts = UiExpeditionText.ExpertNames(state, hazard);
            if (experts.Length > 0)
                names.Add(experts);
            return string.Join(", ", names);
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
                return $"{hammock.Name}, bez Zmęczenia i dodatkowego stresu";
            bool dangerous = state.Labyrinth.Get(plan.Target).IsKnown && StressRules.IsDangerousNight(state, plan.Target);
            return $"{UiText.Status(state.Content, StatusIds.Fatigue)}, "
                + UiText.StressDelta(dangerous ? state.Config.StressFromDangerousNight : state.Config.StressFromLabyrinthNight);
        }
    }
}
