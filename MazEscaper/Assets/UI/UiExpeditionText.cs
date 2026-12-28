using System.Collections.Generic;
using System.Text;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: teksty labiryntu i wypraw (podpowiedzi, stan wyprawy, decyzje, raport); ocena planu: UiExpeditionPlanText, mapa: UiMapText.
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
                case ThreatLevel.Medium: return "średnie";
                default: return "wysokie";
            }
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
            return EscapeRules.IsExitOpen(state) ? "Wyjście" : "Wyjście (zamknięte)";
        }

        public static string StateName(SectorState state)
        {
            switch (state)
            {
                case SectorState.Unknown: return "nieznana";
                case SectorState.Mapped: return "zmapowana";
                default: return "przeszukana";
            }
        }

        // Zapowiedziane zagrożenia sektora i co sobie z nimi radzi (cecha, przedmioty): "Pulapka (Saper, Lina)".
        public static string Hazards(GameState state, Sector sector)
        {
            var parts = new List<string>();
            foreach (ExpeditionEventDefinition hazard in HazardRules.Of(state.Content, sector))
                parts.Add($"<b>{hazard.Name}</b> ({Answers(state, hazard)})");
            return string.Join(", ", parts);
        }

        // Cecha i przedmioty, które rozwiązują zagrożenie bez strat: "Saper, Lina".
        private static string Answers(GameState state, ExpeditionEventDefinition definition)
        {
            var names = new List<string> { ExpertNames(state, definition) };
            foreach (EquipmentDefinition item in state.Content.Equipment)
            {
                if (IsAnsweredBy(definition, item.Id))
                    names.Add(item.Name);
            }
            return string.Join(", ", names);
        }

        internal static bool IsAnsweredBy(ExpeditionEventDefinition definition, string equipmentId)
        {
            foreach (ExpeditionOptionDefinition option in definition.Options)
            {
                if (option.AcceptsEquipment(equipmentId))
                    return true;
            }
            return false;
        }

        internal static string ExpertNames(GameState state, ExpeditionEventDefinition definition)
        {
            return string.Join(", ", HazardRules.ExpertTraitIds(definition).ConvertAll(id => TraitName(state, id)));
        }

        public static string SectorTooltip(GameState state, Sector sector)
        {
            var b = new StringBuilder();
            if (sector.IsBase)
            {
                b.AppendLine("<b>Osada</b>");
                b.Append(UiText.Colored(UiColors.MutedHex, "Stąd wyruszają wyprawy. Widać tylko przejścia ze znanych stref."));
                return b.ToString();
            }

            b.AppendLine($"<b>Strefa {sector.Label}</b> ({StateName(sector.State)}{(sector.IsLarge ? ", duża" : "")})");
            if (sector.IsKnown && sector.Landmark != Landmark.None)
                b.AppendLine($"<b>{ClueWords.Name(sector.Landmark)}</b>: punkt orientacyjny, od niego mierzą wskazówki.");
            List<SectorLocation> possible = UiClueText.PossibleGoals(state, sector);
            if (possible.Count > 0)
                b.AppendLine(UiClueText.PossibleTooltip(possible));
            string locationName = LocationName(state, sector);
            if (locationName != null)
                b.AppendLine($"<b>{locationName}</b>: {LocationDescription(state, sector)}");
            int? path = LabyrinthRules.KnownPathLength(state.Labyrinth, sector.Id);
            if (!sector.IsKnown)
            {
                if (path.HasValue)
                {
                    b.AppendLine($"Znana droga: {path} przejść od osady.");
                    AppendHazards(b, state, sector);
                    if (sector.IsScouted)
                        b.AppendLine($"Z Lunety widać: {Loot(state, sector)}");
                    b.Append(UiText.Colored(UiColors.MutedHex, sector.IsScouted
                        ? "Zagrożenie nieznane: wyślij mapowanie." : "Zagrożenie i surowiec nieznane: wyślij mapowanie."));
                }
                else
                {
                    b.Append(UiText.Colored(UiColors.MutedHex, "Brak znanej drogi: najpierw zmapuj strefę obok."));
                }
                return b.ToString();
            }

            b.AppendLine($"Zagrożenie: {UiText.Colored(UiColors.DangerHex, ThreatName(sector.Threat))}");
            b.AppendLine(sector.LootRemaining > 0
                ? $"Do zebrania: {Loot(state, sector)}"
                : "Do zebrania: nic (przeszukana do końca)");
            AppendHazards(b, state, sector);
            b.Append(path.HasValue ? $"Znana droga: {path} przejść od osady." : "Brak znanej drogi.");
            return b.ToString();
        }

        // Łup sektora: surowiec z liczbą albo nazwy części.
        internal static string Loot(GameState state, Sector sector)
        {
            return sector.LootResource == ResourceType.Parts && sector.PartIds.Count > 0
                ? $"{UiText.Resource(ResourceType.Parts, "części")}: {UiWorkshopText.PartNames(state.Content, sector.PartIds)}"
                : UiText.Amount(sector.LootRemaining, sector.LootResource);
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
                    ? "ekipa, która tu dotrze (mapowanie lub zbieranie), może wyjąć element ucieczki."
                    : "element ucieczki już zabrany.";
            return EscapeRules.IsExitOpen(state)
                ? "wyślij tu całą osadę (ucieczka): dotarcie kończy grę wygraną."
                : $"otworzy się po zebraniu elementów ucieczki ({state.EscapeElementsFound}/{state.Config.EscapeElementsRequired}).";
        }

        public static string BlockReasonText(GameState state, ExpeditionBlockReason reason)
        {
            GameConfig config = state.Config;
            switch (reason)
            {
                case ExpeditionBlockReason.GameOver: return "Gra skończona.";
                case ExpeditionBlockReason.NotAnExit: return "Ucieczka prowadzi tylko do Wyjścia.";
                case ExpeditionBlockReason.ExitClosed: return "Wyjście jest zamknięte: najpierw element ucieczki z Komory mechanizmu.";
                case ExpeditionBlockReason.SettlementIncomplete: return "Ucieka cała osada: nikt nie zostaje.";
                case ExpeditionBlockReason.SettlementNotReady: return $"Osada czeka, aż wszyscy będą mogli iść: {NotReadyText(state)}.";
                case ExpeditionBlockReason.NotEveningPhase: return "Wyprawy planuje się wieczorem (ekipa wyrusza rano).";
                case ExpeditionBlockReason.TooManyExpeditions: return "Jedna wyprawa naraz: poczekaj na powrót ekipy.";
                case ExpeditionBlockReason.UnknownTarget: return "Wybierz strefę na mapie.";
                case ExpeditionBlockReason.TargetIsBase: return "To osada: wybierz strefę labiryntu.";
                case ExpeditionBlockReason.TargetUnreachable: return "Brak znanej drogi: najpierw zmapuj strefę obok.";
                case ExpeditionBlockReason.AlreadyMapped: return "Strefa jest już zmapowana.";
                case ExpeditionBlockReason.NotMappedYet: return "Najpierw trzeba zmapować strefę.";
                case ExpeditionBlockReason.NoLootLeft: return "Strefa przeszukana do końca: nie ma tu już łupu.";
                case ExpeditionBlockReason.TooFewMembers: return $"Wybierz ekipę: co najmniej {config.MinCrewSize} osoby.";
                case ExpeditionBlockReason.TooManyMembers: return $"Ekipa: najwyżej {config.MaxCrewSize} osoby.";
                case ExpeditionBlockReason.MemberUnavailable: return "Ktoś z ekipy nie może iść.";
                case ExpeditionBlockReason.EquipmentMissing: return "Tego przedmiotu nie ma już w osadzie.";
                case ExpeditionBlockReason.EquipmentRepeated: return "Najwyżej jeden przedmiot tego samego rodzaju.";
                case ExpeditionBlockReason.TooMuchEquipment: return "Za dużo przedmiotów: tyle, ile osób w ekipie (z Paskiem nie zajmuje miejsca).";
                case ExpeditionBlockReason.TooFar: return "Za daleko: ekipa nie zdąży nawet z noclegiem.";
                case ExpeditionBlockReason.NotEnoughSupplies: return "Za mało zapasów w magazynie.";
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
        internal static string ArrivalName(MissionType mission)
        {
            return mission == MissionType.Escape ? "Dotarcie" : "Powrót";
        }

        // Szkło: nazwy wszystkich niespodzianek, które ekipa jeszcze spotka.
        public static List<string> Foreseen(Expedition expedition)
        {
            var names = new List<string>();
            if (!EquipmentRules.RevealsSurprises(expedition.Items))
                return names;
            foreach (ExpeditionEventInstance instance in expedition.Events)
            {
                if (!instance.IsResolved && instance.Definition.Kind == ExpeditionEventKind.Random && !HazardRules.IsHazard(instance.Definition))
                    names.Add(instance.Definition.Name);
            }
            foreach (ExpeditionEventDefinition definition in expedition.Foreseen)
                names.Add(definition.Name);
            return names;
        }

        // ---------- zdarzenia w trakcie wyprawy ----------

        public static string WithName(GameState state, string text, int? residentId)
        {
            Resident resident = residentId.HasValue ? AssignmentRules.FindResident(state, residentId.Value) : null;
            return text.Replace(ExpeditionEventSystem.NamePlaceholder, resident != null ? $"<b>{resident.Name}</b>" : "ktoś z ekipy");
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
                parts.Add("<b>1 czeka na decyzję</b>");
            if (ahead > 0)
                parts.Add($"{ahead} przed ekipą");
            return parts.Count > 0 ? string.Join(" · ", parts) : "bez zdarzeń";
        }

        // "Ekipa: Dawid, Ewa · powrot dzien 10 wieczorem" (zaplanowana: "· wyrusza rano dnia 9").
        public static string CrewLine(GameState state, Expedition expedition)
        {
            string when = expedition.DepartureDay > state.CurrentDay
                ? $" · wyrusza rano dnia {expedition.DepartureDay}"
                : "";
            return $"Ekipa: {MemberNames(state, expedition)} · {ArrivalName(expedition.Mission).ToLowerInvariant()} dzień {expedition.PlannedReturnDay} wieczorem{when}";
        }

        // Czas misji do paska: zużyty, budżet (do zmroku).
        public static (int spent, int budget) MissionTime(GameState state, Expedition expedition)
        {
            return (expedition.TimeSpent, TimeBudget(state, expedition));
        }

        private static int TimeBudget(GameState state, Expedition expedition)
        {
            return ExpeditionRules.TimeBudget(state.Config, expedition);
        }

        // Opcja w oknie decyzji: nazwa, pod spodem pewny skutek i czym się płaci. status: to samo po wybraniu osoby albo kości
        // (OptionStatus), więc zastępuje ogólne wymaganie.
        public static string OptionLabel(GameState state, Expedition expedition, ExpeditionOptionDefinition option, string status = "")
        {
            string price = status.Length > 0 ? status : UiText.Colored(UiColors.MutedHex, OptionNeeds(state, expedition, option));
            string effect = EffectText(state, expedition, option.Effect);
            bool free = status.Length == 0 && OptionNeeds(state, expedition, option).Length == 0;
            return $"<b>{OptionName(state, expedition, option)}</b>\n" + UiStyle.Secondary(free ? effect : $"{effect} · {price}");
        }

        // Nazwa opcji; w Skrytce rzemieślnika z nazwą schematu, który daje.
        private static string OptionName(GameState state, Expedition expedition, ExpeditionOptionDefinition option)
        {
            return SchematicRules.Fill(state.Content, option.Label, expedition.PendingEvent?.SchematicFor(option.Effect));
        }

        // Czym się płaci: "suma 24+ (Saper -6)", "osoba +20% (Zwinny bez stresu)", "tylko Saper, bez stresu", "Lina, -1 uzycie".
        public static string OptionNeeds(GameState state, Expedition expedition, ExpeditionOptionDefinition option)
        {
            var parts = new List<string>();
            if (option.MinCrew > 0)
                parts.Add($"ekipa {option.MinCrew}+");
            if (option.NeedsEquipment)
                parts.Add(EquipmentNeed(state, expedition, option));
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

        // Czym ekipa to zrobi i co za to straci; gdy nie ma czym, co by się nadało.
        private static string EquipmentNeed(GameState state, Expedition expedition, ExpeditionOptionDefinition option)
        {
            EquipmentSolution solution = EquipmentRules.Solver(expedition, option);
            if (solution == null)
                return AcceptedEquipment(state, option);
            string name = solution.ByUpgrade ? UiWorkshopText.ItemName(solution.Item) : solution.Item.Name;
            return solution.Item.Definition.WorksWholeExpedition ? $"{name}, raz na wyprawę" : $"{name}, -1 użycie";
        }

        private static string AcceptedEquipment(GameState state, ExpeditionOptionDefinition option)
        {
            var names = new List<string>();
            foreach (string id in option.EquipmentIds)
                names.Add(state.Content.FindEquipment(id).Name);
            if (option.UpgradePartId != null)
                names.Add($"przedmiot + {UiWorkshopText.PartName(state.Content, option.UpgradePartId)}");
            return string.Join(" / ", names);
        }

        public static string RequirementText(DiceRequirement requirement)
        {
            switch (requirement.Kind)
            {
                case DiceRequirementKind.Single: return $"kość {requirement.Value}+";
                case DiceRequirementKind.Sum: return $"suma {requirement.Value}+";
                case DiceRequirementKind.Pair: return requirement.Value > 1 ? $"para {requirement.Value}+" : "para";
                default: return "bez kości";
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
                parts.Add("wskazówka o Komorze lub Wyjściu");
            if (effect.BonusLootPercent != 0)
                parts.Add($"+{effect.BonusLootPercent}% łupu");
            if (effect.FindResource.HasValue && effect.FindAmount > 0)
                parts.Add("+" + UiText.Amount(effect.FindAmount, effect.FindResource.Value));
            if (effect.FindParts > 0)
                parts.Add($"+{effect.FindParts} losowa {UiText.Resource(ResourceType.Parts, "część")}");
            Schematic schematic = expedition.PendingEvent?.SchematicFor(effect);
            if (schematic != null)
                parts.Add(UiWorkshopText.SchematicEffect(state, schematic));
            EquipmentItem shield = EquipmentRules.WoundShield(expedition.Items);
            if (effect.WoundsMember)
                parts.Add(shield != null ? $"{shield.Name} zatrzymają ranę" : UiText.Colored(UiColors.DangerHex, "ktoś zostanie ranny"));
            if (effect.WorsensWound)
                parts.Add(UiText.Colored(UiColors.DangerHex, "rana stanie się ciężka"));
            if (effect.TurnBack)
                parts.Add("misja przerwana");
            return parts.Count > 0 ? string.Join(" · ", parts) : "bez straty czasu";
        }

        // Czego jeszcze brakuje na opcji albo co kosztuje wybraną osobę; puste, gdy można zatwierdzić od razu.
        public static string OptionStatus(GameState state, Expedition expedition, ExpeditionOptionDefinition option, DiceRequirement requirement,
            IReadOnlyList<int> values, Resident actor, ExpeditionChoiceBlockReason possible)
        {
            switch (possible)
            {
                case ExpeditionChoiceBlockReason.CrewTooSmall: return $"potrzeba {option.MinCrew} osób";
                case ExpeditionChoiceBlockReason.EquipmentMissing: return "brak przedmiotu";
                case ExpeditionChoiceBlockReason.NobodyCanDoIt:
                    return option.ExpertOnly ? $"brak: {TraitName(state, option.TraitId)}" : "nikt wolny";
            }
            if (option.NeedsMember)
            {
                if (actor == null)
                    return "";
                int stress = ExpeditionEventRules.StressFor(option, actor);
                if (ExpeditionEventRules.WoundsActor(state, expedition.PendingEvent.Definition, option, actor))
                {
                    EquipmentItem shield = EquipmentRules.WoundShield(expedition.Items);
                    return $"{UiText.StressDelta(stress)}, "
                        + (shield != null ? $"{shield.Name}: -1 użycie" : UiText.Colored(UiColors.DangerHex, "rana"));
                }
                return stress > 0 ? UiText.StressDelta(stress) : UiText.Colored(UiColors.PositiveStatusHex, "bez stresu");
            }
            if (requirement.Kind == DiceRequirementKind.None)
                return "";
            if (values == null || values.Count == 0)
                return possible == ExpeditionChoiceBlockReason.None ? "" : "za słabe kości w puli";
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
        // Imię na tabliczce nad postacią, a przy zagrożeniu ostrzeżenie, że odniesie ranę.
        public static string PersonToken(GameState state, Expedition expedition, Resident resident)
        {
            return resident.Name + (RisksWound(state, expedition, resident) ? " " + UiText.Colored(UiColors.DangerHex, "rana") : "");
        }

        // Czy w czekającym zdarzeniu jest opcja, którą ta osoba przypłaci raną.
        private static bool RisksWound(GameState state, Expedition expedition, Resident resident)
        {
            ExpeditionEventDefinition pending = expedition.PendingEvent?.Definition;
            if (pending == null || EquipmentRules.WoundShield(expedition.Items) != null)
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
                ? "Ta osoba zajmowała się już zdarzeniem na tej wyprawie.\n"
                : expedition.PendingEvent.SubjectId == resident.Id ? "Tej osobie trzeba pomóc.\n"
                : RisksWound(state, expedition, resident)
                    ? UiText.Colored(UiColors.DangerHex, "Nie w formie: rana przy zagrożeniu bez swojej cechy.") + "\n" : "";
            return note + UiTooltips.Resident(state, resident);
        }

        // ", ale pierwsza zatrzymaja Ochraniacze" albo puste, gdy ekipa ich nie bierze.
        internal static string ShieldNote(IEnumerable<EquipmentItem> items)
        {
            EquipmentItem shield = EquipmentRules.WoundShield(items);
            return shield != null ? $" (pierwszą zatrzymają {shield.Name})" : "";
        }

        private static string TraitName(GameState state, string traitId)
        {
            TraitDefinition trait = state.Content.FindTrait(traitId);
            return trait != null ? trait.Name : traitId;
        }

        // Pasek informacji w oknie decyzji: "Czas misji 6 z 10".
        public static string MissionInfo(GameState state, Expedition expedition)
        {
            (int spent, int budget) = MissionTime(state, expedition);
            string night = spent <= budget ? "" : "   " + UiText.Colored(UiColors.DangerHex, "już po zmroku");
            return $"{UiStyle.Secondary("Czas misji")}  <b>{spent} z {budget}</b>{night}";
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
            b.AppendLine($"<b>{OptionName(state, expedition, option)}</b>" + (needs.Length > 0 ? $" ({needs})" : ""));
            if (option.Hint.Length > 0)
                b.AppendLine(option.Hint);
            b.Append("Skutek: " + EffectText(state, expedition, option.Effect));
            return b.ToString();
        }

        // Co już się wydarzyło w tej wyprawie, po linii na zdarzenie.
        public static string History(GameState state, Expedition expedition)
        {
            var lines = new List<string>();
            foreach (ExpeditionEventInstance instance in expedition.Events)
            {
                if (!instance.IsResolved)
                    continue;
                string outcome = instance.WoundedId.HasValue
                    ? UiText.Colored(UiColors.DangerHex, instance.Outcome)
                    : instance.Outcome;
                lines.Add($"<b>{instance.Definition.Name}</b>: {SchematicRules.Fill(state.Content, instance.Chosen.Label.ToLowerInvariant(), instance.SchematicFor(instance.Chosen.Effect))}. {outcome}");
            }
            return string.Join("\n", lines);
        }

        public static string Result(GameState state, Expedition expedition)
        {
            ExpeditionResult result = expedition.Result;
            var lines = new List<string>();
            string head = $"<b>Wyprawa {state.Labyrinth.LabelOf(expedition.Target)}</b> ({MemberNames(state, expedition)}): ";
            if (result.Lost)
            {
                lines.Add(head + UiText.Colored(UiColors.DangerHex, "nikt nie wrócił"));
                return string.Join("\n", lines);
            }
            if (result.Escaped)
                lines.Add(head + "<b>cała osada dotarła do Wyjścia. Ucieczka!</b>");
            else if (result.TurnedBack)
                lines.Add(head + "misja przerwana, ekipa zawróciła");
            else if (result.Mapped)
            {
                Sector sector = state.Labyrinth.Get(expedition.Target);
                lines.Add(head + $"strefa zmapowana, zagrożenie {ThreatName(sector.Threat)}, "
                    + (sector.LootRemaining > 0 ? $"do zebrania {Loot(state, sector)}" : "nic więcej do zebrania"));
                foreach (PositionDefinition position in state.Content.Positions)
                {
                    if (result.DepositGain > 0 && position.HasDeposit && position.Resource == result.LootResource)
                        lines.Add($"{position.Name}: złoże {UiText.Bonus("+" + result.DepositGain)}, zostało {state.Deposits.Left(position.Id)}");
                }
                if (sector.Landmark != Landmark.None)
                {
                    Clue clue = state.Clues.Find(c => c.FromLandmark && c.Day == expedition.ReturnDay);
                    lines.Add($"<b>{ClueWords.Name(sector.Landmark)}</b>: {ClueWords.Sentence(state.Labyrinth, clue)}");
                }
            }
            else if (result.LootResource == ResourceType.Parts)
            {
                lines.Add(head + "strefa przeszukana");
            }
            else
            {
                string loot = $"przyniesiono {UiText.Amount(result.LootFound, result.LootResource)}";
                if (result.LootBonus > 0)
                    loot += UiStyle.Secondary($" (w tym {result.LootBonus} ze zdarzeń)");
                if (result.LootStored < result.LootFound)
                    loot += UiText.Colored(UiColors.DangerHex, $" (przepadło {result.LootFound - result.LootStored}: pełny magazyn)");
                lines.Add(head + loot);
            }
            if (result.PartIds.Count > 0)
                lines.Add($"{UiText.Resource(ResourceType.Parts, "Części")}: <b>{UiWorkshopText.PartNames(state.Content, result.PartIds)}</b>");
            foreach (Schematic schematic in result.Schematics)
                lines.Add($"Nowy schemat: <b>{SchematicRules.Name(state.Content, schematic)}</b> ({UiWorkshopText.SchematicEffect(state, schematic)})");
            AppendWornOut(lines, expedition);
            if (expedition.ReturnDay > expedition.PlannedReturnDay)
                lines.Add("Powrót po nieplanowanym noclegu.");
            if (result.FoundEscapeElement)
                lines.Add($"<b>Zdobyto element ucieczki</b> ({state.EscapeElementsFound}/{state.Config.EscapeElementsRequired})"
                    + (EscapeRules.IsExitOpen(state) ? ": otworzyło się Wyjście" + (EscapeRules.CanPlanEscape(state) ? "." : ", trzeba je znaleźć.") : "."));
            string history = History(state, expedition);
            if (history.Length > 0)
                lines.Add($"<size={UiStyle.SecondarySize}>{history}</size>");
            if (result.FoodReturned > 0 || result.WaterReturned > 0)
                lines.Add(UiText.Colored(UiColors.MutedHex, "Niezjedzone zapasy wróciły do magazynu: ")
                    + $"{UiText.Amount(result.FoodReturned, ResourceType.Food)}, {UiText.Amount(result.WaterReturned, ResourceType.Water)}");
            return string.Join("\n", lines);
        }

        private static void AppendWornOut(List<string> lines, Expedition expedition)
        {
            var names = new List<string>();
            foreach (EquipmentItem item in expedition.Items)
            {
                if (System.Linq.Enumerable.Contains(expedition.Result.WornOutItemIds, item.Id))
                    names.Add(item.ReturnPart != null ? $"{item.Name} (odzyskano: {item.ReturnPart.Name})" : item.Name);
            }
            if (names.Count > 0)
                lines.Add(UiText.Colored(UiColors.MutedHex, "Zużyte przedmioty: ") + string.Join(", ", names));
        }

        // Krótka linia pod imieniem w ekranie przydziału.
        public static string AwayLine(GameState state, Expedition expedition)
        {
            return expedition.Mission == MissionType.Escape
                ? $"ucieczka do {state.Labyrinth.LabelOf(expedition.Target)}"
                : $"na wyprawie {state.Labyrinth.LabelOf(expedition.Target)}, wraca dnia {expedition.ReturnDay}";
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
    }
}
