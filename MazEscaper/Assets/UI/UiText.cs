using System.Collections.Generic;
using Core;

namespace UI
{
    /// <summary>
    /// Rola: nazwy pojęć z Core do wyświetlenia graczowi (faza, zasób, efekty cechy, status).
    /// Jedno miejsce wyróżniania: status zawsze pogrubiony w kolorze (czerwony zły, zielony dobry),
    /// zasób zawsze z ikonką (sprite z TMP Sprite Asset "ResourceIcons"; na razie kwadraty-placeholdery).
    /// Bez polskich znaków, dopóki czcionka TMP nie ma ogonków.
    /// Zmienia: nic (zamienia wartość enuma na tekst).
    /// Używane przez: widoki.
    /// </summary>
    public static class UiText
    {
        public static string PhaseName(Phase phase)
        {
            switch (phase)
            {
                case Phase.Day: return "Dzien";
                case Phase.Evening: return "Wieczor";
                default: return phase.ToString();
            }
        }

        // Efekty cechy w skrócie, np. "+25% zywnosci" albo "-25% zuzycia". Cecha bez efektu daje "".
        public static string TraitEffects(TraitDefinition trait)
        {
            if (trait == null)
                return "";

            var parts = new List<string>();
            if (trait.FoodPipBonus != 0)
                parts.Add($"+{trait.FoodPipBonus} {Resource(ResourceType.Food, "zywnosc")}");
            if (trait.WaterPipBonus != 0)
                parts.Add($"+{trait.WaterPipBonus} {Resource(ResourceType.Water, "woda")}");
            if (trait.WorkshopUpgradeSlots != 0)
                parts.Add($"+{trait.WorkshopUpgradeSlots} ulepszenie");
            if (trait.CarePipBonus != 0)
                parts.Add($"+{trait.CarePipBonus} opieka");
            if (trait.ConsumptionReduction != 0)
                parts.Add($"-{trait.ConsumptionReduction} zuzycia");
            return string.Join(", ", parts);
        }

        // Krótko do wiersza: nazwa i dni (bez stanowiska i postępu odpoczynku, te są w podpowiedzi).
        public static string StatusShort(ResidentStatus status)
        {
            string days = status.DaysLeft.HasValue ? $" {status.DaysLeft}d" : "";
            return Status(status.Definition) + days;
        }

        // Najkrócej, do ciasnych wierszy: ikonka i dni ("[ikonka]2d"); po najechaniu okienko z opisem (TmpLinkTooltip).
        public static string StatusCompact(ResidentStatus status)
        {
            string days = status.DaysLeft.HasValue ? $"{status.DaysLeft}d" : "";
            return StatusLink(status.Definition, StatusIcon(status.Definition) + days);
        }

        public const string StatusSpriteAsset = "StatusIcons";
        public const string StatusLinkPrefix = "status:";

        // Ikonka rodziny statusu (tag TMP <sprite>, nazwa sprite'a = FamilyId); wyższy stopień z cyfrą w indeksie górnym.
        // Kolor należy tylko do tej rodziny (UiIconPalette).
        public static string StatusIcon(StatusDefinition definition)
        {
            if (!UiIconPalette.Statuses.ContainsKey(definition.FamilyId))
                return "";
            string level = definition.Level > 1 ? $"<sup>{definition.Level}</sup>" : "";
            return $"<sprite=\"{StatusSpriteAsset}\" name=\"{definition.FamilyId}\">{level}";
        }

        public const string StressLink = "stress:";

        // Stres osadnika: ikonka i "Stres 40%", jako link do opisu (UiTooltips.Stress). Wszędzie w grze ten sam zapis.
        // Od progu gorszych kości żółty, od progu Strachu czerwony; niżej wyciszony.
        public static string Stress(GameConfig config, int stress)
        {
            return StressLabel(config, stress, "Stres ");
        }

        // "1 dzien", "3 dni": ile coś trwa.
        public static string Days(int count)
        {
            return count == 1 ? "1 dzien" : $"{count} dni";
        }

