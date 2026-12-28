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
                parts.Add($"-{definition.PipPenalty} oczko na każdej kości");
            if (definition.PipBonus > 0)
                parts.Add($"+{definition.PipBonus} oczko na swoim stanowisku");
            if (definition.Rerolls > 0)
                parts.Add($"{definition.Rerolls} przerzut kości");
            if (definition.BlocksAllWork)
                parts.Add("nie może pracować (odpoczynek wolno)");
            if (definition.BlocksExpedition && !definition.BlocksAllWork)
                parts.Add("nie może iść na wyprawę");
            if (definition.RequiresCare)
                parts.Add($"goi się tylko pod opieką; {state.Config.UntreatedDeathDays} dni bez opieki = śmierć");
            else if (definition.CareShortensDays > 0)
                parts.Add($"opieka skraca o {definition.CareShortensDays} dzień");
            foreach (string positionId in definition.BlockedPositionIds)
                parts.Add("nie może pracować: " + PositionName(state, positionId));
            if (definition.NegativeChancePercent != 0)
                parts.Add($"{Signed(definition.NegativeChancePercent)}% szansy na złe statusy z pracy");
            if (definition.CausesStatusId != null)
                parts.Add($"{definition.CausesChancePercent}% co wieczór na {UiText.Status(state.Content, definition.CausesStatusId)}");
            if (definition.BlocksWorkWithTarget)
                parts.Add("nie pracuje na jednym stanowisku z drugim kłócącym się");
            return parts.Count > 0 ? string.Join("; ", parts) : "bez efektu";
        }

        // ---------- Zasoby na górnym pasku i w stopce ----------

        // Prognoza na jutro; null dla surowców bez dziennego zużycia.
        public static ResourceForecast Forecast(GameState state, ResourceType type)
        {
            switch (type)
            {
                case ResourceType.Food: return ResourceForecastSystem.ForecastFood(state);
                case ResourceType.Water: return ResourceForecastSystem.ForecastWater(state);
                default: return null; // reszta nie ma dziennego zużycia
            }
        }

        // Ilość w kolorze zapasu: zwykła, żółta (na niewiele dni), czerwona (brak lub zaraz zabraknie).
        public static string StockAmount(GameState state, ResourceType type)
        {
            int amount = state.Storehouse.Get(type).CurrentAmount;
            ResourceForecast forecast = Forecast(state, type);
            string text = $"<b>{amount}</b>";
            if (forecast == null || forecast.Level == ForecastLevel.Green)
                return text;
            return UiText.Colored(forecast.Level == ForecastLevel.Red ? UiColors.DangerHex : UiColors.WarningHex, text);
        }

        // Podpowiedź paska: zapas, pojemność, jutro rano, bilans dnia i na ile dni starczy.
        public static string ResourceDetails(GameState state)
        {
            var b = new StringBuilder();
            b.AppendLine("<b>Magazyn</b>");
            foreach (ResourceType type in ResourceEntry.Order)
            {
                if (type == ResourceType.Parts)
                    continue;
                ResourceStore store = state.Storehouse.Get(type);
                string line = $"{UiText.Resource(type, UiText.ResourceName(type))}: {StockAmount(state, type)}/{store.Capacity}";
                ResourceForecast forecast = Forecast(state, type);
                if (forecast != null)
                {
                    string days = forecast.DaysToEmpty.HasValue
                        ? $"starczy na {UiText.Days(forecast.DaysToEmpty.Value)}"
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
            b.Append(UiText.Colored(UiColors.MutedHex, "Prognoza liczy obecny przydział, racje i zapowiedziane wydarzenia."));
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
                b.Append("\n" + UiText.Colored(UiColors.MutedHex, "Jak zdjąć: ") + remedy);
            else if (!definition.IsNegative && definition.DurationDays.HasValue)
                b.Append("\n" + UiText.Colored(UiColors.MutedHex, "Trwa: ") + UiText.Days(definition.DurationDays.Value));
            return b.ToString();
        }

        // Jak pozbyć się złego statusu, z jego definicji: dawka, odpoczynek, opieka, czas. Dobry status: pusty tekst.
        public static string StatusRemedy(GameState state, StatusDefinition definition)
        {
            if (!definition.IsNegative)
                return "";
            var parts = new List<string>();
            if (definition.Id == StatusIds.Hunger)
                parts.Add($"pełna dawka {UiText.Resource(ResourceType.Food, "jedzenia")} wieczorem");
            if (definition.Id == StatusIds.Thirst)
                parts.Add($"pełna dawka {UiText.Resource(ResourceType.Water, "wody")} wieczorem");
            if (definition.RestDaysToRemove.HasValue)
                parts.Add($"{UiText.Days(SettlementUpgradeRules.RestDaysNeeded(state, definition).Value)} bez pracy");
            if (definition.RequiresCare)
                parts.Add("codziennie ktoś na Opiece w osadzie, inaczej rana się pogarsza");
            else if (definition.CareShortensDays > 0)
                parts.Add($"Opieka skraca o {UiText.Days(definition.CareShortensDays)}");
            if (definition.RestShortensDays > 0)
                parts.Add($"dzień wolny skraca o {UiText.Days(definition.RestShortensDays)}");
            if (definition.DurationDays.HasValue && !definition.RequiresCare)
                parts.Add(definition.DurationMaxDays.HasValue && definition.DurationMaxDays != definition.DurationDays
                    ? $"mija sam po {definition.DurationDays}-{definition.DurationMaxDays} dniach"
                    : $"mija sam po {UiText.AfterDays(definition.DurationDays.Value)}");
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
                : $"po {limit} dniach {next} (dzień {status.DaysActive}/{limit})";
            bool soon = (definition.IsCareable ? status.UntreatedDays : status.DaysActive) >= limit - 1;
            return "; " + (soon ? UiText.Colored(UiColors.DangerHex, text) : text);
        }

        public static string DaysLeft(int days)
        {
            return days == 1 ? "jeszcze 1 dzień" : $"jeszcze {days} dni";
        }

        private static string Ends(GameState state, ResidentStatus status)
        {
            StatusDefinition definition = status.Definition;
            if (definition.RequiresCare && status.DaysLeft.HasValue)
            {
                string untreated = status.UntreatedDays > 0
                    ? UiText.Colored(UiColors.DangerHex, $", bez opieki już {status.UntreatedDays} dni z rzędu")
                    : "";
                return $"jeszcze {status.DaysLeft} dni z opieką{untreated}";
            }
            if (status.DaysLeft.HasValue)
                return DaysLeft(status.DaysLeft.Value);
            if (definition.RestDaysToRemove.HasValue)
                return $"znika po {UiText.AfterDays(SettlementUpgradeRules.RestDaysNeeded(state, definition).Value)} z odpoczynkiem (jest {status.RestDays}/{SettlementUpgradeRules.RestDaysNeeded(state, definition)})";
            return "znika, gdy minie przyczyna (np. posiłek)";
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
                b.AppendLine(UiText.Colored(UiColors.MutedHex, "Brak statusów."));
            foreach (ResidentStatus status in resident.Statuses)
            {
                b.AppendLine($"{UiText.Status(status.Definition, UiText.StatusLabel(state, status))}: {StatusEffects(state, status.Definition)}; {StatusEnds(state, status)}");
                string remedy = StatusRemedy(state, status.Definition);
                if (remedy.Length > 0)
                    b.AppendLine(UiText.Colored(UiColors.MutedHex, "   jak zdjąć: ") + remedy);
            }

            b.AppendLine($"Dni pracy bez dnia wolnego: {resident.ConsecutiveWorkDays}/{state.Config.FatigueWorkDaysThreshold} (potem {UiText.Status(state.Content, StatusIds.Fatigue)})");
            if (StatusRules.IsProtected(state, resident))
                b.AppendLine($"Ochrona przed statusami z pracy do dnia {resident.ProtectedUntilDay}.");

            string tonight = TonightText(state, resident);
            if (tonight.Length > 0)
                b.Append("Dziś wieczorem (+ dojdzie, - zniknie): " + tonight);
            return b.ToString().TrimEnd();
        }

        // Cecha pełnym zdaniem: oczka na stanowiskach, zużycie i zdarzenia w labiryncie, z którymi radzi sobie lepiej.
        public static string TraitLine(GameState state, TraitDefinition trait)
        {
            if (trait == null)
                return "";
            var parts = new List<string>();
            if (trait.FoodPipBonus > 0)
                parts.Add($"+{trait.FoodPipBonus} oczko na kościach przy żywności");
            if (trait.WaterPipBonus > 0)
                parts.Add($"+{trait.WaterPipBonus} oczko na kościach przy wodzie");
            if (trait.WorkshopUpgradeSlots > 0)
                parts.Add($"+{trait.WorkshopUpgradeSlots} ulepszenie w przedmiocie z Warsztatu");
            if (trait.CarePipBonus > 0)
                parts.Add($"+{trait.CarePipBonus} oczko na kości w Opiece i Rozmowie");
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
                parts.Add("niższe wymaganie kości: " + string.Join(", ", relief));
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
            return count == 1 ? "kość" : "kości";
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
            b.AppendLine($"Kości na dziś: {available}");
            Expedition away = ExpeditionRules.ExpeditionOf(state, resident.Id, state.CurrentDay);
            if (away != null)
                b.AppendLine($"Cały dzień {UiExpeditionText.AwayLine(state, away)}.");
            b.AppendLine($"Bazowo: {config.DicePerResident}");
            foreach (StatusDefinition status in StatusRules.DicePenaltySources(resident))
                b.AppendLine($"{UiText.Status(status)}: -{status.DicePenalty}");
            if (StatusRules.DicePenaltySources(resident).Count > 0)
                b.AppendLine(UiText.Colored(UiColors.MutedHex,
                    $"Kara razem najwyżej -{config.MaxTotalDicePenalty}, zawsze co najmniej {config.MinDiceForAbleResident} {DiceWord(config.MinDiceForAbleResident)}."));
            int stressPips = StressRules.PipPenalty(config, resident);
            if (stressPips > 0)
                b.AppendLine($"{UiText.Stress(config, resident.Stress)}: -{stressPips} oczko na każdej kości");
            if (ActivityRules.IsDayOff(state, resident.Id))
                b.AppendLine("Dzień wolny: pozostałe kości dziś przepadają.");
            else
                b.AppendLine($"Wolne: {AssignmentRules.FreeDiceCount(state, resident.Id)}");
            ResidentDice dice = state.Dice.Of(resident.Id);
            if (dice != null && dice.RerollsLeft > 0)
                b.AppendLine($"Przerzuty: {dice.RerollsLeft} (przeciągnij wolną kość na znak przerzutu).");
            b.Append(UiText.Colored(UiColors.MutedHex, "Przeciągnij kość myszką na budynek. Kliknij położoną kość, żeby ją zabrać."));
            return b.ToString();
        }

        // ---------- Upuszczanie kości ----------

        // Krótko na tabliczce, nad którą gracz trzyma kość: co da (plon, koszt) albo czemu nie można jej tu położyć.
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
            return "cały dzień wolny";
        }

        private static string DropBlockedShort(GameState state, string targetId, AssignBlockReason reason)
        {
            switch (reason)
            {
                case AssignBlockReason.DieTooLow:
                    return $"za niska: {DiceRules.MinValue(state, targetId)}+";
                case AssignBlockReason.PositionFull:
                    return "pełne";
                case AssignBlockReason.DayOff:
                    return "ma wolne";
                case AssignBlockReason.HasWork:
                    return "już pracuje";
                case AssignBlockReason.CraftDay:
                    return "w Warsztacie";
                case AssignBlockReason.NoWorkshopOrder:
                    return "wybierz przedmiot";
                case AssignBlockReason.NeedsCraftsman:
                    return "za dużo ulepszeń";
                case AssignBlockReason.NobodyToTalkTo:
                    return "nie ma z kim";
                case AssignBlockReason.NotEnoughResources:
                    return "brak zapasu";
                case AssignBlockReason.BlockedByStatus:
                    return "status blokuje";
                case AssignBlockReason.ConflictWithPartner:
                    return "konflikt";
                default:
                    return "niedostępne";
            }
        }

        // ---------- Odpoczynek ----------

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
            return !days.HasValue ? "" : days == 1 ? " (1 dzień)" : $" ({days} dni)";
        }

        public static string RestHeader(GameState state)
        {
            GameContent content = state.Content;
            StatusDefinition rested = content.FindStatus(StatusIds.Rested);
            string restedText = rested != null ? $" ({StatusEffects(state, rested)})" : "";
            return $"<b>Odpoczynek</b>\nDowolna kość = cały dzień wolny osadnika. Pozostałe jego kości przepadają.\n"
                + $"{UiText.StressDelta(-SettlementUpgradeRules.DayOffRelief(state))} stresu, licznik dni pracy od zera.\n"
                + $"Dzień wolny + pełna dawka = {UiText.Status(content, StatusIds.Rested)}{RestedDays(state)}{restedText}.\n"
                + $"Zdejmuje {UiText.Status(content, StatusIds.Fatigue)}{RestDays(state, StatusIds.Fatigue)} i {UiText.Status(content, StatusIds.Exhaustion)}{RestDays(state, StatusIds.Exhaustion)}.";
        }

        // ---------- Stanowisko ----------

        // Krótki znacznik ryzyka na tabliczkę, np. "ryzyko 5%" (za kosc; szczegóły w podpowiedzi). Pusty dla stanowisk bez ryzyka.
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
            b.AppendLine($"1 oczko = {UiText.Amount(position.UnitsPerPip, position.Resource)}. Oczka wszystkich kości się sumują.");
            if (position.UpkeepAmount > 0)
                b.AppendLine($"Zużywa {UiText.Amount(UpkeepRules.Amount(state, position), position.UpkeepResource)} w dniu pracy. "
                    + $"Bez tego 1 oczko = {UiText.Amount(position.UnitsWithoutUpkeep, position.Resource)}.");
            if (position.HasDeposit)
                b.AppendLine($"{UiText.Resource(position.Resource, UiText.ResourceName(position.Resource))} {ResourceUse(state, position.Resource)}.");
            b.AppendLine($"Premia za sumę oczek: {UiText.Thresholds(state, position.Id)}.");
            if (position.PairBonus > 0)
                b.AppendLine($"Para kości z tym samym wynikiem: {UiText.Bonus("+" + position.PairBonus)}.");
            if (position.HighDieBonus > 0)
                b.AppendLine($"Każda wyrzucona {position.HighDieMin} lub więcej: {UiText.Bonus("+" + position.HighDieBonus)}.");
            int? deposit = state.Deposits.Left(position.Id);
            if (deposit.HasValue)
                b.AppendLine($"Złoże: {deposit}. Praca zabiera z niego tyle, ile daje plonu. Puste nie zamyka stanowiska, ale daje ono {state.Config.DepletedYieldPercent}% plonu.\n"
                    + $"Samo się nie odnawia: +{state.Config.DepositPerSector} za każdą zmapowaną strefę, w której leży {UiText.Resource(position.Resource, ResourceWords.Accusative(position.Resource))}.");
            b.AppendLine($"Limit: {position.DiceLimitPerDay} kości dziennie (wszyscy razem).");
            AppendStation(b, state, position);
            StatusDefinition risk = position.RiskStatusId != null ? state.Content.FindStatus(position.RiskStatusId) : null;
            if (risk != null)
            {
                int perPoint = (int)System.Math.Round(state.Config.RiskChancePerDie * 100f);
                b.Append($"{UiText.Colored(UiColors.DangerHex, "Ryzyko")}: {UiText.Status(risk)}, {perPoint}% za każdą kość ({StatusEffects(state, risk)}).");
            }
            return b.ToString().TrimEnd();
        }

        // Całe stanowisko: oczka wszystkich razem, premia progu, wydarzenia i co dalej.
        private static void AppendStation(StringBuilder b, GameState state, PositionDefinition position)
        {
            StationYield station = ProductionRules.Station(state, position.Id);
            b.AppendLine($"Razem na stanowisku: {station.Pips} oczek{(station.Bonus > 0 ? $", premia {UiText.Bonus("+" + station.Bonus)}" : "")}");
            if (station.SpecialBonus > 0)
                b.AppendLine($"Premia za wyniki kości: {UiText.Bonus("+" + station.SpecialBonus)}");
            if (station.DepletedLoss > 0)
                b.AppendLine($"Wyczerpane złoże: {UiText.Colored(UiColors.WarningHex, "-" + station.DepletedLoss)}");
            if (station.EventBonus != 0)
                b.AppendLine($"Wydarzenia ({EventNamesAffecting(state, position.Resource)}): {UiText.Bonus(Signed(station.EventBonus))}");
            b.AppendLine($"Plon: <b>{UiText.Amount(station.Total, position.Resource)}</b> ({UiText.NextThresholdText(station)})");
        }

        // ---------- Czynności (np. Ognisko) ----------

        public static string ActionHeader(GameState state, ActionDefinition action)
        {
            return $"<b>{action.Name}</b>\n{ActionDescription(state, action)}";
        }

        // Zasady Warsztatu, co powstanie dziś i co już czeka na wyprawę.
        private static void AppendWorkshop(StringBuilder b, GameState state)
        {
            b.AppendLine("Jedna osoba na cały dzień robi albo naprawia jeden przedmiot na wyprawę, gotowy wieczorem. Zdejmuje to z niej "
                + $"{UiText.Status(state.Content, StatusIds.Fatigue)} i nie liczy się jako dzień pracy.");
            b.AppendLine("Kliknij Warsztat, żeby wybrać przedmiot i osobę.");
            EquipmentDefinition item = WorkshopRules.Item(state, state.WorkshopOrder);
            if (item != null)
                b.AppendLine($"Wybrane: <b>{item.Name}</b> ({UiWorkshopText.Recipe(state.Content, item)}).");
            PartDefinition part = WorkshopRules.MadePart(state, state.WorkshopOrder);
            if (part != null)
                b.AppendLine($"Wybrane: <b>{part.Name}</b> według schematu ({UiWorkshopText.PartCost(state)}).");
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
                b.AppendLine($"{UiText.StressDelta(-action.StressRelief)} stresu każdemu w osadzie.");
            int stock = state.Storehouse.Get(action.CostResource).CurrentAmount;
            string min = action.MinDieValue > 1 ? $"kość {action.MinDieValue}+" : "dowolna kość";
            b.AppendLine(action.CostPerDie > 0
                ? $"Koszt: {min} i {UiText.Amount(action.CostPerDie, action.CostResource)} (w magazynie {stock})."
                : $"Koszt: {min}.");
            b.Append($"Najwyżej {action.DiceLimitPerDay} kości dziennie na całą osadę.");
            return b.ToString();
        }

        // Opieka: kto ją dostanie w kolejności i co daje (GDD 4.6).
        private static string CareDescription(GameState state, ActionDefinition care)
        {
            var b = new StringBuilder();
            b.AppendLine($"Kość {care.MinDieValue}+ = opieka nad 1 rannym na dziś. Najpierw ci, którym grozi śmierć.");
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
                $"Ciężko ranny pod opieką zużywa 1 lek dziennie, jeśli jest (w magazynie {medicine}), i goi się dzień szybciej."));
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
                return $"strata {definition.CounteredFoodLossPercent}% zamiast {definition.FoodLossPercent}% {UiText.Resource(ResourceType.Food, "żywności")}";
            if (definition.EveningStatusId != null)
                return $"{UiText.Status(state.Content, definition.EveningStatusId)}: {definition.CounteredStatusCount} osoba zamiast {definition.EveningStatusCount}";
            if (definition.NightStatusId != null)
                return $"nikt nie dostanie statusu {UiText.Status(state.Content, definition.NightStatusId)}";
            return $"dziś zużycie {UiText.Resource(ResourceType.Water, "wody")} nie rośnie";
        }

        // Jak przygotować się na zapowiedziane wydarzenie, np. "Ognisko: dowolna kosc i 4 drewna"; pusty, gdy nie ma odpowiedzi.
        public static string Preparation(GameState state, SettlementEventDefinition definition)
        {
            ActionDefinition action = state.Content.FindAction(definition.CounterActionId);
            if (action == null)
                return "";
            string die = action.MinDieValue > 1 ? $"kość {action.MinDieValue}+" : "dowolna kość";
            string cost = action.CostPerDie > 0 ? $" i {action.CostPerDie} {ResourceWords.Genitive(action.CostResource)}" : "";
            return $"Odpowiedź: {action.Name} ({die}{cost})";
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
                parts.Add($"{Signed(definition.FoodProductionPercent)}% produkcji {UiText.Resource(ResourceType.Food, "żywności")}");
            if (definition.WaterProductionPercent != 0)
                parts.Add($"{Signed(definition.WaterProductionPercent)}% produkcji {UiText.Resource(ResourceType.Water, "wody")}");
            if (definition.WaterConsumptionPercent != 0)
                parts.Add($"{Signed(definition.WaterConsumptionPercent)}% zużycia {UiText.Resource(ResourceType.Water, "wody")}");
            if (definition.FoodLossPercent != 0)
                parts.Add($"traci się {definition.FoodLossPercent}% {UiText.Resource(ResourceType.Food, "żywności")} z magazynu");
            if (definition.EveningStatusId != null)
                parts.Add($"{UiText.Status(state.Content, definition.EveningStatusId)} u {definition.EveningStatusCount} osób");
            if (definition.NightStatusId != null)
                parts.Add($"w nocy {definition.NightStatusChancePercent}% szansy na {UiText.Status(state.Content, definition.NightStatusId)} u każdego");
            return string.Join("; ", parts);
        }

        // ---------- Stres ----------

        // Okienko nad wskaźnikiem stresu: skala, skutki progów, co podnosi i co obniża.
        public static string Stress(GameState state)
        {
            GameConfig config = state.Config;
            var b = new StringBuilder();
            b.AppendLine($"{UiText.StressIcon} <b>Stres 0-{config.MaxStress}%</b>");
            b.AppendLine($"Od {config.StressPipPenaltyMin}%: -{config.StressPipPenalty} oczko na każdej kości.");
            b.AppendLine($"Od {config.StressFearMin}%: <b>Strach</b>, nie pójdzie na wyprawę.");
            b.AppendLine($"Dwie osoby z {config.ConflictStressMin}%+ rano w osadzie: {UiText.Status(state.Content, StatusIds.Conflict)}.");
            b.AppendLine(UiText.Colored(UiColors.MutedHex, "Rośnie: ")
                + $"dzień w labiryncie +{config.StressFromLabyrinthDay} (o {config.StressLessPerExtraMember} mniej za każdą osobę ponad {config.MinCrewSize}), "
                + $"noc tam +{config.StressFromLabyrinthNight} (w groźnej strefie +{config.StressFromDangerousNight}), zajęcie się zdarzeniem, "
                + $"wieczór bez jedzenia lub wody +{config.StressFromShortage}, śmierć towarzysza +{config.StressFromCompanionDeath}.");
            b.Append(UiText.Colored(UiColors.MutedHex, "Spada: ") + $"spokojna noc w osadzie -{config.StressReliefQuietNight}, dzień wolny -{SettlementUpgradeRules.DayOffRelief(state)}");
            foreach (ActionDefinition action in state.Content.Actions)
            {
                if (action.StressRelief > 0)
                    b.Append($", {action.Name} -{action.StressRelief} ({(action.Kind == ActionKind.Talk ? "jedna osoba" : "cała osada")})");
            }
            return b.Append(".").ToString();
        }

        // Skutek obecnego stresu osoby, np. ": -1 oczko, Strach (bez wypraw)"; pusty, gdy nic.
        private static string StressEffectNow(GameConfig config, Resident resident)
        {
            var parts = new List<string>();
            int pips = StressRules.PipPenalty(config, resident);
            if (pips > 0)
                parts.Add($"-{pips} oczko na każdej kości");
            if (StressRules.IsAfraid(config, resident))
                parts.Add("Strach (nie idzie na wyprawę)");
            return parts.Count > 0 ? ": " + string.Join(", ", parts) : "";
        }

        // Dlaczego wydarzenie warunkowe grozi teraz (pasek ryzyka, GDD 4.9).
        public static string RiskReason(SettlementEventDefinition definition)
        {
            switch (definition.Condition)
            {
                case EventCondition.LargeFoodStock: return "duży zapas żywności";
                case EventCondition.FoodSpoiledOrWaterMissing: return "dużo zepsutej żywności albo brak wody";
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
                return $"<b>Racje</b>\n{UiText.Resource(ResourceType.Food, "Jedzenia")} i {UiText.Resource(ResourceType.Water, "wody")} starczy dla wszystkich: każdy dostanie pełną dawkę.";
            string state0 = resident.RationReserved ? "zaznaczony: dostanie pełną dawkę przed innymi" : "niezaznaczony: je, jeśli zostanie po zaznaczonych";
            return "<b>Racje przy niedoborze</b>\n"
                + $"{resident.Name}: {state0}.\n"
                + "Zaznaczyć można tylko tylu, ilu da się w pełni wyżywić i napoić.\n"
                + $"Kto nie dostanie pełnej dawki, dostaje {UiText.Status(state.Content, StatusIds.Hunger)} lub {UiText.Status(state.Content, StatusIds.Thirst)} (-1 kość).";
        }

        // ---------- Pomocnicze ----------

        public static int RiskPercent(GameState state, Resident resident, string targetId)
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
