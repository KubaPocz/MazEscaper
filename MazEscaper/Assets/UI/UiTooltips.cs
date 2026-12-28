using System.Collections.Generic;
using System.Text;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: treść podpowiedzi (tooltipów) i krótkich opisów przy przydziale: co robi status,
    /// skąd kara kości, z czego jest produkcja, ryzyko, co da odpoczynek i co stanie się wieczorem.
    /// Zmienia: nic (składa tekst ze stanu gry i reguł Core).
    /// </summary>
    public static class UiTooltips
    {
        // ---------- Statusy ----------

        // Co status robi, np. "-1 kosc; nie moze pracowac: Uprawa".
        public static string StatusEffects(GameState state, StatusDefinition definition)
        {
            var parts = new List<string>();
            if (definition.DicePenalty > 0)
                parts.Add($"-{definition.DicePenalty} {DiceWord(definition.DicePenalty)}");
            if (definition.PipPenalty > 0)
                parts.Add($"-{definition.PipPenalty} oczko na kazdej kosci");
            if (definition.PipBonus > 0)
                parts.Add($"+{definition.PipBonus} oczko na swoim stanowisku");
            if (definition.Rerolls > 0)
                parts.Add($"{definition.Rerolls} przerzut kosci");
            if (definition.BlocksAllWork)
                parts.Add("nie moze pracowac (odpoczynek wolno)");
            if (definition.BlocksExpedition && !definition.BlocksAllWork)
                parts.Add("nie moze isc na wyprawe");
            if (definition.RequiresCare)
                parts.Add($"goi sie tylko pod opieka; {state.Config.UntreatedDeathDays} dni bez opieki = smierc");
            else if (definition.CareShortensDays > 0)
                parts.Add($"opieka skraca o {definition.CareShortensDays} dzien");
            foreach (string positionId in definition.BlockedPositionIds)
                parts.Add("nie moze pracowac: " + PositionName(state, positionId));
            if (definition.NegativeChancePercent != 0)
                parts.Add($"{Signed(definition.NegativeChancePercent)}% szansy na zle statusy z pracy");
            if (definition.CausesStatusId != null)
                parts.Add($"{definition.CausesChancePercent}% co wieczor na {UiText.Status(state.Content, definition.CausesStatusId)}");
            if (definition.BlocksWorkWithTarget)
                parts.Add("nie pracuje na jednym stanowisku z drugim klocacym sie");
            return parts.Count > 0 ? string.Join("; ", parts) : "bez efektu";
        }

        // ---------- Zasoby na górnym pasku i w stopce ----------

        private static readonly ResourceType[] StripOrder =
        {
            ResourceType.Food, ResourceType.Water, ResourceType.Wood, ResourceType.Stone, ResourceType.Medicine
        };

        private static ResourceForecast Forecast(GameState state, ResourceType type)
        {
            switch (type)
            {
                case ResourceType.Food: return ResourceForecastSystem.ForecastFood(state);
                case ResourceType.Water: return ResourceForecastSystem.ForecastWater(state);
                default: return null; // reszta nie ma dziennego zużycia
            }
        }

        // Ilość w kolorze zapasu: zwykła, żółta (na niewiele dni), czerwona (brak lub zaraz zabraknie).
        private static string Amount(GameState state, ResourceType type)
        {
            int amount = state.Storehouse.Get(type).CurrentAmount;
            ResourceForecast forecast = Forecast(state, type);
            string text = $"<b>{amount}</b>";
            if (forecast == null || forecast.Level == ForecastLevel.Green)
                return text;
            return UiText.Colored(forecast.Level == ForecastLevel.Red ? UiColors.DangerHex : UiColors.WarningHex, text);
        }

        // Pasek jak na planszy: "[ikonka] Zywnosc 96/150 · jutro 82   Drewno 14 · jutro 22   ...": ile jest i ile będzie jutro przy obecnym planie.
        // Szczegóły w podpowiedzi.
        public static string ResourceStrip(GameState state)
        {
            var parts = new List<string>();
            foreach (ResourceType type in StripOrder)
            {
                ResourceForecast forecast = Forecast(state, type);
                if (forecast == null)
                {
                    int balance = ResourceForecastSystem.MaterialBalance(state, type);
                    int tomorrow = System.Math.Min(state.Storehouse.Get(type).Capacity, state.Storehouse.Get(type).CurrentAmount + balance);
                    parts.Add($"{UiText.ResourceName(type)} {Amount(state, type)}{(balance != 0 ? Tomorrow(tomorrow) : "")}");
                    continue;
                }
                ResourceStore store = state.Storehouse.Get(type);
                parts.Add($"{UiText.Resource(type, UiText.ResourceName(type))} {Amount(state, type)}"
                    + UiText.Colored(UiColors.MutedHex, $"/{store.Capacity}") + Tomorrow(forecast.TomorrowAmount));
            }
            parts.Add($"{UiText.ResourceName(ResourceType.Parts)} <b>{state.Parts.Total}</b>");
            return string.Join("    ", parts);
        }

        private static string Tomorrow(int amount)
        {
            return UiText.Colored(UiColors.MutedHex, $" · jutro {amount}");
        }

        // Podpowiedź paska: zapas, pojemność, jutro rano, bilans dnia i na ile dni starczy.
        public static string ResourceDetails(GameState state)
        {
            var b = new StringBuilder();
            b.AppendLine("<b>Magazyn</b>");
            foreach (ResourceType type in StripOrder)
            {
                ResourceStore store = state.Storehouse.Get(type);
                string line = $"{UiText.Resource(type, UiText.ResourceName(type))}: {Amount(state, type)}/{store.Capacity}";
                ResourceForecast forecast = Forecast(state, type);
                if (forecast != null)
                {
                    string days = forecast.DaysToEmpty.HasValue
                        ? $"starczy na {forecast.DaysToEmpty} dn."
                        : $"starczy na ponad {state.Config.ForecastHorizonDays} dni";
                    line += $", jutro {forecast.TomorrowAmount} ({forecast.DailyBalance:+0;-0;0}), {days}";
                }
                else
                {
                    line += UiText.Colored(UiColors.MutedHex, $" ({ResourceUse(state, type)})");
                }
                b.AppendLine(line);
            }
            b.AppendLine($"{UiText.Resource(ResourceType.Parts, UiText.ResourceName(ResourceType.Parts))}: {UiWorkshopText.OwnedParts(state)}");
            b.Append(UiText.Colored(UiColors.MutedHex, "Prognoza liczy obecny przydzial, racje i zapowiedziane wydarzenia."));
            return b.ToString();
        }

        // Do czego służy surowiec, którego nikt nie je ani nie pije: z treści gry, więc zgadza się z jej zmianami.
        public static string ResourceUse(GameState state, ResourceType type)
        {
            var uses = new List<string>();
            foreach (PositionDefinition position in state.Content.Positions)
            {
                if (position.UpkeepAmount > 0 && position.UpkeepResource == type)
                    uses.Add(position.Name);
            }
            foreach (ActionDefinition action in state.Content.Actions)
            {
                if (action.CostPerDie > 0 && action.CostResource == type)
                    uses.Add(action.Name);
            }
            foreach (SettlementUpgradeDefinition upgrade in state.Content.SettlementUpgrades)
            {
                if (type == ResourceType.Wood && upgrade.WoodCost > 0 || type == ResourceType.Stone && upgrade.StoneCost > 0)
                {
                    uses.Add("ulepszenia osady");
                    break;
                }
            }
            foreach (EquipmentDefinition item in state.Content.Equipment)
            {
                if (item.CostAmount > 0 && item.CostResource == type)
                {
                    uses.Add("przedmioty w Warsztacie");
                    break;
                }
            }
            return "potrzebne: " + string.Join(", ", uses);
        }

        // Okienko nad ikonką statusu i karta "Nowy status": w pierwszym wierszu ikonka i nazwa, niżej krótki opis,
        // skutki i jak zdjąć (dobry status: ile trwa).
        public static string StatusCard(GameState state, StatusDefinition definition)
        {
            var b = new StringBuilder();
            b.Append(UiText.Status(definition));
            if (definition.Description.Length > 0)
                b.Append("\n" + definition.Description);
            string effects = StatusEffects(state, definition);
            if (effects.Length > 0)
                b.Append("\n" + UiText.Colored(UiColors.MutedHex, definition.IsNegative ? "Skutki: " : "Daje: ") + effects);
            string remedy = StatusRemedy(state, definition);
            if (remedy.Length > 0)
                b.Append("\n" + UiText.Colored(UiColors.MutedHex, "Jak zdjac: ") + remedy);
            else if (!definition.IsNegative && definition.DurationDays.HasValue)
                b.Append("\n" + UiText.Colored(UiColors.MutedHex, "Trwa: ") + $"{definition.DurationDays} dn.");
            return b.ToString();
        }

        // Słownik statusów: poznane z ikonką, nazwą (link do pełnego opisu) i jednym zdaniem; niepoznane jako "???".
        // Stopnie jednego stanu stoją pod jego pierwszym stopniem.
        public static string StatusGlossary(GameState state, IStatusCodex codex)
        {
            var lines = new List<string>();
            int unknown = 0;
            foreach (StatusDefinition head in state.Content.Statuses)
            {
                if (head.FamilyId != head.Id)
                    continue;
                foreach (StatusDefinition status in state.Content.Statuses)
                {
                    if (status.FamilyId != head.Id)
                        continue;
                    if (!codex.IsKnown(status.Id))
                    {
                        unknown++;
                        continue;
                    }
                    string indent = status.Level > 1 && codex.IsKnown(head.Id) ? "    " : "";
                    lines.Add($"{indent}{UiText.Status(status)}  {UiText.Colored(UiColors.MutedHex, status.Description)}");
                }
            }
            if (lines.Count == 0)
                lines.Add(UiText.Colored(UiColors.MutedHex, "Jeszcze zaden status. Opis kazdego pojawi sie, gdy spotkasz go pierwszy raz."));
            if (unknown > 0)
                lines.Add(UiText.Colored(UiColors.MutedHex, $"\nNieznane: {unknown}. Odkryjesz je w trakcie gry."));
            lines.Add(UiText.Colored(UiColors.MutedHex, "Najedz na status, zeby zobaczyc skutki i jak go zdjac."));
            return string.Join("\n", lines);
        }

        // Jak pozbyć się złego statusu, z jego definicji: dawka, odpoczynek, opieka, czas. Dobry status: pusty tekst.
        public static string StatusRemedy(GameState state, StatusDefinition definition)
        {
            if (!definition.IsNegative)
                return "";
            var parts = new List<string>();
            if (definition.Id == StatusIds.Hunger)
                parts.Add($"pelna dawka {UiText.Resource(ResourceType.Food, "jedzenia")} wieczorem");
            if (definition.Id == StatusIds.Thirst)
                parts.Add($"pelna dawka {UiText.Resource(ResourceType.Water, "wody")} wieczorem");
            if (definition.RestDaysToRemove.HasValue)
                parts.Add($"{SettlementUpgradeRules.RestDaysNeeded(state, definition)} dn. wolnego");
            if (definition.RequiresCare)
                parts.Add("codziennie ktos na Opiece w osadzie, inaczej rana sie pogarsza");
            else if (definition.CareShortensDays > 0)
                parts.Add($"Opieka skraca o {definition.CareShortensDays} dn.");
            if (definition.RestShortensDays > 0)
                parts.Add($"dzien wolny skraca o {definition.RestShortensDays} dn.");
            if (definition.DurationDays.HasValue && !definition.RequiresCare)
                parts.Add(definition.DurationMaxDays.HasValue && definition.DurationMaxDays != definition.DurationDays
                    ? $"mija sam po {definition.DurationDays}-{definition.DurationMaxDays} dn."
                    : $"mija sam po {definition.DurationDays} dn.");
            return string.Join("; ", parts);
        }

        // Jak status zniknie, np. "jeszcze 2 dni", "po 2 dniach z odpoczynkiem (1/2)".
        public static string StatusEnds(GameState state, ResidentStatus status)
        {
            return Ends(state, status) + LeadsWarning(state, status);
        }

        // Co grozi zaniedbaniem (GDD 5.8): "bez opieki 1/2 dni -> Ciezko ranny", "2 dni -> Ranny".
        private static string LeadsWarning(GameState state, ResidentStatus status)
        {
            StatusDefinition definition = status.Definition;
            if (!definition.LeadsAfterDays.HasValue || definition.RequiresCare)
                return "";
            string next = UiText.Status(state.Content, definition.LeadsToStatusId);
            int limit = definition.LeadsAfterDays.Value;
            string text = definition.IsCareable
                ? $"bez opieki {status.UntreatedDays}/{limit} dni, potem {next}"
                : $"po {limit} dniach {next} (dzien {status.DaysActive}/{limit})";
            bool soon = (definition.IsCareable ? status.UntreatedDays : status.DaysActive) >= limit - 1;
            return "; " + (soon ? UiText.Colored(UiColors.DangerHex, text) : text);
        }

        private static string Ends(GameState state, ResidentStatus status)
        {
            StatusDefinition definition = status.Definition;
            if (definition.RequiresCare && status.DaysLeft.HasValue)
            {
                string untreated = status.UntreatedDays > 0
                    ? UiText.Colored(UiColors.DangerHex, $", bez opieki juz {status.UntreatedDays} dni z rzedu")
                    : "";
                return $"jeszcze {status.DaysLeft} dni z opieka{untreated}";
            }
            if (status.DaysLeft.HasValue)
                return status.DaysLeft == 1 ? "jeszcze 1 dzien" : $"jeszcze {status.DaysLeft} dni";
            if (definition.RestDaysToRemove.HasValue)
                return $"znika po {SettlementUpgradeRules.RestDaysNeeded(state, definition)} dn. z odpoczynkiem (jest {status.RestDays}/{SettlementUpgradeRules.RestDaysNeeded(state, definition)})";
            return "znika, gdy minie przyczyna (np. posilek)";
        }

        // Podpowiedź przy imieniu: statusy z opisem, licznik pracy, ochrona i co stanie się wieczorem.
        public static string Resident(GameState state, Resident resident)
        {
            var b = new StringBuilder();
            b.AppendLine($"<b>{resident.Name}</b>");
            foreach (TraitDefinition trait in resident.Traits)
                b.AppendLine(TraitLine(state, trait));
            if (resident.Wish != null)
                b.AppendLine($"<b>Pragnienie:</b> {WishWords.Name(resident.Wish)}, {UiWishText.Progress(resident.Wish)}");
            b.AppendLine($"{UiText.Stress(state.Config, resident.Stress)}{StressEffectNow(state.Config, resident)}");
            if (resident.Statuses.Count == 0)
                b.AppendLine(UiText.Colored(UiColors.MutedHex, "Brak statusow."));
            foreach (ResidentStatus status in resident.Statuses)
            {
                b.AppendLine($"{UiText.Status(status.Definition, UiText.StatusLabel(state, status))}: {StatusEffects(state, status.Definition)}; {StatusEnds(state, status)}");
                string remedy = StatusRemedy(state, status.Definition);
                if (remedy.Length > 0)
                    b.AppendLine(UiText.Colored(UiColors.MutedHex, "   jak zdjac: ") + remedy);
            }

            b.AppendLine($"Dni pracy bez dnia wolnego: {resident.ConsecutiveWorkDays}/{state.Config.FatigueWorkDaysThreshold} (potem {UiText.Status(state.Content, StatusIds.Fatigue)})");
            if (StatusRules.IsProtected(state, resident))
                b.AppendLine($"Ochrona przed statusami z pracy do dnia {resident.ProtectedUntilDay}.");

            string tonight = TonightText(state, resident);
            if (tonight.Length > 0)
                b.Append("Dzis wieczorem (+ dojdzie, - zniknie): " + tonight);
            return b.ToString().TrimEnd();
        }

        // Cecha pełnym zdaniem: oczka na stanowiskach, zużycie i zdarzenia w labiryncie, z którymi radzi sobie lepiej.
        public static string TraitLine(GameState state, TraitDefinition trait)
        {
            if (trait == null)
                return "";
            var parts = new List<string>();
            if (trait.FoodPipBonus > 0)
                parts.Add($"+{trait.FoodPipBonus} oczko na kosciach przy zywnosci");
            if (trait.WaterPipBonus > 0)
                parts.Add($"+{trait.WaterPipBonus} oczko na kosciach przy wodzie");
            if (trait.WorkshopUpgradeSlots > 0)
                parts.Add($"+{trait.WorkshopUpgradeSlots} ulepszenie w przedmiocie z Warsztatu");
            if (trait.CarePipBonus > 0)
                parts.Add($"+{trait.CarePipBonus} oczko na kosci w Opiece i Rozmowie");
            if (trait.ConsumptionReduction != 0)
                parts.Add($"zjada i wypija dziennie o {trait.ConsumptionReduction} mniej");
            var events = new List<string>();
            var relief = new List<string>();
            foreach (ExpeditionEventDefinition definition in state.Content.ExpeditionEvents)
            {
                if (HazardRules.ExpertTraitIds(definition).Contains(trait.Id))
                    events.Add(definition.Name);
                foreach (ExpeditionOptionDefinition option in definition.Options)
                {
                    if (option.TraitId == trait.Id && option.TraitPips > 0)
                        relief.Add($"{definition.Name} (-{option.TraitPips} oczek)");
                }
            }
            if (events.Count > 0)
                parts.Add("na wyprawie bez stresu: " + string.Join(", ", events));
            if (relief.Count > 0)
                parts.Add("nizsze wymaganie kosci: " + string.Join(", ", relief));
            return parts.Count > 0 ? $"<b>{trait.Name}</b>: {string.Join("; ", parts)}." : "";
        }

        // Statusy i zmiana stresu przewidziane na wieczór, np. "+Wypoczety -Zmeczenie -10% stresu" (+ dojdzie, - zniknie). Pusty, gdy nic.
        public static string TonightText(GameState state, Resident resident)
        {
            if (state.Phase != Phase.Day)
                return "";
            var parts = new List<string>();
            foreach (StatusForecast forecast in ActivityRules.ForecastTonight(state, resident))
                parts.Add(ForecastLabel(state, forecast));
            List<StressFactor> stress = StressRules.Evening(state, resident, EveningPhaseSystem.CalculateReport(state));
            int delta = StressRules.After(state.Config, resident.Stress, stress) - resident.Stress;
            if (delta != 0)
                parts.Add(UiText.StressDelta(delta));
            return string.Join(" ", parts);
        }

        public static string ForecastLabel(GameState state, StatusForecast forecast)
        {
            string name = forecast.Status.Name;
            if (forecast.TargetId != null)
                name += ": " + PositionName(state, forecast.TargetId);
            return (forecast.Removes ? "-" : "+") + UiText.Status(forecast.Status, name);
        }

        // ---------- Kości ----------

        public static string DiceWord(int count)
        {
            return count == 1 ? "kosc" : "kosci";
        }

        // Krótko przy kościach: skąd kara, np. "-1 [ikonka]" (nazwa w okienku nad ikonką).
        public static string PenaltyShort(GameState state, Resident resident)
        {
            var parts = new List<string>();
            foreach (StatusDefinition status in StatusRules.DicePenaltySources(resident))
                parts.Add($"-{status.DicePenalty} {UiText.StatusIconOnly(status)}");
            return string.Join(" ", parts);
        }

        public static string Dice(GameState state, Resident resident)
        {
            GameConfig config = state.Config;
            int available = AssignmentRules.AvailableDice(state, resident);
            var b = new StringBuilder();
            b.AppendLine($"Kosci na dzis: {available}");
            Expedition away = ExpeditionRules.ExpeditionOf(state, resident.Id, state.CurrentDay);
            if (away != null)
                b.AppendLine($"Caly dzien {UiExpeditionText.AwayLine(state, away)}.");
            b.AppendLine($"Bazowo: {config.DicePerResident}");
            foreach (StatusDefinition status in StatusRules.DicePenaltySources(resident))
                b.AppendLine($"{UiText.Status(status)}: -{status.DicePenalty}");
            if (StatusRules.DicePenaltySources(resident).Count > 0)
                b.AppendLine(UiText.Colored(UiColors.MutedHex,
                    $"Kara razem najwyzej -{config.MaxTotalDicePenalty}, zawsze co najmniej {config.MinDiceForAbleResident} {DiceWord(config.MinDiceForAbleResident)}."));
            int stressPips = StressRules.PipPenalty(config, resident);
            if (stressPips > 0)
                b.AppendLine($"{UiText.Stress(config, resident.Stress)}: -{stressPips} oczko na kazdej kosci");
            if (ActivityRules.IsDayOff(state, resident.Id))
                b.AppendLine("Dzien wolny: pozostale kosci dzis przepadaja.");
            else
                b.AppendLine($"Wolne: {AssignmentRules.FreeDiceCount(state, resident.Id)}");
            ResidentDice dice = state.Dice.Of(resident.Id);
            if (dice != null && dice.RerollsLeft > 0)
                b.AppendLine($"Przerzuty: {dice.RerollsLeft} (przeciagnij wolna kosc na \"Przerzuc\").");
            b.Append(UiText.Colored(UiColors.MutedHex, "Przeciagnij kosc myszka na pole. Kosc z pola przeciagnij z powrotem albo kliknij, zeby ja zdjac."));
            return b.ToString();
        }

        // ---------- Komórka przydziału ----------

        // Znak w polu, na którym dziś nic nie położy: ikonka statusu, który blokuje, albo kreska. Powód jest w podpowiedzi.
        public static string CellNote(GameState state, int residentId, string targetId)
        {
            Resident resident = AssignmentRules.FindResident(state, residentId);
            StatusDefinition blocking = resident != null ? StatusRules.BlockingStatus(resident, targetId) : null;
            return blocking != null ? UiText.StatusIconOnly(blocking) : UiText.Colored(UiColors.MutedHex, "-");
        }

        // Krótko w polu, nad którym gracz trzyma kość: co da (plon, koszt) albo czemu nie można jej tu położyć.
        public static string DropPreview(GameState state, int residentId, int dieIndex, string targetId, AssignBlockReason reason)
        {
            Resident resident = AssignmentRules.FindResident(state, residentId);
            if (resident == null)
                return "";
            if (reason != AssignBlockReason.None)
                return UiText.Colored(UiColors.MutedHex, DropBlockedShort(state, targetId, reason));

            PositionDefinition position = state.Content.FindPosition(targetId);
            if (position != null)
                return UiText.Bonus("+") + UiText.Amount(ProductionRules.DieGain(state, resident, dieIndex, targetId), position.Resource);
            ActionDefinition action = state.Content.FindAction(targetId);
            if (action != null)
                return action.Kind == ActionKind.Talk ? $"z: {TalkRules.Partner(state, residentId).Name}"
                    : action.CostPerDie > 0 ? $"-{UiText.Amount(action.CostPerDie, action.CostResource)}" : action.Name.ToLowerInvariant();
            return "caly dzien wolny";
        }

        private static string DropBlockedShort(GameState state, string targetId, AssignBlockReason reason)
        {
            switch (reason)
            {
                case AssignBlockReason.DieTooLow:
                    return $"za niska: {DiceRules.MinValue(state, targetId)}+";
                case AssignBlockReason.PositionFull:
                    return "pelne";
                case AssignBlockReason.DayOff:
                    return "ma wolne";
                case AssignBlockReason.HasWork:
                    return "juz pracuje";
                case AssignBlockReason.CraftDay:
                    return "w Warsztacie";
                case AssignBlockReason.NoWorkshopOrder:
                    return "wybierz przedmiot";
                case AssignBlockReason.NeedsCraftsman:
                    return "za duzo ulepszen";
                case AssignBlockReason.NobodyToTalkTo:
                    return "nie ma z kim";
                case AssignBlockReason.NotEnoughResources:
                    return "brak zapasu";
                case AssignBlockReason.BlockedByStatus:
                    return "status blokuje";
                case AssignBlockReason.ConflictWithPartner:
                    return "konflikt";
                default:
                    return "niedostepne";
            }
        }

        public static string Cell(GameState state, int residentId, string targetId)
        {
            Resident resident = AssignmentRules.FindResident(state, residentId);
            if (resident == null)
                return "";
            if (targetId == AssignmentPlan.RestId)
                return Rest(state, resident);

            ActionDefinition action = state.Content.FindAction(targetId);
            if (action != null)
                return ActionCell(state, resident, action);

            PositionDefinition position = state.Content.FindPosition(targetId);
            if (position == null)
                return "";
            var b = new StringBuilder();
            b.AppendLine($"<b>{resident.Name}: {position.Name}</b>");

            AssignBlockReason reason = AssignmentRules.BlockReasonAny(state, residentId, targetId);
            if (reason != AssignBlockReason.None)
                b.AppendLine(BlockReasonText(state, resident, targetId, reason));

            ProductionBreakdown breakdown = ProductionRules.Breakdown(state, residentId, targetId);
            var parts = new List<string>();
            foreach (int index in state.Assignments.DiceIndexes(residentId, targetId))
                parts.Add(DiceRules.EffectiveValue(state, resident, index, targetId).ToString());
            if (parts.Count > 0)
                b.AppendLine($"Kosci: {string.Join(", ", parts)}");
            foreach (TraitDefinition trait in resident.Traits)
            {
                if (breakdown.TraitBonus != 0 && (position.Resource == ResourceType.Food ? trait.FoodPipBonus : trait.WaterPipBonus) != 0)
                    b.AppendLine($"{trait.Name}: {UiText.Bonus(Signed(breakdown.TraitBonus))} oczek");
            }
            if (breakdown.StatusBonus != 0)
                b.AppendLine($"Statusy ({UiText.Status(state.Content, StatusIds.Skill)}): {UiText.Bonus(Signed(breakdown.StatusBonus))} oczek");
            AppendStation(b, state, position);

            StatusDefinition riskStatus = position.RiskStatusId != null ? state.Content.FindStatus(position.RiskStatusId) : null;
            if (riskStatus != null)
            {
                int perPointRisk = (int)System.Math.Round(state.Config.RiskChancePerDie * 100f);
                string line = UiText.Colored(UiColors.DangerHex, $"Ryzyko {RiskPercent(state, resident, targetId)}%")
                    + $": {UiText.Status(riskStatus)} ({perPointRisk}% za kosc";
                int modifier = StatusRules.NegativeChancePercent(resident);
                if (modifier != 0)
                    line += $", statusy {Signed(modifier)}%";
                b.AppendLine(line + ")");
                b.AppendLine($"{UiText.Status(riskStatus)}: {UiText.Colored(UiColors.MutedHex, StatusEffects(state, riskStatus))}");
            }
            return b.ToString().TrimEnd();
        }

        public static string BlockReasonText(GameState state, Resident resident, string targetId, AssignBlockReason reason)
        {
            switch (reason)
            {
                case AssignBlockReason.NotDayPhase: return "Przydzial tylko w fazie Dzien.";
                case AssignBlockReason.OnExpedition:
                    return "Na wyprawie: " + UiExpeditionText.AwayLine(state, ExpeditionRules.ExpeditionOf(state, resident.Id, state.CurrentDay)) + ".";
                case AssignBlockReason.BlockedByStatus:
                    return $"Zablokowane przez status {UiText.Status(StatusRules.BlockingStatus(resident, targetId))}.";
                case AssignBlockReason.NoFreeDice: return "Brak wolnych kosci.";
                case AssignBlockReason.PositionFull: return "Stanowisko ma juz komplet kosci na dzis.";
                case AssignBlockReason.DieTooLow:
                    return $"Potrzebna kosc {DiceRules.MinValue(state, targetId)}+, a wolne kosci sa nizsze.";
                case AssignBlockReason.DieAlreadyAssigned: return "Ta kosc jest juz przydzielona.";
                case AssignBlockReason.NoSuchDie: return "Nie ma takiej kosci.";
                case AssignBlockReason.ActionUnavailable: return "Ta czynnosc nie jest dzis potrzebna.";
                case AssignBlockReason.NobodyToTalkTo: return "Nikt inny w osadzie nie ma stresu.";
                case AssignBlockReason.NotEnoughResources: return "Za malo surowcow na te czynnosc.";
                case AssignBlockReason.ConflictWithPartner:
                    return $"Konflikt: {StatusRules.ConflictPartnerOn(state, resident, targetId).Name} juz tu pracuje.";
                case AssignBlockReason.DayOff:
                    return "Ma dzis dzien wolny. Zdejmij kosc z Odpoczynku, zeby pracowal.";
                case AssignBlockReason.HasWork:
                    return (targetId == AssignmentPlan.RestId ? "Dzien wolny" : "Praca w Warsztacie")
                        + " to caly dzien: najpierw zdejmij kosci tej osoby z pracy.";
                case AssignBlockReason.CraftDay:
                    return "Pracuje dzis caly dzien w Warsztacie.";
                case AssignBlockReason.NoWorkshopOrder:
                    return "Najpierw wybierz, co zrobic: kliknij naglowek kolumny albo Warsztat na gornym pasku.";
                case AssignBlockReason.NeedsCraftsman:
                    return "Na tyle ulepszen potrzeba Majsterkowicza.";
                default: return "Nie mozna przydzielic.";
            }
        }

        // ---------- Odpoczynek ----------

        public static string Rest(GameState state, Resident resident)
        {
            var b = new StringBuilder();
            b.AppendLine($"<b>{resident.Name}: Odpoczynek</b>");
            GameContent content = state.Content;
            AssignBlockReason reason = AssignmentRules.BlockReasonAny(state, resident.Id, AssignmentPlan.RestId);
            if (reason != AssignBlockReason.None && reason != AssignBlockReason.DayOff)
                b.AppendLine(BlockReasonText(state, resident, AssignmentPlan.RestId, reason));
            b.AppendLine("Dowolna kosc = caly dzien wolny (pozostale kosci przepadaja):");
            b.AppendLine($"- {UiText.Status(content, StatusIds.Rested)}{RestedDays(state)}, jesli osoba dostanie pelna dawke {UiText.Resource(ResourceType.Food, "jedzenia")} i {UiText.Resource(ResourceType.Water, "wody")}");
            b.AppendLine($"- {UiText.StressDelta(-SettlementUpgradeRules.DayOffRelief(state))} stresu");
            b.AppendLine($"- zeruje dni pracy ({UiText.Status(content, StatusIds.Fatigue)})");
            b.AppendLine($"- pomaga zdjac: {UiText.Status(content, StatusIds.Fatigue)}, {UiText.Status(content, StatusIds.Exhaustion)}");
            string tonight = TonightText(state, resident);
            if (tonight.Length > 0)
                b.Append("Dzis wieczorem (+ dojdzie, - zniknie): " + tonight);
            return b.ToString().TrimEnd();
        }

        // Jak długo trwa Wypoczęty, np. " na 2 dni"; bez stałego czasu pusty tekst.
        private static string RestedDays(GameState state)
        {
            int? days = state.Content.FindStatus(StatusIds.Rested)?.DurationDays + SettlementUpgradeRules.RestedExtraDays(state);
            return !days.HasValue ? "" : days == 1 ? " na jutro" : $" na {days} dni";
        }

        private static string RestDays(GameState state, string statusId)
        {
            StatusDefinition status = state.Content.FindStatus(statusId);
            int? days = status != null ? SettlementUpgradeRules.RestDaysNeeded(state, status) : null;
            return !days.HasValue ? "" : days == 1 ? " (1 dzien)" : $" ({days} dni)";
        }

        public static string RestHeader(GameState state)
        {
            GameContent content = state.Content;
            StatusDefinition rested = content.FindStatus(StatusIds.Rested);
            string restedText = rested != null ? $" ({StatusEffects(state, rested)})" : "";
            return $"<b>Odpoczynek</b>\nDowolna kosc = caly dzien wolny osadnika. Pozostale jego kosci przepadaja.\n"
                + $"{UiText.StressDelta(-SettlementUpgradeRules.DayOffRelief(state))} stresu, licznik dni pracy od zera.\n"
                + $"Dzien wolny + pelna dawka = {UiText.Status(content, StatusIds.Rested)}{RestedDays(state)}{restedText}.\n"
                + $"Zdejmuje {UiText.Status(content, StatusIds.Fatigue)}{RestDays(state, StatusIds.Fatigue)} i {UiText.Status(content, StatusIds.Exhaustion)}{RestDays(state, StatusIds.Exhaustion)}.";
        }

        // ---------- Stanowisko (nagłówek kolumny) ----------

        // Krótki znacznik ryzyka do nagłówka kolumny, np. "ryzyko 5%" (za kosc; szczegóły w podpowiedzi). Pusty dla stanowisk bez ryzyka.
        public static string PositionRiskShort(GameState state, PositionDefinition position)
        {
            if (position.RiskStatusId == null || state.Content.FindStatus(position.RiskStatusId) == null)
                return "";
            int perPoint = (int)System.Math.Round(state.Config.RiskChancePerDie * 100f);
            return UiText.Colored(UiColors.DangerHex, $"ryzyko {perPoint}%");
        }

        public static string PositionHeader(GameState state, PositionDefinition position)
        {
            var b = new StringBuilder();
            b.AppendLine($"<b>{position.Name}</b>");
            b.AppendLine($"1 oczko = {UiText.Amount(position.UnitsPerPip, position.Resource)}. Oczka wszystkich kosci sie sumuja.");
            if (position.UpkeepAmount > 0)
                b.AppendLine($"Zuzywa {UiText.Amount(UpkeepRules.Amount(state, position), position.UpkeepResource)} w dniu pracy. "
                    + $"Bez tego 1 oczko = {UiText.Amount(position.UnitsWithoutUpkeep, position.Resource)}.");
            if (position.HasDeposit)
                b.AppendLine($"{UiText.Resource(position.Resource, UiText.ResourceName(position.Resource))} {ResourceUse(state, position.Resource)}.");
            b.AppendLine($"Premia za sume oczek: {UiText.Thresholds(state, position.Id)}.");
            if (position.PairBonus > 0)
                b.AppendLine($"Para kosci z tym samym wynikiem: {UiText.Bonus("+" + position.PairBonus)}.");
            if (position.HighDieBonus > 0)
                b.AppendLine($"Kazda wyrzucona {position.HighDieMin} lub wiecej: {UiText.Bonus("+" + position.HighDieBonus)}.");
            int? deposit = state.Deposits.Left(position.Id);
            if (deposit.HasValue)
                b.AppendLine($"Zloze: {deposit}. Praca zabiera z niego tyle, ile daje plonu. Puste nie zamyka stanowiska, ale daje ono {state.Config.DepletedYieldPercent}% plonu.\n"
                    + $"Samo sie nie odnawia: +{state.Config.DepositPerSector} za kazda zmapowana strefe, w ktorej lezy {UiText.Resource(position.Resource, ResourceWords.Accusative(position.Resource))}.");
            b.AppendLine($"Limit: {position.DiceLimitPerDay} kosci dziennie (wszyscy razem).");
            AppendStation(b, state, position);
            StatusDefinition risk = position.RiskStatusId != null ? state.Content.FindStatus(position.RiskStatusId) : null;
            if (risk != null)
            {
                int perPoint = (int)System.Math.Round(state.Config.RiskChancePerDie * 100f);
                b.Append($"{UiText.Colored(UiColors.DangerHex, "Ryzyko")}: {UiText.Status(risk)}, {perPoint}% za kazda kosc ({StatusEffects(state, risk)}).");
            }
            return b.ToString().TrimEnd();
        }

        // Całe stanowisko: oczka wszystkich razem, premia progu, wydarzenia i co dalej.
        private static void AppendStation(StringBuilder b, GameState state, PositionDefinition position)
        {
            StationYield station = ProductionRules.Station(state, position.Id);
            b.AppendLine($"Razem na stanowisku: {station.Pips} oczek{(station.Bonus > 0 ? $", premia {UiText.Bonus("+" + station.Bonus)}" : "")}");
            if (station.SpecialBonus > 0)
                b.AppendLine($"Premia za wyniki kosci: {UiText.Bonus("+" + station.SpecialBonus)}");
            if (station.DepletedLoss > 0)
                b.AppendLine($"Wyczerpane zloze: {UiText.Colored(UiColors.WarningHex, "-" + station.DepletedLoss)}");
            if (station.EventBonus != 0)
                b.AppendLine($"Wydarzenia ({EventNamesAffecting(state, position.Resource)}): {UiText.Bonus(Signed(station.EventBonus))}");
            b.AppendLine($"Plon: <b>{UiText.Amount(station.Total, position.Resource)}</b> ({UiText.NextThresholdText(station)})");
        }

        // ---------- Czynności (np. Ognisko) ----------

        private static string ActionCell(GameState state, Resident resident, ActionDefinition action)
        {
            var b = new StringBuilder();
            b.AppendLine($"<b>{resident.Name}: {action.Name}</b>");
            AssignBlockReason reason = AssignmentRules.BlockReasonAny(state, resident.Id, action.Id);
            if (reason != AssignBlockReason.None && state.Assignments.DiceCount(resident.Id, action.Id) == 0)
                b.AppendLine(BlockReasonText(state, resident, action.Id, reason));
            b.Append(ActionDescription(state, action));
            return b.ToString().TrimEnd();
        }

        public static string ActionHeader(GameState state, ActionDefinition action)
        {
            return $"<b>{action.Name}</b>\n{ActionDescription(state, action)}";
        }

        // Zasady Warsztatu, co powstanie dziś i co już czeka na wyprawę.
        private static void AppendWorkshop(StringBuilder b, GameState state)
        {
            b.AppendLine("Jedna osoba na caly dzien robi albo naprawia jeden przedmiot na wyprawe, gotowy wieczorem. Zdejmuje to z niej "
                + $"{UiText.Status(state.Content, StatusIds.Fatigue)} i nie liczy sie jako dzien pracy.");
            b.AppendLine("Kliknij naglowek, zeby wybrac przedmiot i osobe.");
            EquipmentDefinition item = WorkshopRules.Item(state, state.WorkshopOrder);
            if (item != null)
                b.AppendLine($"Wybrane: <b>{item.Name}</b> ({UiWorkshopText.Recipe(state.Content, item)}).");
            PartDefinition part = WorkshopRules.MadePart(state, state.WorkshopOrder);
            if (part != null)
                b.AppendLine($"Wybrane: <b>{part.Name}</b> wedlug schematu ({UiWorkshopText.PartCost(state)}).");
            EquipmentItem repaired = WorkshopRules.Repaired(state, state.WorkshopOrder);
            if (repaired != null)
                b.AppendLine($"Wybrane: naprawa, <b>{UiWorkshopText.ItemName(repaired)}</b>.");
            foreach (EquipmentItem owned in state.Equipment.All)
                b.AppendLine($"Gotowe: {UiWorkshopText.ItemName(owned)}");
        }

        // Co daje czynność (wydarzenia, które neutralizuje) i ile kosztuje wobec zapasu.
        private static string ActionDescription(GameState state, ActionDefinition action)
        {
            var b = new StringBuilder();
            if (action.Kind == ActionKind.Care)
                return CareDescription(state, action);
            if (action.Kind == ActionKind.Build)
                return UiSettlementUpgradeText.BuildDescription(state);
            if (action.Kind == ActionKind.Workshop)
                AppendWorkshop(b, state);
            foreach (SettlementEventDefinition settlementEvent in state.Content.Events)
            {
                if (settlementEvent.CounterActionId == action.Id)
                    b.AppendLine($"{EventName(settlementEvent)}: {ResponseEffect(state, settlementEvent)}.");
            }
            if (action.Kind == ActionKind.Talk)
                b.AppendLine($"{UiText.StressDelta(-action.StressRelief)} stresu najbardziej zestresowanej innej osobie w osadzie.");
            else if (action.StressRelief > 0)
                b.AppendLine($"{UiText.StressDelta(-action.StressRelief)} stresu kazdemu w osadzie.");
            int stock = state.Storehouse.Get(action.CostResource).CurrentAmount;
            string min = action.MinDieValue > 1 ? $"kosc {action.MinDieValue}+" : "dowolna kosc";
            b.AppendLine(action.CostPerDie > 0
                ? $"Koszt: {min} i {UiText.Amount(action.CostPerDie, action.CostResource)} (w magazynie {stock})."
                : $"Koszt: {min}.");
            b.Append($"Najwyzej {action.DiceLimitPerDay} kosci dziennie na cala osade.");
            return b.ToString();
        }

        // Opieka: kto ją dostanie w kolejności i co daje (GDD 4.6).
        private static string CareDescription(GameState state, ActionDefinition care)
        {
            var b = new StringBuilder();
            b.AppendLine($"Kosc {care.MinDieValue}+ = opieka nad 1 rannym na dzis. Najpierw ci, ktorym grozi smierc.");
            List<Resident> patients = CareRules.Patients(state);
            int cared = CareRules.CaredCount(state, care);
            for (int i = 0; i < patients.Count; i++)
            {
                ResidentStatus wound = CareRules.CareableStatus(patients[i]);
                string mark = i < cared ? UiText.Colored(UiColors.PositiveStatusHex, "opieka") : UiText.Colored(UiColors.MutedHex, "bez opieki");
                b.AppendLine($"{patients[i].Name}: {UiText.Status(wound.Definition)}, {StatusEnds(state, wound)} ({mark})");
            }
            int medicine = state.Storehouse.Get(ResourceType.Medicine).CurrentAmount;
            b.Append(UiText.Colored(UiColors.MutedHex,
                $"Ciezko ranny pod opieka zuzywa 1 lek dziennie, jesli jest (w magazynie {medicine}), i goi sie dzien szybciej."));
            return b.ToString();
        }

        // ---------- Wydarzenia w osadzie ----------

        // Nazwa wydarzenia: pogrubiona, zła na czerwono (zagrożenie), dobra na zielono.
        public static string EventName(SettlementEventDefinition definition)
        {
            string color = definition.IsNegative ? UiColors.DangerHex : UiColors.PositiveStatusHex;
            return $"<b><color={color}>{definition.Name}</color></b>";
        }

        // Co daje odpowiedź na wydarzenie, np. "strata 10% zamiast 20% zywnosci".
        public static string ResponseEffect(GameState state, SettlementEventDefinition definition)
        {
            if (definition.FoodLossPercent != 0)
                return $"strata {definition.CounteredFoodLossPercent}% zamiast {definition.FoodLossPercent}% {UiText.Resource(ResourceType.Food, "zywnosci")}";
            if (definition.EveningStatusId != null)
                return $"{UiText.Status(state.Content, definition.EveningStatusId)}: {definition.CounteredStatusCount} osoba zamiast {definition.EveningStatusCount}";
            if (definition.NightStatusId != null)
                return $"nikt nie dostanie statusu {UiText.Status(state.Content, definition.NightStatusId)}";
            return $"dzis zuzycie {UiText.Resource(ResourceType.Water, "wody")} nie rosnie";
        }

        // Jak przygotować się na zapowiedziane wydarzenie, np. "Ognisko: dowolna kosc i 4 drewna"; pusty, gdy nie ma odpowiedzi.
        public static string Preparation(GameState state, SettlementEventDefinition definition)
        {
            ActionDefinition action = state.Content.FindAction(definition.CounterActionId);
            if (action == null)
                return "";
            string die = action.MinDieValue > 1 ? $"kosc {action.MinDieValue}+" : "dowolna kosc";
            string cost = action.CostPerDie > 0 ? $" i {action.CostPerDie} {ResourceWords.Genitive(action.CostResource)}" : "";
            return $"Odpowiedz: {action.Name} ({die}{cost})";
        }

        // Skutki wydarzenia w jednej linii razem z odpowiedzią, np. "-50% produkcji wody, +50% zuzycia wody".
        public static string EventEffects(GameState state, SettlementEventDefinition definition)
        {
            string preparation = Preparation(state, definition);
            return preparation.Length > 0 ? $"{EventHarm(state, definition)}. {preparation}" : EventHarm(state, definition);
        }

        // Same skutki, bez odpowiedzi.
        public static string EventHarm(GameState state, SettlementEventDefinition definition)
        {
            var parts = new List<string>();
            if (definition.FoodProductionPercent != 0)
                parts.Add($"{Signed(definition.FoodProductionPercent)}% produkcji {UiText.Resource(ResourceType.Food, "zywnosci")}");
            if (definition.WaterProductionPercent != 0)
                parts.Add($"{Signed(definition.WaterProductionPercent)}% produkcji {UiText.Resource(ResourceType.Water, "wody")}");
            if (definition.WaterConsumptionPercent != 0)
                parts.Add($"{Signed(definition.WaterConsumptionPercent)}% zuzycia {UiText.Resource(ResourceType.Water, "wody")}");
            if (definition.FoodLossPercent != 0)
                parts.Add($"traci sie {definition.FoodLossPercent}% {UiText.Resource(ResourceType.Food, "zywnosci")} z magazynu");
            if (definition.EveningStatusId != null)
                parts.Add($"{UiText.Status(state.Content, definition.EveningStatusId)} u {definition.EveningStatusCount} osob");
            if (definition.NightStatusId != null)
                parts.Add($"w nocy {definition.NightStatusChancePercent}% szansy na {UiText.Status(state.Content, definition.NightStatusId)} u kazdego");
            return string.Join("; ", parts);
        }

        // ---------- Stres ----------

        // Okienko nad wskaźnikiem stresu: skala, skutki progów, co podnosi i co obniża.
        public static string Stress(GameState state)
        {
            GameConfig config = state.Config;
            var b = new StringBuilder();
            b.AppendLine($"{UiText.StressIcon} <b>Stres 0-{config.MaxStress}%</b>");
            b.AppendLine($"Od {config.StressPipPenaltyMin}%: -{config.StressPipPenalty} oczko na kazdej kosci.");
            b.AppendLine($"Od {config.StressFearMin}%: <b>Strach</b>, nie pojdzie na wyprawe.");
            b.AppendLine($"Dwie osoby z {config.ConflictStressMin}%+ rano w osadzie: {UiText.Status(state.Content, StatusIds.Conflict)}.");
            b.AppendLine(UiText.Colored(UiColors.MutedHex, "Rosnie: ")
                + $"dzien w labiryncie +{config.StressFromLabyrinthDay} (o {config.StressLessPerExtraMember} mniej za kazda osobe ponad {config.MinCrewSize}), "
                + $"noc tam +{config.StressFromLabyrinthNight} (w groznej strefie +{config.StressFromDangerousNight}), zajecie sie zdarzeniem, "
                + $"wieczor bez jedzenia lub wody +{config.StressFromShortage}, smierc towarzysza +{config.StressFromCompanionDeath}.");
            b.Append(UiText.Colored(UiColors.MutedHex, "Spada: ") + $"spokojna noc w osadzie -{config.StressReliefQuietNight}, dzien wolny -{SettlementUpgradeRules.DayOffRelief(state)}");
            foreach (ActionDefinition action in state.Content.Actions)
            {
                if (action.StressRelief > 0)
                    b.Append($", {action.Name} -{action.StressRelief} ({(action.Kind == ActionKind.Talk ? "jedna osoba" : "cala osada")})");
            }
            return b.Append(".").ToString();
        }

        // Skutek obecnego stresu osoby, np. ": -1 oczko, Strach (bez wypraw)"; pusty, gdy nic.
        private static string StressEffectNow(GameConfig config, Resident resident)
        {
            var parts = new List<string>();
            int pips = StressRules.PipPenalty(config, resident);
            if (pips > 0)
                parts.Add($"-{pips} oczko na kazdej kosci");
            if (StressRules.IsAfraid(config, resident))
                parts.Add("Strach (nie idzie na wyprawe)");
            return parts.Count > 0 ? ": " + string.Join(", ", parts) : "";
        }

        // Dlaczego wydarzenie warunkowe grozi teraz (pasek ryzyka, GDD 4.9).
        public static string RiskReason(SettlementEventDefinition definition)
        {
            switch (definition.Condition)
            {
                case EventCondition.LargeFoodStock: return "duzy zapas zywnosci";
                case EventCondition.FoodSpoiledOrWaterMissing: return "duzo zepsutej zywnosci albo brak wody";
                default: return "";
            }
        }

        private static string EventNamesAffecting(GameState state, ResourceType resource)
        {
            var names = new List<string>();
            foreach (SettlementEvent settlementEvent in SettlementEventRules.ActiveToday(state))
            {
                if (settlementEvent.Definition.ProductionPercent(resource) != 0)
                    names.Add(settlementEvent.Definition.Name);
            }
            return string.Join(", ", names);
        }

        // ---------- Racje ----------

        public static string Ration(GameState state, Resident resident)
        {
            if (ExpeditionRules.IsAwayToday(state, resident.Id))
                return $"<b>Racje</b>\n{resident.Name} jest na wyprawie: je zapasy wyprawy, nie z magazynu.";
            if (!RationRules.IsShortage(state))
                return $"<b>Racje</b>\n{UiText.Resource(ResourceType.Food, "Jedzenia")} i {UiText.Resource(ResourceType.Water, "wody")} starczy dla wszystkich: kazdy dostanie pelna dawke.";
            string state0 = resident.RationReserved ? "zaznaczony: dostanie pelna dawke przed innymi" : "niezaznaczony: je, jesli zostanie po zaznaczonych";
            return "<b>Racje przy niedoborze</b>\n"
                + $"{resident.Name}: {state0}.\n"
                + "Zaznaczyc mozna tylko tylu, ilu da sie w pelni wyzywic i napoic.\n"
                + $"Kto nie dostanie pelnej dawki, dostaje {UiText.Status(state.Content, StatusIds.Hunger)} lub {UiText.Status(state.Content, StatusIds.Thirst)} (-1 kosc).";
        }

        // ---------- Pomocnicze ----------

        private static int RiskPercent(GameState state, Resident resident, string targetId)
        {
            PositionDefinition position = state.Content.FindPosition(targetId);
            if (position == null)
                return 0;
            return (int)System.Math.Round(ActivityRules.RiskChance(state, resident, position) * 100f);
        }

        private static string PositionName(GameState state, string positionId)
        {
            PositionDefinition position = state.Content.FindPosition(positionId);
            return position != null ? position.Name : positionId;
        }

        private static string Signed(int value)
        {
            return value.ToString("+0;-0;0");
        }
    }
}