        // "1 dniu", "3 dniach": po ilu dniach coś mija.
        public static string AfterDays(int count)
        {
            return count == 1 ? "1 dniu" : $"{count} dniach";
        }

        // Najkrócej, do ciasnych miejsc (kafelek ekipy): sama ikonka i "40%", ten sam kolor i opis.
        public static string StressCompact(GameConfig config, int stress)
        {
            return StressLabel(config, stress, "");
        }

        private static string StressLabel(GameConfig config, int stress, string word)
        {
            string color = stress >= config.StressFearMin ? UiColors.DangerHex
                : stress >= config.StressPipPenaltyMin ? UiColors.WarningHex
                : UiColors.MutedHex;
            return $"<link=\"{StressLink}\">{StressIcon}<space=0.15em>{Colored(color, $"{word}{stress}%")}</link>";
        }

        public static string StressIcon
        {
            get { return $"<sprite=\"{StatusSpriteAsset}\" name=\"{UiIconPalette.Stress}\">"; }
        }

        // Zmiana stresu na dziś wieczór, np. "+20% [ikonka]"; spadek na zielono (dobre dla osoby).
        public static string StressDelta(int delta)
        {
            string value = delta > 0 ? $"+{delta}%" : Colored(UiColors.PositiveStatusHex, $"{delta}%");
            return $"<link=\"{StressLink}\">{value} {StressIcon}</link>";
        }

        public static string StressReasonText(StressReason reason)
        {
            switch (reason)
            {
                case StressReason.Shortage: return "brak jedzenia lub wody";
                case StressReason.DangerousNight: return "noc w groznej strefie";
                case StressReason.CompanionDeath: return "smierc towarzysza";
                case StressReason.LabyrinthDay: return "dzien w labiryncie";
                case StressReason.LabyrinthNight: return "noc w labiryncie";
                case StressReason.LabyrinthEvent: return "zdarzenie w labiryncie";
                case StressReason.QuietNight: return "spokojna noc w osadzie";
                case StressReason.Talk: return "Rozmowa";
                case StressReason.DayOff: return "dzien wolny";
                case StressReason.Campfire: return "Ognisko";
                case StressReason.ModestPortion: return "skromna porcja";
                case StressReason.LavishPortion: return "obfita porcja";
                case StressReason.WishFulfilled: return "spelnione pragnienie";
                default: return "";
            }
        }

        // Sama ikonka jako link (ciasne miejsca: komórki, kary kości); status bez ikonki: nazwa.
        public static string StatusIconOnly(StatusDefinition definition)
        {
            string icon = StatusIcon(definition);
            return icon.Length > 0 ? StatusLink(definition, icon) : Status(definition);
        }

        // Fragment tekstu jako link TMP do statusu: najechanie pokazuje okienko z opisem nad nim.
        public static string StatusLink(StatusDefinition definition, string inner)
        {
            return $"<link=\"{StatusLinkPrefix}{definition.Id}\">{inner}</link>";
        }

        // Ikonka i nazwa statusu pogrubieniem, jako link do opisu. Wszędzie w grze ten sam zapis.
        // Dobry status na zielono; zły bez koloru, chyba że zagraża życiu (czerwień = zagrożenie, UiColors).
        // label: inny tekst w tym samym stylu.
        public static string Status(StatusDefinition definition, string label = null)
        {
            string text = label ?? definition.Name;
            string icon = StatusIcon(definition);
            string name = !definition.IsNegative ? $"<b><color={UiColors.PositiveStatusHex}>{text}</color></b>"
                : definition.RequiresCare ? $"<b><color={UiColors.DangerHex}>{text}</color></b>"
                : $"<b>{text}</b>";
            return StatusLink(definition, icon.Length > 0 ? $"{icon}<space=0.15em>{name}" : name);
        }

        // Status po id z treści (np. Głód w opisie racji); brak w treści = samo id.
        public static string Status(GameContent content, string statusId)
        {
            StatusDefinition definition = content.FindStatus(statusId);
            return definition != null ? Status(definition) : statusId;
        }

