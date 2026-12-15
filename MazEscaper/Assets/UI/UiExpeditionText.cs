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
            return mission == MissionType.Mapping ? "Mapowanie" : "Zbieranie";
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
            if (!sector.IsKnown)
            {
                bool frontier = LabyrinthRules.IsFrontier(state.Labyrinth, sector);
                return frontier ? $"{label}\n<size=150%>?</size>{marker}" : "";
            }
            string loot = sector.LootRemaining > 0
                ? UiText.Amount(sector.LootRemaining, sector.LootResource)
                : UiText.Colored(UiColors.MutedHex, "pusto");
            return $"{label} {ThreatMarks(sector.Threat)}\n{loot}{marker}";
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

        public static string BlockReasonText(GameState state, ExpeditionBlockReason reason)
        {
            GameConfig config = state.Config;
            switch (reason)
            {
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

        // Ocena planu: czas z rozbiciem i marginesem, dni, zapasy, ryzyko, łup.
        public static string Estimate(GameState state, ExpeditionPlan plan, ExpeditionEstimate estimate)
        {
            var b = new StringBuilder();
            string action = plan.Mission == MissionType.Mapping ? "mapowanie" : "przeszukanie";
            int limit = estimate.Budget * estimate.Days;
            b.AppendLine($"Czas: dojscie {estimate.TravelTime} + {action} {estimate.ActionTime} + powrot {estimate.TravelTime}"
                + $" = <b>{estimate.TotalTime}</b>/{limit}");
            if (estimate.Days > 1)
                b.AppendLine($"Nocleg w labiryncie: {estimate.Days} dni, noc daje {UiText.Status(state.Content, StatusIds.Fatigue)}.");
            else
                b.AppendLine($"Powrot wieczorem dnia {estimate.ReturnDay}.");

            int margin = limit - estimate.TotalTime;
            string marginText = $"Zapas czasu: {margin} (zgubienie drogi zabiera {state.Config.AccidentTimeCost})";
            b.AppendLine(margin < state.Config.AccidentTimeCost
                ? UiText.Colored(UiColors.DangerHex, marginText + ": wypadek = nocleg") : marginText);

            string days = estimate.SupplyDays == 1 ? "1 dzien" : $"{estimate.SupplyDays} dni";
            b.AppendLine($"Zapasy z magazynu ({days}): {UiText.Amount(estimate.Food, ResourceType.Food)}, "
                + UiText.Amount(estimate.Water, ResourceType.Water));

            string risk = estimate.AccidentChance.HasValue
                ? $"{UiText.Colored(UiColors.DangerHex, $"Ryzyko {Percent(estimate.AccidentChance.Value)}")} zgubienia drogi"
                : $"{UiText.Colored(UiColors.DangerHex, "Ryzyko")} nieznane (sektor niezmapowany)";
            b.AppendLine(risk);

            if (plan.Mission == MissionType.Gathering && estimate.LootMax > 0)
            {
                Sector target = state.Labyrinth.Get(plan.Target);
                string range = estimate.LootMin == estimate.LootMax ? $"{estimate.LootMax}" : $"{estimate.LootMin}-{estimate.LootMax}";
                b.Append($"Spodziewany lup: {range} {UiText.Resource(target.LootResource, UiText.ResourceShort(target.LootResource))}");
            }
            else if (plan.Mission == MissionType.Mapping)
            {
                b.Append(UiText.Colored(UiColors.MutedHex, "Mapowanie odkryje zagrozenie, surowiec i przejscia sektora."));
            }
            return b.ToString().TrimEnd();
        }

        // Stan wyprawy, która już jest zaplanowana albo w drodze.
        public static string ActiveExpedition(GameState state, Expedition expedition)
        {
            string team = MemberNames(state, expedition);
            string mission = MissionName(expedition.Mission).ToLowerInvariant();
            if (expedition.DepartureDay > state.CurrentDay)
                return $"<b>Wyprawa zaplanowana</b>: {mission} {expedition.Target.Label}\nEkipa: {team}\n"
                    + $"Wyrusza rano dnia {expedition.DepartureDay}, powrot wieczorem dnia {expedition.ReturnDay}.";
            return $"<b>Ekipa w labiryncie</b>: {mission} {expedition.Target.Label}\nEkipa: {team}\n"
                + $"Powrot spodziewany wieczorem dnia {expedition.PlannedReturnDay}.";
        }

        // Raport ekspedycji (GDD 3.7) do raportu wieczornego.
        public static string Result(GameState state, Expedition expedition)
        {
            ExpeditionResult result = expedition.Result;
            var lines = new List<string>();
            string head = $"<b>Wyprawa {expedition.Target.Label}</b> ({MemberNames(state, expedition)}): ";
            if (result.Mapped)
            {
                Sector sector = state.Labyrinth.Get(expedition.Target);
                lines.Add(head + $"sektor zmapowany, zagrozenie {ThreatName(sector.Threat)}, "
                    + $"do zebrania {UiText.Amount(sector.LootRemaining, sector.LootResource)}");
            }
            else
            {
                string loot = $"przyniesiono {UiText.Amount(result.LootFound, result.LootResource)}";
                if (result.LootStored < result.LootFound)
                    loot += UiText.Colored(UiColors.DangerHex, $" (przepadlo {result.LootFound - result.LootStored}: pelny magazyn)");
                lines.Add(head + loot);
            }
            if (result.Accident)
                lines.Add(UiText.Colored(UiColors.DangerHex, "Ekipa zabladzila") + (result.Nights > 0 && expedition.ReturnDay > expedition.PlannedReturnDay
                    ? ": nieplanowany nocleg" : ", ale zdazyla wrocic"));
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
