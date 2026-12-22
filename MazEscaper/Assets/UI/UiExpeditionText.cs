using System.Collections.Generic;
using System.Text;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: teksty labiryntu i wypraw (komórka sektora, podpowiedzi, ocena planu, stan wyprawy, raport).
    /// Kolory wg znaczenia (UiColors): zagrożenie i blokady czerwone, objaśnienia wyciszone.
    /// Zmienia: nic (czyste funkcje na stanie gry).
    /// </summary>
    public static class UiExpeditionText
    {
        public static string ThreatName(ThreatLevel threat)
        {
            switch (threat)
            {
                case ThreatLevel.Low: return "niskie";
                case ThreatLevel.Medium: return "srednie";
                default: return "wysokie";
            }
        }

        // Zagrożenie w komórce mapy: tyle wykrzykników, ile poziomów.
        public static string ThreatMarks(ThreatLevel threat)
        {
            return UiText.Colored(UiColors.DangerHex, $"<b>{new string('!', (int)threat)}</b>");
        }

        public static string MissionName(MissionType mission)
        {
            switch (mission)
            {
                case MissionType.Mapping: return "Mapowanie";
                case MissionType.Escape: return "Ucieczka";
                default: return "Zbieranie";
            }
        }

        // Nazwa lokacji fabularnej (GDD 11.4) albo null, gdy gracz o niej nie wie.
        public static string LocationName(GameState state, Sector sector)
        {
            if (!EscapeRules.IsLocationVisible(state, sector))
                return null;
            if (sector.Location == SectorLocation.MechanismChamber)
                return sector.HasEscapeElement ? "Komora mechanizmu" : "Komora (pusta)";
            return EscapeRules.IsExitOpen(state) ? "Wyjscie" : "Wyjscie (zamkniete)";
        }

        public static string LocationShort(GameState state, Sector sector)
        {
            if (!EscapeRules.IsLocationVisible(state, sector))
                return null;
            return sector.Location == SectorLocation.MechanismChamber ? "KOMORA" : "WYJSCIE";
        }

        public static string StateName(SectorState state)
        {
            switch (state)
            {
                case SectorState.Unknown: return "nieznany";
                case SectorState.Mapped: return "zmapowany";
                default: return "przeszukany";
            }
        }

        // Treść komórki mapy (krótko; szczegóły w podpowiedzi).
        public static string SectorCell(GameState state, Sector sector, Expedition expedition)
        {
            string marker = expedition != null && expedition.Target == sector.Position ? "\n<b>wyprawa</b>" : "";
            if (sector.IsBase)
                return "<b>Baza</b>" + marker;
            string label = UiText.Colored(UiColors.MutedHex, $"<size=80%>{sector.Label}</size>");
            string location = LocationShort(state, sector);
            if (location != null)
                return $"{label}\n<b>{location}</b>{marker}";
            if (!sector.IsKnown)
            {
                bool frontier = LabyrinthRules.IsFrontier(state.Labyrinth, sector);
                return frontier ? $"{label}\n<size=150%>?</size>{marker}" : "";
            }
            string trail = HasCurrentHint(state, sector) ? "\n<b>slad</b>" : "";
            string loot = sector.LootRemaining > 0
                ? UiText.Amount(sector.LootRemaining, sector.LootResource)
                : UiText.Colored(UiColors.MutedHex, "pusto");
            return $"{label} {ThreatMarks(sector.Threat)}\n{loot}{trail}{marker}";
        }

        // Wskazówka ze śladu (TrailHint) jednym zdaniem: co, w którą stronę od sektora śladu i jak daleko.
        public static string HintText(GameState state, TrailHint hint)
        {
            Sector goal = EscapeRules.Find(state.Labyrinth, hint.Goal);
            if (goal == null)
                return "";
            string what = hint.Goal == SectorLocation.Exit ? "Wyjscie" : "Komora mechanizmu";
            int distance = TrailRules.Path(state.Labyrinth, hint.Origin, goal.Position).Count;
            return $"<b>{what}</b> {TrailRules.DirectionText(hint.Origin, goal.Position)} od {hint.Origin.Label}, ok. {distance} przejsc.";
        }

        private static bool HasCurrentHint(GameState state, Sector sector)
        {
            foreach (TrailHint hint in TrailRules.CurrentHints(state))
            {
                if (hint.Origin == sector.Position)
                    return true;
            }
            return false;
        }

        private static string HintsFrom(GameState state, Sector sector)
        {
            var texts = new List<string>();
            foreach (TrailHint hint in TrailRules.CurrentHints(state))
            {
                if (hint.Origin == sector.Position)
                    texts.Add(HintText(state, hint));
            }
            return string.Join(" ", texts);
        }

        public static string SectorTooltip(GameState state, Sector sector)
        {
            var b = new StringBuilder();
            if (sector.IsBase)
            {
                b.AppendLine("<b>Baza</b> (osada)");
                b.Append(UiText.Colored(UiColors.MutedHex, "Stad wyruszaja wyprawy. Widac tylko przejscia ze znanych sektorow."));
                return b.ToString();
            }

            b.AppendLine($"<b>Sektor {sector.Label}</b> ({StateName(sector.State)})");
            if (HasCurrentHint(state, sector))
                b.AppendLine("<b>Slad</b>: " + HintsFrom(state, sector));
            string locationName = LocationName(state, sector);
            if (locationName != null)
                b.AppendLine($"<b>{locationName}</b>: {LocationDescription(state, sector)}");
            int? path = LabyrinthRules.KnownPathLength(state.Labyrinth, sector.Position);
            if (!sector.IsKnown)
            {
                if (path.HasValue)
                {
                    b.AppendLine($"Znana droga: {path} przejsc od bazy.");
                    b.Append(UiText.Colored(UiColors.MutedHex, "Zagrozenie i surowiec nieznane: wyslij mapowanie."));
                }
                else
                {
                    b.Append(UiText.Colored(UiColors.MutedHex, "Brak znanej drogi: najpierw zmapuj sektor obok."));
                }
                return b.ToString();
            }

            b.AppendLine($"Zagrozenie: {UiText.Colored(UiColors.DangerHex, ThreatName(sector.Threat))}");
            b.AppendLine(sector.LootRemaining > 0
                ? $"Do zebrania: {UiText.Amount(sector.LootRemaining, sector.LootResource)}"
                : "Do zebrania: nic (przeszukany do konca)");
            b.Append(path.HasValue ? $"Znana droga: {path} przejsc od bazy." : "Brak znanej drogi.");
            return b.ToString();
        }

        private static string LocationDescription(GameState state, Sector sector)
        {
            if (sector.Location == SectorLocation.MechanismChamber)
                return sector.HasEscapeElement
                    ? "ekipa, ktora tu dotrze (mapowanie lub zbieranie), moze wyjac element ucieczki."
                    : "element ucieczki juz zabrany.";
            return EscapeRules.IsExitOpen(state)
                ? "wyslij tu wyprawe (ucieczka): dotarcie konczy gre wygrana."
                : $"otworzy sie po zebraniu elementow ucieczki ({state.EscapeElementsFound}/{state.Config.EscapeElementsRequired}).";
        }

        public static string BlockReasonText(GameState state, ExpeditionBlockReason reason)
        {
            GameConfig config = state.Config;
            switch (reason)
            {
                case ExpeditionBlockReason.GameOver: return "Gra skonczona.";
                case ExpeditionBlockReason.NotAnExit: return "Ucieczka prowadzi tylko do Wyjscia.";
                case ExpeditionBlockReason.ExitClosed: return "Wyjscie jest zamkniete: najpierw element ucieczki z Komory mechanizmu.";
                case ExpeditionBlockReason.NotEveningPhase: return "Wyprawy planuje sie wieczorem (ekipa wyrusza rano).";
                case ExpeditionBlockReason.TooManyExpeditions: return "Jedna wyprawa naraz: poczekaj na powrot ekipy.";
                case ExpeditionBlockReason.UnknownTarget: return "Wybierz sektor na mapie.";
                case ExpeditionBlockReason.TargetIsBase: return "To baza: wybierz sektor labiryntu.";
                case ExpeditionBlockReason.TargetUnreachable: return "Brak znanej drogi: najpierw zmapuj sektor obok.";
                case ExpeditionBlockReason.AlreadyMapped: return "Sektor juz zmapowany: wybierz zbieranie.";
                case ExpeditionBlockReason.NotMappedYet: return "Najpierw trzeba zmapowac sektor.";
                case ExpeditionBlockReason.NoLootLeft: return "Sektor przeszukany do konca.";
                case ExpeditionBlockReason.TooFewMembers: return $"Wybierz ekipe: co najmniej {config.MinCrewSize} osoby.";
                case ExpeditionBlockReason.TooManyMembers: return $"Ekipa: najwyzej {config.MaxCrewSize} osoby.";
                case ExpeditionBlockReason.MemberUnavailable: return "Ktos z ekipy nie moze isc.";
                case ExpeditionBlockReason.TooFar: return "Za daleko: ekipa nie zdazy nawet z noclegiem.";
                case ExpeditionBlockReason.NotEnoughSupplies: return "Za malo zapasow w magazynie.";
                default: return "";
            }
        }

        // Ocena planu: najpierw to, od czego zależy decyzja (czas i zapas czasu, powrót, ryzyko, łup, zapasy),
        // dużym drukiem w równych kolumnach; pod spodem drobnym druczkiem rozbicie czasu.
        public static string Estimate(GameState state, ExpeditionPlan plan, ExpeditionEstimate estimate)
        {
            var b = new StringBuilder();
            int limit = estimate.Budget * estimate.Days;
            int margin = limit - estimate.TotalTime;
            int accident = state.Config.AccidentTimeCost;

            string marginText = margin < accident
                ? UiText.Colored(UiColors.DangerHex, $"zapas {margin}: wypadek = nocleg")
                : UiStyle.Secondary($"zapas {margin}");
            b.AppendLine(UiStyle.Row("Czas", $"{UiStyle.Key(estimate.TotalTime.ToString())} / {limit}   {marginText}"));

            string back = estimate.Days > 1
                ? $"dzien {estimate.ReturnDay} {UiStyle.Secondary($"(nocleg: {NightCost(state, plan)})")}"
                : $"dzien {estimate.ReturnDay} {UiStyle.Secondary("wieczorem")}";
            b.AppendLine(UiStyle.Row("Powrot", back));

            string risk = estimate.AccidentChance.HasValue
                ? UiText.Colored(UiColors.DangerHex, UiStyle.Key(Percent(estimate.AccidentChance.Value))) + " " + UiStyle.Secondary("zgubienia drogi")
                : UiText.Colored(UiColors.DangerHex, "nieznane") + " " + UiStyle.Secondary("(sektor niezmapowany)");
            b.AppendLine(UiStyle.Row("Ryzyko", risk));

            if (plan.Mission == MissionType.Gathering && estimate.LootMax > 0)
            {
                Sector target = state.Labyrinth.Get(plan.Target);
                string range = estimate.LootMin == estimate.LootMax ? $"{estimate.LootMax}" : $"{estimate.LootMin}-{estimate.LootMax}";
                b.AppendLine(UiStyle.Row("Lup", $"{UiStyle.Key(range)} {UiText.Resource(target.LootResource, UiText.ResourceShort(target.LootResource))}"));
            }
            else if (plan.Mission == MissionType.Escape)
            {
                b.AppendLine(UiStyle.Row("Cel", "<b>ucieczka</b> " + UiStyle.Secondary("dotarcie do Wyjscia konczy gre wygrana")));
            }
            else if (plan.Mission == MissionType.Mapping)
            {
                b.AppendLine(UiStyle.Row("Lup", UiStyle.Secondary("mapa: zagrozenie, surowiec, przejscia")));
            }

            string days = estimate.SupplyDays == 1 ? "1 dzien" : $"{estimate.SupplyDays} dni";
            b.AppendLine(UiStyle.Row("Zapasy", $"{UiText.Amount(estimate.Food, ResourceType.Food)}, {UiText.Amount(estimate.Water, ResourceType.Water)} "
                + UiStyle.Secondary($"({days})")));

            string action = plan.Mission == MissionType.Mapping ? "mapowanie" : "przeszukanie";
            b.Append(UiStyle.Secondary($"Czas: dojscie {estimate.TravelTime} + {action} {estimate.ActionTime} + powrot {estimate.TravelTime}. "
                + $"Zgubienie drogi zabiera {accident}."));
            return b.ToString();
        }

        // Co kosztuje planowany nocleg: Zmęczenie, a w znanym groźnym sektorze także stres.
        private static string NightCost(GameState state, ExpeditionPlan plan)
        {
            string cost = UiText.Status(state.Content, StatusIds.Fatigue);
            Sector target = state.Labyrinth.Get(plan.Target);
            if (target != null && target.IsKnown && StressRules.IsDangerousNight(state, plan.Target))
                cost += $", {UiText.StressDelta(state.Config.StressFromDangerousNight)}";
            return cost;
        }

        // Nagłówek planu: sektor dużo, pod nim drobno to, co o nim wiadomo.
        public static string TargetHeader(GameState state, Sector sector)
        {
            string locationName = LocationName(state, sector);
            string title = UiStyle.Key(locationName != null ? $"{locationName} {sector.Label}" : $"Sektor {sector.Label}");
            string details = StateName(sector.State);
            if (sector.IsKnown)
                details += $", zagrozenie {ThreatName(sector.Threat)}, do zebrania {sector.LootRemaining} {UiText.ResourceShort(sector.LootResource)}";
            return $"{title}\n{UiStyle.Secondary(details)}";
        }

        // Stan wyprawy, która już jest zaplanowana albo w drodze.
        // withProgress: false, gdy postęp pokazują paski (karta wyprawy).
        public static string ActiveExpedition(GameState state, Expedition expedition, bool withProgress = true)
        {
            string team = MemberNames(state, expedition);
            string mission = MissionName(expedition.Mission).ToLowerInvariant();
            string head = expedition.DepartureDay > state.CurrentDay ? "Wyprawa zaplanowana" : "Ekipa w labiryncie";
            string when = expedition.DepartureDay > state.CurrentDay
                ? $"wyrusza rano dnia {expedition.DepartureDay}" : "w drodze";
            return $"{UiStyle.Key(head)}\n"
                + UiStyle.Row("Misja", $"{mission} {expedition.Target.Label}") + "\n"
                + UiStyle.Row("Ekipa", team) + "\n"
                + UiStyle.Row("Powrot", $"dzien {expedition.PlannedReturnDay} {UiStyle.Secondary($"wieczorem ({when})")}")
                + (withProgress && expedition.DepartureDay <= state.CurrentDay ? "\n" + UiStyle.Row("Postep", Progress(state, expedition, null)) : "");
        }

        // Raport ekspedycji (GDD 3.7) do raportu wieczornego.
        // ---------- zdarzenia w trakcie wyprawy ----------

        public static string WithName(GameState state, string text, int? residentId)
        {
            Resident resident = residentId.HasValue ? AssignmentRules.FindResident(state, residentId.Value) : null;
            return text.Replace(ExpeditionEventSystem.NamePlaceholder, resident != null ? $"<b>{resident.Name}</b>" : "ktos z ekipy");
        }

        // Karta decyzji: nazwa zdarzenia dużo, postęp wyprawy (które zdarzenie, czas do nocy), opis zwykłym tekstem.
        public static string Decision(GameState state, Expedition expedition, ExpeditionEventInstance pending)
        {
            return $"{UiStyle.Key(pending.Definition.Name)}\n{UiStyle.Secondary(Progress(state, expedition, pending))}\n"
                + WithName(state, pending.Definition.Description, pending.SubjectId);
        }

        // Zdarzenia losowe wyprawy: rozstrzygnięte, czekające na decyzję (0 albo 1) i jeszcze przed ekipą.
        public static (int done, int waiting, int ahead) EventCounts(Expedition expedition)
        {
            int done = 0, waiting = 0, ahead = 0;
            foreach (ExpeditionEventInstance instance in expedition.Events)
            {
                if (instance.Definition.Kind != ExpeditionEventKind.Random)
                    continue;
                if (instance.IsResolved)
                    done++;
                else if (instance == expedition.PendingEvent)
                    waiting++;
                else
                    ahead++;
            }
            return (done, waiting, ahead);
        }

        // "1 za nami · 1 czeka na decyzje · 1 przed ekipa" (puste części pominięte).
        public static string EventCountsText(Expedition expedition)
        {
            (int done, int waiting, int ahead) = EventCounts(expedition);
            var parts = new List<string>();
            if (done > 0)
                parts.Add($"{done} za nami");
            if (waiting > 0)
                parts.Add("<b>1 czeka na decyzje</b>");
            if (ahead > 0)
                parts.Add($"{ahead} przed ekipa");
            return parts.Count > 0 ? string.Join(" · ", parts) : "bez zdarzen";
        }

        // "Ekipa: Dawid, Ewa · powrot dzien 10 wieczorem" (zaplanowana: "· wyrusza rano dnia 9").
        public static string CrewLine(GameState state, Expedition expedition)
        {
            string when = expedition.DepartureDay > state.CurrentDay
                ? $" · wyrusza rano dnia {expedition.DepartureDay}"
                : "";
            return $"Ekipa: {MemberNames(state, expedition)} · powrot dzien {expedition.PlannedReturnDay} wieczorem{when}";
        }

        // Czas misji do paska: zużyty, budżet (do zmroku).
        public static (int spent, int budget) MissionTime(GameState state, Expedition expedition)
        {
            return (expedition.TimeSpent, TimeBudget(state, expedition));
        }

        // "Zdarzenie 2 z 3, czas misji 5/6 (do nocy 1)". Zdarzenia systemowe (rana, noc) nie liczą się do puli.
        public static string Progress(GameState state, Expedition expedition, ExpeditionEventInstance pending)
        {
            int total = 0;
            int number = 0;
            foreach (ExpeditionEventInstance instance in expedition.Events)
            {
                if (instance.Definition.Kind != ExpeditionEventKind.Random)
                    continue;
                total++;
                if (instance == pending)
                    number = total;
            }
            string which = number > 0 ? $"Zdarzenie {number} z {total}" : $"Zdarzen w wyprawie: {total}";
            int budget = TimeBudget(state, expedition);
            int left = budget - expedition.TimeSpent;
            string night = left >= 0 ? $"do nocy {left}" : UiText.Colored(UiColors.DangerHex, "juz po zmroku");
            return $"{which}, czas misji {expedition.TimeSpent}/{budget} ({night})";
        }

        private static int TimeBudget(GameState state, Expedition expedition)
        {
            return expedition.TimeBudgetDays * state.Config.MissionTimeBudget;
        }

        // Szczegóły opcji: szansa powodzenia orientacyjnie (GDD 7.3: poziom z zakresem, bez dokładnego procentu)
        // i koszt czasu, np. "pewne · +2 czasu" albo "szansa powodzenia: srednia (35-65%) · +1 czasu / nieudane +3 czasu";
        // czerwone "nocleg", gdy wybór przekroczy czas misji.
        public static string OptionDetails(GameState state, Expedition expedition, ExpeditionOptionDefinition option)
        {
            float? chance = ExpeditionEventRules.SuccessChance(state, expedition, option);
            string level = chance.HasValue
                ? $"szansa powodzenia: <b>{ChanceName(ExpeditionEventRules.Level(state.Config, chance.Value))}</b> {ChanceRange(state.Config, chance.Value)}"
                : "pewne";
            string time = TimeText(state, expedition, option.Success);
            if (option.Failure != null && option.Failure.TimeCost != option.Success.TimeCost)
                time += " / nieudane " + TimeText(state, expedition, option.Failure);
            return time.Length > 0 ? $"{level} · {time}" : level;
        }

        // Przycisk opcji w oknie decyzji: nazwa pogrubiona, pod nią szczegóły (OptionDetails) mniejszym, szarym drukiem.
        public static string OptionLabel(GameState state, Expedition expedition, ExpeditionOptionDefinition option)
        {
            return $"<b>{option.Label}</b>\n{UiStyle.Secondary(OptionDetails(state, expedition, option))}";
        }

        // Nagłówek okna decyzji: "Wyprawa do B2 · zdarzenie 2 z 3".
        public static string DecisionHeader(Expedition expedition)
        {
            (int done, int waiting, int ahead) = EventCounts(expedition);
            return $"Wyprawa do {expedition.Target.Label} · zdarzenie {done + waiting} z {done + waiting + ahead}";
        }

        // Pasek informacji w oknie decyzji: "Czas misji 6/10   do nocy 4   Ekipa: Dawid, Ewa".
        public static string MissionInfo(GameState state, Expedition expedition)
        {
            (int spent, int budget) = MissionTime(state, expedition);
            string night = spent <= budget ? $"do nocy {budget - spent}" : UiText.Colored(UiColors.DangerHex, "juz po zmroku");
            return $"Czas misji <b>{spent}/{budget}</b>     {UiText.Colored(UiColors.MutedHex, night)}     "
                + UiText.Colored(UiColors.MutedHex, $"Ekipa: {MemberNames(state, expedition)}");
        }

        // "+1 czasu" albo "+2 czasu, nocleg" (czerwone), gdy po wyborze czas misji przekroczy budżet.
        private static string TimeText(GameState state, Expedition expedition, ExpeditionEffect effect)
        {
            if (effect.TimeCost == 0 && !effect.StaysNight)
                return "";
            string text = effect.TimeCost > 0 ? $"+{effect.TimeCost} czasu" : effect.TimeCost < 0 ? $"{effect.TimeCost} czasu" : "";
            bool night = effect.StaysNight || expedition.TimeSpent + effect.TimeCost > TimeBudget(state, expedition);
            if (night)
                text += (text.Length > 0 ? ", " : "") + UiText.Colored(UiColors.DangerHex, "nocleg w labiryncie");
            return text;
        }

        // Zakres poziomu szansy z progów configu, np. "(35-65%)".
        private static string ChanceRange(GameConfig config, float chance)
        {
            int low = (int)System.Math.Round(config.ChanceLevelLowMax * 100f);
            int high = (int)System.Math.Round(config.ChanceLevelHighMin * 100f);
            switch (ExpeditionEventRules.Level(config, chance))
            {
                case ChanceLevel.Low: return $"(do {low}%)";
                case ChanceLevel.High: return $"(od {high}%)";
                default: return $"({low}-{high}%)";
            }
        }

        public static string OptionTooltip(GameState state, ExpeditionEventInstance pending, ExpeditionOptionDefinition option)
        {
            var b = new StringBuilder();
            b.AppendLine($"<b>{option.Label}</b>");
            if (option.Hint.Length > 0)
                b.AppendLine(option.Hint);
            if (option.Failure == null)
            {
                b.Append("Skutek: " + WithName(state, option.Success.Text, pending.SubjectId));
            }
            else
            {
                b.AppendLine("Udane: " + WithName(state, option.Success.Text, pending.SubjectId));
                b.Append(UiText.Colored(UiColors.DangerHex, "Nieudane") + ": " + WithName(state, option.Failure.Text, pending.SubjectId));
            }
            return b.ToString();
        }

        public static string ChanceName(ChanceLevel level)
        {
            switch (level)
            {
                case ChanceLevel.Low: return "niska";
                case ChanceLevel.High: return "wysoka";
                default: return "srednia";
            }
        }

        // Co już się wydarzyło w tej wyprawie, po linii na zdarzenie.
        public static string History(Expedition expedition)
        {
            var lines = new List<string>();
            foreach (ExpeditionEventInstance instance in expedition.Events)
            {
                if (!instance.IsResolved)
                    continue;
                string outcome = instance.Succeeded || instance.Chosen.Failure == null
                    ? instance.Outcome
                    : UiText.Colored(UiColors.DangerHex, instance.Outcome);
                lines.Add($"<b>{instance.Definition.Name}</b>: {instance.Chosen.Label.ToLowerInvariant()}. {outcome}");
            }
            return string.Join("\n", lines);
        }

        public static string Result(GameState state, Expedition expedition)
        {
            ExpeditionResult result = expedition.Result;
            var lines = new List<string>();
            string head = $"<b>Wyprawa {expedition.Target.Label}</b> ({MemberNames(state, expedition)}): ";
            if (result.Lost)
            {
                lines.Add(head + UiText.Colored(UiColors.DangerHex, "nikt nie wrocil"));
                return string.Join("\n", lines);
            }
            if (result.Escaped)
                lines.Add(head + "<b>dotarla do Wyjscia. Ucieczka!</b>");
            else if (result.TurnedBack)
                lines.Add(head + "misja przerwana, ekipa zawrocila");
            else if (result.Mapped)
            {
                Sector sector = state.Labyrinth.Get(expedition.Target);
                lines.Add(head + $"sektor zmapowany, zagrozenie {ThreatName(sector.Threat)}, "
                    + $"do zebrania {UiText.Amount(sector.LootRemaining, sector.LootResource)}");
            }
            else
            {
                string loot = $"przyniesiono {UiText.Amount(result.LootFound, result.LootResource)}";
                if (result.LootBonus > 0)
                    loot += UiStyle.Secondary($" (w tym {result.LootBonus} ze zdarzen)");
                if (result.LootStored < result.LootFound)
                    loot += UiText.Colored(UiColors.DangerHex, $" (przepadlo {result.LootFound - result.LootStored}: pelny magazyn)");
                lines.Add(head + loot);
            }
            if (result.Accident)
                lines.Add(UiText.Colored(UiColors.DangerHex, "Ekipa zabladzila") + (result.Nights > 0 && expedition.ReturnDay > expedition.PlannedReturnDay
                    ? ": nieplanowany nocleg" : ", ale zdazyla wrocic"));
            if (result.FoundEscapeElement)
                lines.Add($"<b>Zdobyto element ucieczki</b> ({state.EscapeElementsFound}/{state.Config.EscapeElementsRequired})"
                    + (EscapeRules.IsExitOpen(state) ? ": otworzylo sie Wyjscie." : "."));
            string history = History(expedition);
            if (history.Length > 0)
                lines.Add($"<size={UiStyle.SecondarySize}>{history}</size>");
            if (result.FoodReturned > 0 || result.WaterReturned > 0)
                lines.Add(UiText.Colored(UiColors.MutedHex, "Niezjedzone zapasy wrocily do magazynu: ")
                    + $"{UiText.Amount(result.FoodReturned, ResourceType.Food)}, {UiText.Amount(result.WaterReturned, ResourceType.Water)}");
            return string.Join("\n", lines);
        }

        // Krótka linia pod imieniem w ekranie przydziału.
        public static string AwayLine(Expedition expedition)
        {
            return $"na wyprawie {expedition.Target.Label}, wraca dnia {expedition.ReturnDay}";
        }

        public static string MemberNames(GameState state, Expedition expedition)
        {
            var names = new List<string>();
            foreach (int id in expedition.MemberIds)
            {
                Resident resident = AssignmentRules.FindResident(state, id);
                if (resident != null)
                    names.Add(resident.Name);
            }
            return string.Join(", ", names);
        }

        private static string Percent(float chance)
        {
            return $"{System.Math.Round(chance * 100f, 1)}%";
        }
    }
}