        // ---------- Zasoby ----------

        public const string IconSpriteAsset = "ResourceIcons";

        // Ikonka zasobu (tag TMP <sprite>). Zasoby bez ikonki: pusty tekst.
        public static string ResourceIcon(ResourceType type)
        {
            string name = IconName(type);
            return name != null ? $"<sprite=\"{IconSpriteAsset}\" name=\"{name}\">" : "";
        }

        // Słowo o zasobie (w dowolnej odmianie) z ikonką przed nim, np. ikonka + "zywnosci".
        public static string Resource(ResourceType type, string word)
        {
            string icon = ResourceIcon(type);
            return icon.Length > 0 ? $"{icon}<space=0.15em>{word}" : word;
        }

        private static string IconName(ResourceType type)
        {
            switch (type)
            {
                case ResourceType.Food: return "food";
                case ResourceType.Water: return "water";
                default: return null;
            }
        }

        // Status z tym, co gracz musi wiedzieć: ile dni zostało, ile odpoczynku brakuje, którego stanowiska dotyczy.
        // Czego dotyczy status: stanowisko (Wprawa) albo mieszkaniec (Konflikt).
        public static string TargetName(GameState state, ResidentStatus status)
        {
            if (status.Definition.BlocksWorkWithTarget && int.TryParse(status.TargetId, out int residentId))
            {
                Resident resident = AssignmentRules.FindResident(state, residentId);
                return resident != null ? resident.Name : status.TargetId;
            }
            PositionDefinition position = state.Content.FindPosition(status.TargetId);
            return position != null ? position.Name : status.TargetId;
        }

        public static string StatusLabel(GameState state, ResidentStatus status)
        {
            StatusDefinition definition = status.Definition;
            string label = definition.Name;
            if (status.TargetId != null)
                label += ": " + TargetName(state, status);
            if (status.DaysLeft.HasValue)
                label += $" {status.DaysLeft}d";
            else if (definition.RestDaysToRemove.HasValue)
                label += $" odp {status.RestDays}/{SettlementUpgradeRules.RestDaysNeeded(state, definition)}";
            return label;
        }

        // "6 oczek", "24 oczka".
        public static string Pips(int count)
        {
            int last = count % 10;
            bool few = last >= 2 && last <= 4 && (count % 100 < 12 || count % 100 > 14);
            return $"{count} {(count == 1 ? "oczko" : few ? "oczka" : "oczek")}";
        }

        // Progi premii stanowiska razem z ulepszeniem osady, np. "6: +3 · 12: +8 · 18: +15".
        public static string Thresholds(GameState state, string positionId)
        {
            var parts = new List<string>();
            foreach (YieldThreshold threshold in state.Config.YieldThresholds)
                parts.Add($"{threshold.Pips}: +{ProductionRules.BonusFor(state, positionId, threshold.Pips)}");
            return string.Join(" · ", parts);
        }

        // Plon stanowiska: "28 +5 = 33 zyw" (surowiec z oczek, premia progu, razem); bez premii samo "4 zyw".
        public static string StationText(StationYield station)
        {
            int extra = station.Bonus + station.EventBonus;
            return extra == 0
                ? Amount(station.Total, station.Resource)
                : $"{station.Base} {Bonus(extra.ToString("+0;-0"))} = {Amount(station.Total, station.Resource)}";
        }

        // Ile oczek brakuje do następnego progu, np. "jeszcze 4 do +15".
        public static string NextThresholdText(StationYield station)
        {
            return station.HasNext ? $"jeszcze {station.PipsToNext} do +{station.NextBonus}" : "najwyzszy prog";
        }

        // Oczka osoby na stanowisku: "9" bez premii, "9 +2" z premią cechy albo statusu. Zero kości: pusty tekst.
        public static string ProductionText(ProductionBreakdown breakdown)
        {
            if (breakdown.Base == 0)
                return "";
            int bonus = breakdown.Total - breakdown.Base;
            return bonus == 0 ? $"{breakdown.Base} oczek" : $"{breakdown.Base} {Bonus(bonus.ToString("+0;-0"))} oczek";
        }

