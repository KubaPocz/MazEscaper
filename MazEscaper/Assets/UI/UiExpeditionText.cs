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
        // Mniejszy zapas czasu może zniknąć po jednym zdarzeniu (obejścia kosztują 2-4).
        private const int ThinMargin = 3;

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
            if (!EscapeRules.IsLocationVisible(sector))
                return null;
            if (sector.Location == SectorLocation.MechanismChamber)
                return sector.HasEscapeElement ? "Komora mechanizmu" : "Komora (pusta)";
            return EscapeRules.IsExitOpen(state) ? "Wyjscie" : "Wyjscie (zamkniete)";
        }

        public static string LocationShort(Sector sector)
        {
            if (!EscapeRules.IsLocationVisible(sector))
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

        // Zapowiedziane zagrożenia sektora i cecha, która sobie z nimi radzi: "Pulapka (Saper), Zgubiona droga (Tropiciel)".
        public static string Hazards(GameState state, Sector sector)
        {
            var parts = new List<string>();
            foreach (ExpeditionEventDefinition hazard in HazardRules.Of(state.Content, sector))
                parts.Add($"<b>{hazard.Name}</b> ({ExpertNames(state, hazard)})");
            return string.Join(", ", parts);
        }

        // Kto z ekipy nie jest w formie, a cel ma zagrożenia: "Ola, Marek" albo puste.
        private static string StrainedMembers(GameState state, ExpeditionPlan plan)
        {
            var names = new List<string>();
            if (HazardRules.Of(state.Content, state.Labyrinth.Get(plan.Target)).Count == 0)
                return "";
            foreach (int id in plan.MemberIds)
            {
                Resident member = AssignmentRules.FindResident(state, id);
                if (member != null && StressRules.IsStrained(state.Config, member))
                    names.Add(member.Name);
            }
            return string.Join(", ", names);
        }

        private static string ExpertNames(GameState state, ExpeditionEventDefinition definition)
        {
            return string.Join(", ", HazardRules.ExpertTraitIds(definition).ConvertAll(id => TraitName(state, id)));
        }

        // Zagrożenia celu wobec wybranej ekipy: przy każdym, kto sobie z nim poradzi, albo jakiej cechy brakuje.
        // Każda osoba zajmuje się jednym zdarzeniem, więc przy dwóch zagrożeniach potrzeba dwóch osób.
        private static string HazardsForCrew(GameState state, ExpeditionPlan plan)
        {
            var parts = new List<string>();
            var free = new List<int>(plan.MemberIds);
            foreach (ExpeditionEventDefinition hazard in HazardRules.Of(state.Content, state.Labyrinth.Get(plan.Target)))
            {
                List<string> experts = HazardRules.ExpertTraitIds(hazard);
                Resident expert = null;
                foreach (int id in free)
                {
                    Resident member = AssignmentRules.FindResident(state, id);
                    if (member != null && experts.Exists(member.HasTrait))
                    {
                        expert = member;
                        break;
                    }
                }
                if (expert != null)
                    free.Remove(expert.Id);
                parts.Add($"<b>{hazard.Name}</b> " + (expert != null
                    ? UiText.Colored(UiColors.PositiveStatusHex, expert.Name)
                    : UiStyle.Secondary($"brak: {ExpertNames(state, hazard)}")));
            }
            return string.Join(", ", parts);
        }

        // Treść komórki mapy (krótko; szczegóły w podpowiedzi).
        public static string SectorCell(GameState state, Sector sector, Expedition expedition)
        {
            string marker = expedition != null && expedition.Target == sector.Position ? "\n<b>wyprawa</b>" : "";
            if (sector.IsBase)
                return "<b>Baza</b>" + marker;
            string label = UiText.Colored(UiColors.MutedHex, $"<size=80%>{sector.Label}</size>");
            string location = LocationShort(sector);
            if (location != null)
                return $"{label}\n<b>{location}</b>{marker}";
            if (!sector.IsKnown)
            {
                bool frontier = LabyrinthRules.IsFrontier(state.Labyrinth, sector);
                string possible = UiClueText.PossibleMarks(state, UiClueText.PossibleGoals(state, sector));
                if (possible.Length > 0)
                    return $"{label}{(frontier ? " <b>?</b>" : "")}\n{possible}{marker}";
                return frontier ? $"{label}\n<size=150%>?</size>{marker}" : "";
            }
            string landmark = sector.Landmark != Landmark.None ? $"\n<b>{ClueWords.Name(sector.Landmark)}</b>" : "";
            string loot = sector.LootRemaining > 0
                ? UiText.Amount(sector.LootRemaining, sector.LootResource)
                : UiText.Colored(UiColors.MutedHex, "pusto");
            return $"{label} {ThreatMarks(sector.Threat)}\n{loot}{landmark}{marker}";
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
            if (sector.IsKnown && sector.Landmark != Landmark.None)
                b.AppendLine($"<b>{ClueWords.Name(sector.Landmark)}</b>: punkt orientacyjny, od niego mierza wskazowki.");
            List<SectorLocation> possible = UiClueText.PossibleGoals(state, sector);
            if (possible.Count > 0)
                b.AppendLine(UiClueText.PossibleTooltip(possible));
            string locationName = LocationName(state, sector);
            if (locationName != null)
                b.AppendLine($"<b>{locationName}</b>: {LocationDescription(state, sector)}");
            int? path = LabyrinthRules.KnownPathLength(state.Labyrinth, sector.Position);
            if (!sector.IsKnown)
            {
                if (path.HasValue)
                {
                    b.AppendLine($"Znana droga: {path} przejsc od bazy.");
                    AppendHazards(b, state, sector);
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
            AppendHazards(b, state, sector);
            b.Append(path.HasValue ? $"Znana droga: {path} przejsc od bazy." : "Brak znanej drogi.");
            return b.ToString();
        }

        private static void AppendHazards(StringBuilder b, GameState state, Sector sector)
        {
            string hazards = Hazards(state, sector);
            if (hazards.Length > 0)
                b.AppendLine($"Na pewno czeka: {hazards}");
        }

        private static string LocationDescription(GameState state, Sector sector)
        {
            if (sector.Location == SectorLocation.MechanismChamber)
                return sector.HasEscapeElement
                    ? "ekipa, ktora tu dotrze (mapowanie lub zbieranie), moze wyjac element ucieczki."
                    : "element ucieczki juz zabrany.";
            return EscapeRules.IsExitOpen(state)
                ? "wyslij tu cala osade (ucieczka): dotarcie konczy gre wygrana."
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
                case ExpeditionBlockReason.SettlementIncomplete: return "Ucieka cala osada: nikt nie zostaje.";
                case ExpeditionBlockReason.SettlementNotReady: return $"Osada czeka, az wszyscy beda mogli isc: {NotReadyText(state)}.";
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
                case ExpeditionBlockReason.EquipmentMissing: return "Tego wyposazenia nie ma juz w osadzie.";
                case ExpeditionBlockReason.TooFar: return "Za daleko: ekipa nie zdazy nawet z noclegiem.";
                case ExpeditionBlockReason.NotEnoughSupplies: return "Za malo zapasow w magazynie.";
                default: return "";
            }
        }

        // "Dawid (Rana), Ewa (Strach)": kto zatrzymuje ucieczkę i dlaczego.
        private static string NotReadyText(GameState state)
        {
            var parts = new List<string>();
            foreach (Resident resident in EscapeRules.NotReady(state))
                parts.Add($"{resident.Name} ({UnavailableReason(state, resident)})");
            return string.Join(", ", parts);
        }

        // Dlaczego osoba nie może iść, jednym słowem (kafelek ekipy, powód blokady ucieczki).
        public static string UnavailableReason(GameState state, Resident resident)
        {
            StatusDefinition blocking = ExpeditionRules.BlockingStatus(resident);
            return blocking != null ? blocking.Name
                : StressRules.IsAfraid(state.Config, resident) ? "Strach"
                : "na wyprawie";
        }

        // Dzień powrotu ekipy, a przy ucieczce dzień dotarcia do Wyjścia.
        private static string ArrivalName(MissionType mission)
        {
            return mission == MissionType.Escape ? "Dotarcie" : "Powrot";
        }

        // Ocena planu: najpierw to, od czego zależy decyzja (czas i zapas czasu, powrót, kości, łup, zapasy),
        // dużym drukiem w równych kolumnach; pod spodem drobnym druczkiem rozbicie czasu.
        public static string Estimate(GameState state, ExpeditionPlan plan, ExpeditionEstimate estimate)
        {
            var b = new StringBuilder();
            int limit = estimate.TimeLimit;
            int margin = limit - estimate.TotalTime;

            string marginText = margin < ThinMargin
                ? $"zapas {margin}: {UiText.Colored(UiColors.DangerHex, "zdarzenie grozi noclegiem")}"
                : UiStyle.Secondary($"zapas {margin} na zdarzenia");
            b.AppendLine(UiStyle.Row("Czas", $"{UiStyle.Key(estimate.TotalTime.ToString())} / {limit}   {marginText}"));

            string back = estimate.Days > 1
                ? $"dzien {estimate.ReturnDay} {UiStyle.Secondary($"(nocleg: {NightCost(state, plan)})")}"
                : $"dzien {estimate.ReturnDay} {UiStyle.Secondary("wieczorem")}";
            b.AppendLine(UiStyle.Row(ArrivalName(plan.Mission), back));

            if (estimate.EventsMax > 0)
            {
                string count = estimate.EventsMin == estimate.EventsMax ? $"{estimate.EventsMin}" : $"{estimate.EventsMin}-{estimate.EventsMax}";
                b.AppendLine(UiStyle.Row("Zdarzenia", $"{UiStyle.Key(count)} {HazardsForCrew(state, plan)}"));
            }
            string strained = StrainedMembers(state, plan);
            if (strained.Length > 0)
                b.AppendLine(UiStyle.Row("Ryzyko", $"{UiText.Colored(UiColors.DangerHex, strained)} " + UiStyle.Secondary("rana przy zagrozeniu bez swojej cechy")));
            if (HasClimax(state, plan) && estimate.CrewDice > 0)
                b.AppendLine(UiStyle.Row("Kosci", $"{UiStyle.Key(estimate.CrewDice.ToString())} "
                    + UiStyle.Secondary(plan.Mission == MissionType.Escape ? "na brame przed Wyjsciem" : "na mechanizm w Komorze")));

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

            if (plan.Mission == MissionType.Escape)
            {
                b.Append(UiStyle.Secondary($"Czas: dojscie {estimate.TravelTime}, bez powrotu."));
                return b.ToString();
            }
            string action = plan.Mission == MissionType.Mapping ? "mapowanie" : "przeszukanie";
            b.Append(UiStyle.Secondary($"Czas: dojscie {estimate.TravelTime} + {action} {estimate.ActionTime} + powrot {estimate.ReturnTime}."));
            return b.ToString();
        }

        // Kulminacja na kości, o której gracz już wie: brama ucieczki albo odkryta Komora z elementem.
        private static bool HasClimax(GameState state, ExpeditionPlan plan)
        {
            Sector target = state.Labyrinth.Get(plan.Target);
            return plan.Mission == MissionType.Escape
                || (EscapeRules.IsLocationVisible(target) && target.Location == SectorLocation.MechanismChamber && target.HasEscapeElement);
        }

        // Co kosztuje planowany nocleg: Zmęczenie i stres (w znanym groźnym sektorze większy).
        private static string NightCost(GameState state, ExpeditionPlan plan)
        {
            Sector target = state.Labyrinth.Get(plan.Target);
            int stress = target != null && target.IsKnown && StressRules.IsDangerousNight(state, plan.Target)
                ? state.Config.StressFromDangerousNight
                : state.Config.StressFromLabyrinthNight;
            return $"{UiText.Status(state.Content, StatusIds.Fatigue)}, {UiText.StressDelta(stress)}";
        }

        // Nagłówek planu: sektor dużo, pod nim drobno to, co o nim wiadomo.
        public static string TargetHeader(GameState state, Sector sector)
        {
            string locationName = LocationName(state, sector);
            string title = UiStyle.Key(locationName != null ? $"{locationName} {sector.Label}" : $"Sektor {sector.Label}");
            string details = StateName(sector.State);
            if (sector.IsKnown)
                details += $", zagrozenie {ThreatName(sector.Threat)}"
                    + (sector.LootRemaining > 0 ? $", do zebrania {sector.LootRemaining} {UiText.ResourceShort(sector.LootResource)}" : "");
            string hazards = Hazards(state, sector);
            return $"{title}\n{UiStyle.Secondary(details)}" + (hazards.Length > 0 ? $"\n{UiStyle.Secondary("Czeka: " + hazards)}" : "");
        }

        // Stan wyprawy, która już jest zaplanowana albo w drodze.
        // withProgress: false, gdy postęp pokazują paski (karta wyprawy).
        public static string ActiveExpedition(GameState state, Expedition expedition, bool withProgress = true)
        {
            string team = MemberNames(state, expedition);
            string mission = MissionName(expedition.Mission).ToLowerInvariant();
            bool escape = expedition.Mission == MissionType.Escape;
            string head = expedition.DepartureDay > state.CurrentDay
                ? (escape ? "Ucieczka zaplanowana" : "Wyprawa zaplanowana")
                : (escape ? "Osada w labiryncie" : "Ekipa w labiryncie");
            string when = expedition.DepartureDay > state.CurrentDay
                ? $"wyrusza rano dnia {expedition.DepartureDay}" : "w drodze";
            return $"{UiStyle.Key(head)}\n"
                + UiStyle.Row("Misja", $"{mission} {expedition.Target.Label}") + "\n"
                + UiStyle.Row("Ekipa", team) + "\n"
                + (expedition.EquipmentIds.Count > 0 ? UiStyle.Row("Sprzet", EquipmentNames(state, expedition.EquipmentIds)) + "\n" : "")
                + UiStyle.Row(ArrivalName(expedition.Mission), $"dzien {expedition.PlannedReturnDay} {UiStyle.Secondary($"wieczorem ({when})")}")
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
            return $"Ekipa: {MemberNames(state, expedition)} · {ArrivalName(expedition.Mission).ToLowerInvariant()} dzien {expedition.PlannedReturnDay} wieczorem{when}";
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
            return ExpeditionRules.TimeBudget(state.Config, expedition);
        }

        // Opcja w oknie decyzji: nazwa i wymaganie, pod spodem pewny skutek.
        public static string OptionLabel(GameState state, Expedition expedition, ExpeditionOptionDefinition option)
        {
            return $"<b>{option.Label}</b>   {UiText.Colored(UiColors.MutedHex, OptionNeeds(state, expedition, option))}\n"
                + EffectText(state, expedition, option.Effect);
        }

        // Czym się płaci: "suma 24+ (Saper -6)", "osoba +20% (Zwinny bez stresu)", "tylko Saper, bez stresu", "zuzywa: Lina".
        public static string OptionNeeds(GameState state, Expedition expedition, ExpeditionOptionDefinition option)
        {
            var parts = new List<string>();
            if (option.MinCrew > 0)
                parts.Add($"ekipa {option.MinCrew}+");
            if (option.EquipmentId != null)
                parts.Add($"zuzywa: {EquipmentName(state, option.EquipmentId)}");
            if (option.ExpertOnly)
                parts.Add($"tylko {TraitName(state, option.TraitId)}, bez stresu");
            else if (option.NeedsMember)
                parts.Add($"osoba {UiText.StressDelta(option.Stress)}"
                    + (option.TraitId != null ? $" ({TraitName(state, option.TraitId)} bez stresu)" : ""));
            DiceRequirement dice = ExpeditionDiceRules.Requirement(state, expedition, option);
            if (dice.Kind != DiceRequirementKind.None)
                parts.Add(RequirementText(dice) + (ExpeditionDiceRules.HasTraitRelief(state, expedition, option)
                    ? $" ({TraitName(state, option.TraitId)} -{option.TraitPips})" : ""));
            return string.Join(", ", parts);
        }

        private static string EquipmentName(GameState state, string id)
        {
            EquipmentDefinition item = state.Content.FindEquipment(id);
            return item != null ? item.Name : id;
        }

        public static string RequirementText(DiceRequirement requirement)
        {
            switch (requirement.Kind)
            {
                case DiceRequirementKind.Single: return $"kosc {requirement.Value}+";
                case DiceRequirementKind.Sum: return $"suma {requirement.Value}+";
                case DiceRequirementKind.Pair: return requirement.Value > 1 ? $"para {requirement.Value}+" : "para";
                default: return "bez kosci";
            }
        }

        // Skutek opcji w kilku słowach. Czerwone tylko to, co zagraża ludziom albo kończy się nocą.
        public static string EffectText(GameState state, Expedition expedition, ExpeditionEffect effect)
        {
            var parts = new List<string>();
            string time = TimeText(state, expedition, effect);
            if (time.Length > 0)
                parts.Add(time);
            if (effect.TakesElement)
                parts.Add("<b>element ucieczki</b>");
            if (effect.GivesClue)
                parts.Add("wskazowka o Komorze lub Wyjsciu");
            if (effect.BonusLootPercent != 0)
                parts.Add($"+{effect.BonusLootPercent}% lupu");
            if (effect.FindResource.HasValue && effect.FindAmount > 0)
                parts.Add("+" + UiText.Amount(effect.FindAmount, effect.FindResource.Value));
            if (effect.WoundsMember)
                parts.Add(UiText.Colored(UiColors.DangerHex, "ktos zostanie ranny"));
            if (effect.WorsensWound)
                parts.Add(UiText.Colored(UiColors.DangerHex, "rana stanie sie ciezka"));
            if (effect.TurnBack)
                parts.Add("misja przerwana");
            return parts.Count > 0 ? string.Join(" · ", parts) : "bez straty czasu";
        }

        // Czego jeszcze brakuje na opcji albo co kosztuje wybraną osobę; puste, gdy można zatwierdzić od razu.
        public static string OptionStatus(GameState state, ExpeditionEventDefinition pending, ExpeditionOptionDefinition option, DiceRequirement requirement,
            IReadOnlyList<int> values, Resident actor, ExpeditionChoiceBlockReason possible)
        {
            switch (possible)
            {
                case ExpeditionChoiceBlockReason.CrewTooSmall: return $"potrzeba {option.MinCrew} osob";
                case ExpeditionChoiceBlockReason.EquipmentMissing: return $"brak: {EquipmentName(state, option.EquipmentId)}";
                case ExpeditionChoiceBlockReason.NobodyCanDoIt:
                    return option.ExpertOnly ? $"brak: {TraitName(state, option.TraitId)}" : "nikt wolny";
            }
            if (option.NeedsMember)
            {
                if (actor == null)
                    return "";
                int stress = ExpeditionEventRules.StressFor(option, actor);
                if (ExpeditionEventRules.WoundsActor(state, pending, option, actor))
                    return $"{UiText.StressDelta(stress)}, {UiText.Colored(UiColors.DangerHex, "rana")}";
                return stress > 0 ? UiText.StressDelta(stress) : UiText.Colored(UiColors.PositiveStatusHex, "bez stresu");
            }
            if (requirement.Kind == DiceRequirementKind.None)
                return "";
            if (values == null || values.Count == 0)
                return possible == ExpeditionChoiceBlockReason.None ? "" : "za slabe kosci w puli";
            if (requirement.IsMetBy(values))
                return "wystarczy";
            if (requirement.Kind == DiceRequirementKind.Pair)
                return "brakuje drugiej takiej samej";
            int sum = 0;
            foreach (int value in values)
                sum += value;
            return $"brakuje {requirement.Value - sum}";
        }

        // "Pula ekipy" z liczbą wolnych kości.
        public static string PoolLabel(ExpeditionDicePool pool)
        {
            return $"<b>Pula ekipy</b>\n{UiStyle.Secondary($"wolne {pool.FreeCount} z {pool.Dice.Count}")}";
        }

        // Osoby z ekipy w oknie decyzji: kto może się zająć zdarzeniem.
        public const string CrewLabel = "<b>Ekipa</b>\n<size=80%>kto sie tym zajmie?</size>";

        // Osoba na żetonie: imię i stres, pod spodem cecha labiryntowa, a przy zagrożeniu ostrzeżenie, że odniesie ranę.
        public static string PersonToken(GameState state, Expedition expedition, Resident resident)
        {
            TraitDefinition trait = resident.TraitOf(TraitKind.Labyrinth);
            return $"<b>{resident.Name}</b> {UiText.StressCompact(state.Config, resident.Stress)}\n{UiStyle.Secondary(trait != null ? trait.Name : "")}"
                + (RisksWound(state, expedition, resident) ? " " + UiText.Colored(UiColors.DangerHex, "rana") : "");
        }

        // Czy w czekającym zdarzeniu jest opcja, którą ta osoba przypłaci raną.
        private static bool RisksWound(GameState state, Expedition expedition, Resident resident)
        {
            ExpeditionEventDefinition pending = expedition.PendingEvent?.Definition;
            if (pending == null)
                return false;
            foreach (ExpeditionOptionDefinition option in pending.Options)
            {
                if (ExpeditionEventRules.AbleMembers(state, expedition, option).Contains(resident)
                    && ExpeditionEventRules.WoundsActor(state, pending, option, resident))
                    return true;
            }
            return false;
        }

        public static string PersonTooltip(GameState state, Expedition expedition, Resident resident)
        {
            string note = expedition.HasActed(resident.Id)
                ? "Ta osoba zajmowala sie juz zdarzeniem na tej wyprawie.\n"
                : expedition.PendingEvent.SubjectId == resident.Id ? "Tej osobie trzeba pomoc.\n"
                : RisksWound(state, expedition, resident)
                    ? UiText.Colored(UiColors.DangerHex, "Nie w formie: rana przy zagrozeniu bez swojej cechy.") + "\n" : "";
            return note + UiTooltips.Resident(state, resident);
        }

        // "czas misji +4", "rozwiazuje jedno zdarzenie", "+50% lupu".
        public static string EquipmentEffect(EquipmentDefinition item)
        {
            var parts = new List<string>();
            if (item.ExtraTime > 0)
                parts.Add($"czas misji +{item.ExtraTime}");
            if (item.UsedInEvents)
                parts.Add(item.ComesBackUnused ? "rozwiazuje jedno zdarzenie, nieuzyta wraca" : "rozwiazuje jedno zdarzenie");
            if (item.LootPercent > 0)
                parts.Add($"+{item.LootPercent}% lupu");
            return string.Join(", ", parts);
        }

        private static string TraitName(GameState state, string traitId)
        {
            TraitDefinition trait = state.Content.FindTrait(traitId);
            return trait != null ? trait.Name : traitId;
        }

        // Nagłówek okna decyzji: "Wyprawa do B2 · zdarzenie 2 z 3", a przy Komorze i bramie "kulminacja".
        public static string DecisionHeader(Expedition expedition)
        {
            (int done, int waiting, int ahead) = EventCounts(expedition);
            string step = expedition.PendingEvent != null && expedition.PendingEvent.Definition.UsesDice
                ? "kulminacja"
                : $"zdarzenie {done + waiting} z {done + waiting + ahead}";
            return $"{(expedition.Mission == MissionType.Escape ? "Ucieczka" : "Wyprawa")} do {expedition.Target.Label} · {step}";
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

        // Podpowiedź opcji: komentarz do niej i co się stanie. Kto ucierpi, okaże się dopiero po wyborze.
        public static string OptionTooltip(GameState state, Expedition expedition, ExpeditionOptionDefinition option)
        {
            var b = new StringBuilder();
            string needs = OptionNeeds(state, expedition, option);
            b.AppendLine($"<b>{option.Label}</b>" + (needs.Length > 0 ? $" ({needs})" : ""));
            if (option.Hint.Length > 0)
                b.AppendLine(option.Hint);
            b.Append("Skutek: " + EffectText(state, expedition, option.Effect));
            return b.ToString();
        }

        // Co już się wydarzyło w tej wyprawie, po linii na zdarzenie.
        public static string History(Expedition expedition)
        {
            var lines = new List<string>();
            foreach (ExpeditionEventInstance instance in expedition.Events)
            {
                if (!instance.IsResolved)
                    continue;
                string outcome = instance.WoundedId.HasValue
                    ? UiText.Colored(UiColors.DangerHex, instance.Outcome)
                    : instance.Outcome;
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
                lines.Add(head + "<b>cala osada dotarla do Wyjscia. Ucieczka!</b>");
            else if (result.TurnedBack)
                lines.Add(head + "misja przerwana, ekipa zawrocila");
            else if (result.Mapped)
            {
                Sector sector = state.Labyrinth.Get(expedition.Target);
                lines.Add(head + $"sektor zmapowany, zagrozenie {ThreatName(sector.Threat)}, "
                    + $"do zebrania {UiText.Amount(sector.LootRemaining, sector.LootResource)}");
                if (sector.Landmark != Landmark.None)
                {
                    Clue clue = state.Clues.Find(c => c.FromLandmark && c.Day == expedition.ReturnDay);
                    lines.Add($"<b>{ClueWords.Name(sector.Landmark)}</b>: {ClueWords.Sentence(state.Labyrinth, clue)}");
                }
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
            var used = new List<string>(expedition.EquipmentIds);
            used.RemoveAll(id => state.Content.FindEquipment(id) is EquipmentDefinition item && item.ComesBackUnused && !expedition.HasUsed(id));
            if (used.Count > 0)
                lines.Add(UiText.Colored(UiColors.MutedHex, "Zuzyte wyposazenie: ") + EquipmentNames(state, used));
            if (expedition.ReturnDay > expedition.PlannedReturnDay)
                lines.Add("Powrot po nieplanowanym noclegu.");
            if (result.FoundEscapeElement)
                lines.Add($"<b>Zdobyto element ucieczki</b> ({state.EscapeElementsFound}/{state.Config.EscapeElementsRequired})"
                    + (EscapeRules.IsExitOpen(state) ? ": otworzylo sie Wyjscie" + (EscapeRules.CanPlanEscape(state) ? "." : ", trzeba je znalezc.") : "."));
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
            return expedition.Mission == MissionType.Escape
                ? $"ucieczka do {expedition.Target.Label}"
                : $"na wyprawie {expedition.Target.Label}, wraca dnia {expedition.ReturnDay}";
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

        public static string EquipmentNames(GameState state, IEnumerable<string> equipmentIds)
        {
            var names = new List<string>();
            foreach (string id in equipmentIds)
            {
                EquipmentDefinition item = state.Content.FindEquipment(id);
                if (item != null)
                    names.Add(item.Name);
            }
            return string.Join(", ", names);
        }
    }
}