        // Liczba z jednostką i ikonką, np. "30 [ikonka]zyw".
        public static string Amount(int amount, ResourceType type)
        {
            return $"{amount} {Resource(type, ResourceShort(type))}";
        }

        public static string Bonus(string text)
        {
            return $"<color={UiColors.BonusHex}>{text}</color>";
        }

        public static string Colored(string hex, string text)
        {
            return $"<color={hex}>{text}</color>";
        }

        // Jednostki zasobu w skrócie do nagłówków (np. "30 zyw").
        public static string ResourceShort(ResourceType type)
        {
            switch (type)
            {
                case ResourceType.Food: return "zyw";
                case ResourceType.Water: return "wody";
                case ResourceType.Wood: return "drewna";
                case ResourceType.Stone: return "kamienia";
                case ResourceType.Parts: return "czesci";
                case ResourceType.Medicine: return "lekow";
                default: return type.ToString();
            }
        }

        private static string Percent(int value)
        {
            return value.ToString("+0;-0;0") + "%";
        }

        // Co zrobi przycisk zmiany fazy w danej fazie.
        public static string NextPhaseAction(Phase phase)
        {
            switch (phase)
            {
                case Phase.Day: return "Zakoncz dzien";
                case Phase.Evening: return "Nowy dzien";
                default: return "Dalej";
            }
        }

        // Czego gracz nie zrobił w tej fazie (PhaseReadiness), jednym zdaniem.
        public static string TodoText(GameState state, PhaseTodo todo)
        {
            switch (todo)
            {
                case PhaseTodo.UnspentDice:
                    var names = new System.Collections.Generic.List<string>();
                    foreach (Resident resident in PhaseReadiness.ResidentsWithUnspentDice(state))
                        names.Add($"{resident.Name} {AssignmentRules.FreeDiceCount(state, resident.Id)}");
                    return "Niepolozone kosci: " + string.Join(", ", names) + ".";
                case PhaseTodo.ExpeditionNotPlanned:
                    return "Mozna wyslac wyprawe, a zadna nie jest zaplanowana.";
                default:
                    return "";
            }
        }

        // To samo w dwóch, trzech słowach: dymek nad przyciskiem końca dnia.
        public static string TodoShort(GameState state, PhaseTodo todo)
        {
            switch (todo)
            {
                case PhaseTodo.UnspentDice:
                    int count = 0;
                    foreach (Resident resident in PhaseReadiness.ResidentsWithUnspentDice(state))
                        count += AssignmentRules.FreeDiceCount(state, resident.Id);
                    return $"Wolne kosci: {count}";
                case PhaseTodo.ExpeditionNotPlanned:
                    return "Wyprawa niezaplanowana";
                default:
                    return "";
            }
        }

        // Pierwsza litera wielka; tekst zaczynający się od znacznika koloru zostaje bez zmian.
        public static string Capitalized(string text)
        {
            return text.Length > 0 ? char.ToUpperInvariant(text[0]) + text.Substring(1) : text;
        }

        // "Lina", "Lina i Lom", "Lina, Lom i Hak"
        public static string Listed(IReadOnlyList<string> names)
        {
            string text = "";
            for (int i = 0; i < names.Count; i++)
                text += (i == 0 ? "" : i == names.Count - 1 ? " i " : ", ") + names[i];
            return text;
        }

        public static string ResourceName(ResourceType type)
        {
            switch (type)
            {
                case ResourceType.Food: return "Zywnosc";
                case ResourceType.Water: return "Woda";
                case ResourceType.Wood: return "Drewno";
                case ResourceType.Stone: return "Kamien";
                case ResourceType.Parts: return "Czesci";
                case ResourceType.Medicine: return "Leki";
                default: return type.ToString();
            }
        }
    }
}
