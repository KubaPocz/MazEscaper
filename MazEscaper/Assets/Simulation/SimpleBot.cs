using System;
using System.Collections.Generic;
using Core;

namespace Simulation
{
    /// <summary>
    /// Rola: prosty bot do balansu (Część 7). Gra rozsądnie, ale bez przewidywania:
    /// - Dzień: opieka nad rannymi (najniższa kość 4+), dni wolne przed zmęczeniem i strachem, rozmowa i ognisko, gdy stres
    ///   zaczyna szkodzić (ognisko zawsze w Mroźną noc), warsztat, przerzut kości 1-3, reszta kości tam, gdzie dadzą
    ///   najwięcej względem zapasu surowca (z progami sumy oczek).
    /// - Wieczór: wyprawa, jeśli zostaje zapas na co najmniej PlayStyle.ReserveDays dni (ostrożność gracza). Kolejność celów:
    ///   ucieczka całą osadą (znane, otwarte Wyjście), Komora z elementem, sektor do zmapowania wg strategii eksploracji,
    ///   na końcu zbieranie surowca, którego brakuje.
    /// - Ekipa: kogo, mówi ICrewPolicy; ile osób, zależy od misji (Komora i zbieranie większa ekipa, jeśli starcza zapasów).
    ///   crewSize narzuca wielkość każdej ekipy (pomiar).
    /// - Decyzje w labiryncie: opcja o najlepszej wartości (OptionValue) po odjęciu czasu, stresu i zużytego przedmiotu.
    /// - Warsztat i wyposażenie wyprawy: WorkshopPlanner. Ulepszenia osady (tylko styl budowniczy): ConstructionPlanner, na budowę idą kości 1-3.
    /// - Porcja: obfita przy nadwyżce żywności i stresie, skromna, gdy zapas się kończy. Racji nie wybiera (domyślna kolejność z RationRules).
    /// - Na wydarzenie odpowiada zawsze, gdy ma kość i materiał, chyba że osada jest zabezpieczona ulepszeniem.
    /// Wybór sektora do zmapowania daje strategia eksploracji (domyślnie BlindExploration, czyli wiedza gracza).
    /// </summary>
    public class SimpleBot : IBot
    {
        // Dzień w Warsztacie to dzień bez produkcji jednej osoby: dopiero przy takim zapasie.
        private const int CraftReserveDays = 2;
        private const int LargeCrewReserveDays = 1;
        private const int LargeCrew = 3;
        // Średni stres osady, od którego warto palić drewno, i stres osoby, od którego warto z nią porozmawiać.
        private const int CampfireStress = 25;
        private const int TalkStress = 35;
        private const int LowDie = 3;
        // Porcje: obfita, gdy zostaje zapas na tyle dni i osada ma stres; skromna, gdy zostaje mniej niż ModestDays.
        private const double LavishDays = 3;
        private const int LavishStress = 15;
        private const double ModestDays = 1;
        private const int ModestMaxStress = 40;
        // Drewno i kamień: przy mniejszym zapasie warte tyle, co żywność na MaterialDays dni; powyżej tylko wolne kości.
        private const int MaterialWanted = 20;
        private const double MaterialDays = 4;
        private const double SpareMaterialDays = 100;

        private readonly IExplorationPolicy exploration;
        private readonly ICrewPolicy crewPolicy;
        private readonly PlayStyle style;
        private readonly int crewSize;

        public SimpleBot(IExplorationPolicy exploration = null, int crewSize = 0,
            ICrewPolicy crewPolicy = null, PlayStyle style = null)
        {
            this.exploration = exploration ?? new BlindExploration();
            this.crewPolicy = crewPolicy ?? new MatchedCrew();
            this.style = style ?? PlayStyle.Careful;
            this.crewSize = crewSize;
        }

        public string Name
        {
            get { return $"SimpleBot ({exploration.Name}, {crewPolicy.Name}, {style.Name})"; }
        }

        public IEnumerable<ICommand> Commands(GameState state)
        {
            if (state.StartingKits.Count > 0)
                yield return WorkshopPlanner.StartingKit(state);

            // Decyzje w labiryncie blokują fazę, więc są pierwsze w każdej fazie.
            Expedition waiting;
            while ((waiting = ExpeditionEventRules.PendingDecision(state)) != null)
                yield return BestChoice(state, waiting);

            if (state.Phase == Phase.Day)
            {
                foreach (ICommand command in Assign(state))
                    yield return command;
            }
            else if (state.Phase == Phase.Evening)
            {
                ExpeditionPlan plan = ChooseExpedition(state);
                if (plan != null)
                    yield return new PlanExpeditionCommand(plan);
            }
        }

        // ---------- przydział kości ----------

        private IEnumerable<ICommand> Assign(GameState state)
        {
            // Dzień wolny najpierw: zajmuje cały dzień, więc nie da się go dodać po położeniu kości na pracy.
            foreach (Resident resident in DaysOff(state))
                yield return Suggested(state, resident, AssignmentPlan.RestId);

            ActionDefinition care = CareRules.CareAction(state.Content);
            foreach (Resident resident in ExpeditionRules.AtHome(state))
            {
                if (care != null && AssignmentRules.CanAssignAny(state, resident.Id, care.Id))
                    yield return Suggested(state, resident, care.Id);
            }

            if (StockDays(state, ResourceType.Food) >= CraftReserveDays && StockDays(state, ResourceType.Water) >= CraftReserveDays)
            {
                foreach (ICommand command in WorkshopPlanner.Craft(state))
                    yield return command;
                SettlementUpgradeDefinition wanted = style.BuildsUpgrades ? ConstructionPlanner.Wanted(state) : null;
                if (wanted != null && SettlementUpgradeRules.BlockReason(state, wanted.Id) == ConstructionBlockReason.None)
                    yield return new StartConstructionCommand(wanted.Id);
            }

            foreach (ActionDefinition action in state.Content.Actions)
            {
                if (action.Kind == ActionKind.Care || action.Kind == ActionKind.Workshop || action.Kind == ActionKind.Build || !ActionRules.IsAvailable(state, action) || !IsWorthIt(state, action))
                    continue;
                foreach (Resident resident in ExpeditionRules.AtHome(state))
                {
                    if (AssignmentRules.CanAssignAny(state, resident.Id, action.Id)
                        && (action.Kind != ActionKind.Talk || TalkRules.Partner(state, resident.Id).Stress >= TalkStress))
                        yield return Suggested(state, resident, action.Id);
                }
            }

            foreach (Resident resident in ExpeditionRules.AtHome(state))
            {
                if (ActivityRules.IsDayOff(state, resident.Id) || ActivityRules.IsCraftDay(state, resident.Id))
                    continue;

                int low;
                while ((low = LowRerollableDie(state, resident)) >= 0)
                    yield return new RerollDieCommand(resident.Id, low);

                while (BuildingDie(state, resident, out string building))
                    yield return Suggested(state, resident, building);

                while (AssignmentRules.FreeDiceCount(state, resident.Id) > 0)
                {
                    string target = BestPosition(state, resident);
                    if (target == null)
                        break;
                    yield return Suggested(state, resident, target);
                }
            }

            FoodPortion portion = WantedPortion(state);
            if (PortionRules.CanChoose(state, portion))
                yield return new SetPortionCommand(portion);
        }

        private static FoodPortion WantedPortion(GameState state)
        {
            double days = StockDays(state, ResourceType.Food);
            int stress = AverageStress(state);
            if (days >= LavishDays && stress >= LavishStress)
                return FoodPortion.Lavish;
            return days < ModestDays && stress <= ModestMaxStress ? FoodPortion.Modest : FoodPortion.Normal;
        }

        private static int AverageStress(GameState state)
        {
            List<Resident> home = ExpeditionRules.AtHome(state);
            int stress = 0;
            foreach (Resident resident in home)
                stress += resident.Stress;
            return home.Count == 0 ? 0 : stress / home.Count;
        }

        // Odpowiedź na dzisiejsze wydarzenie zawsze, chyba że chroni już ulepszenie. Ognisko poza tym dopiero przy wyraźnym stresie całej osady.
        private static bool IsWorthIt(GameState state, ActionDefinition action)
        {
            if (action.Kind != ActionKind.EventResponse)
                return true;
            foreach (SettlementEvent settlementEvent in SettlementEventRules.ActiveToday(state))
            {
                if (settlementEvent.Definition.CounterActionId == action.Id
                    && !SettlementUpgradeRules.IsImmune(state, settlementEvent.Definition.Id))
                    return true;
            }
            return AverageStress(state) >= CampfireStress;
        }

        private static AssignDieCommand Suggested(GameState state, Resident resident, string targetId)
        {
            return new AssignDieCommand(resident.Id, DiceRules.SuggestedDie(state, resident, targetId), targetId);
        }

        // Wolna kość poniżej średniej, gdy zostały przerzuty; -1, gdy nie ma.
        private static int LowRerollableDie(GameState state, Resident resident)
        {
            foreach (int die in DiceRules.FreeDice(state, resident.Id))
            {
                if (DiceRules.CanReroll(state, resident.Id, die)
                    && DiceRules.RawValue(state, resident.Id, die) <= LowDie)
                    return die;
            }
            return -1;
        }

        // Budowa bierze każdą kość tak samo, więc idą na nią niskie, które na stanowisku dałyby niewiele.
        private static bool BuildingDie(GameState state, Resident resident, out string targetId)
        {
            targetId = null;
            foreach (ActionDefinition action in state.Content.Actions)
            {
                if (action.Kind == ActionKind.Build && AssignmentRules.CanAssignAny(state, resident.Id, action.Id)
                    && DiceRules.RawValue(state, resident.Id, DiceRules.SuggestedDie(state, resident, action.Id)) <= LowDie)
                    targetId = action.Id;
            }
            return targetId != null;
        }

        // Kto ma dziś wolne: kto i tak nie może pracować, a z potrzebujących najwyżej tylu, żeby osada pracowała na zmiany
        // (wszyscy naraz na dniu wolnym = dzień bez produkcji).
        private List<Resident> DaysOff(GameState state)
        {
            var off = new List<Resident>();
            var waiting = new List<Resident>();
            int home = 0;
            foreach (Resident resident in ExpeditionRules.AtHome(state))
            {
                home++;
                if (!AssignmentRules.CanAssignAny(state, resident.Id, AssignmentPlan.RestId))
                    continue;
                if (BestPosition(state, resident) == null)
                    off.Add(resident);
                else if (NeedsRest(state, resident))
                    waiting.Add(resident);
            }
            waiting.Sort((a, b) => RestUrgency(state, a) != RestUrgency(state, b)
                ? RestUrgency(state, b).CompareTo(RestUrgency(state, a))
                : a.Id.CompareTo(b.Id));
            int shift = (home + state.Config.FatigueWorkDaysThreshold - 1) / state.Config.FatigueWorkDaysThreshold;
            for (int i = 0; i < waiting.Count && off.Count < shift; i++)
                off.Add(waiting[i]);
            return off;
        }

        // Dzień wolny kosztuje cały dzień produkcji, więc dopiero gdy coś naprawia: Zmęczenie i Wyczerpanie (zmęczony
        // traci przez to o kość mniej niż wypoczęty) albo stres, który już psuje kości.
        private static bool NeedsRest(GameState state, Resident resident)
        {
            return StressRules.PipPenalty(state.Config, resident) > 0
                || HealsByRest(resident);
        }

        // Więcej = pilniej: Zmęczenie grozi Wyczerpaniem, stres psuje kości i zamyka wyprawy, potem seria pracy.
        private static int RestUrgency(GameState state, Resident resident)
        {
            int urgency = 10 * resident.ConsecutiveWorkDays + resident.Stress;
            return HealsByRest(resident) ? urgency + 50 : urgency;
        }

        private static bool HealsByRest(Resident resident)
        {
            foreach (ResidentStatus status in resident.Statuses)
            {
                if (status.Definition.RestDaysToRemove.HasValue)
                    return true;
            }
            return false;
        }

        // Stanowisko, na którym najlepsza wolna kość da najwięcej względem zapasu: im mniej surowca, tym więcej wart,
        // a próg sumy oczek przyciąga kość na stanowisko, któremu do niego niewiele brakuje.
        private string BestPosition(GameState state, Resident resident)
        {
            string best = null;
            double bestValue = 0;
            foreach (PositionDefinition position in state.Content.Positions)
            {
                if (!AssignmentRules.CanAssignAny(state, resident.Id, position.Id))
                    continue;
                int gain = ProductionRules.DieGain(state, resident, DiceRules.SuggestedDie(state, resident, position.Id), position.Id);
                double value = (gain + 1) / (1 + SupplyDays(state, position.Resource));
                if (value > bestValue)
                {
                    bestValue = value;
                    best = position.Id;
                }
            }
            return best;
        }

        private double SupplyDays(GameState state, ResourceType resource)
        {
            if (resource == ResourceType.Food || resource == ResourceType.Water)
                return StockDays(state, resource);
            int stock = state.Storehouse.Get(resource).CurrentAmount + ResourceForecastSystem.MaterialBalance(state, resource);
            int wanted = style.BuildsUpgrades ? ConstructionPlanner.MaterialWanted(state, resource, MaterialWanted) : MaterialWanted;
            return stock < wanted ? MaterialDays : SpareMaterialDays;
        }

        // Na ile dni wystarczy zapas po dzisiejszym wieczorze przy obecnym planie.
        private static double StockDays(GameState state, ResourceType resource)
        {
            ResourceForecast forecast = resource == ResourceType.Food
                ? ResourceForecastSystem.ForecastFood(state)
                : ResourceForecastSystem.ForecastWater(state);
            int need = Math.Max(1, resource == ResourceType.Food ? ConsumptionRules.NeededFood(state) : ConsumptionRules.NeededWater(state));
            return Math.Max(0, (double)forecast.TomorrowAmount / need);
        }

        // Mniej = pilniej: dni do końca zapasu, a gdy zapas nie maleje, zapas w dniach zużycia (dalej od zera).
        private static double Urgency(GameState state, ResourceType resource)
        {
            ResourceForecast forecast = resource == ResourceType.Food
                ? ResourceForecastSystem.ForecastFood(state)
                : ResourceForecastSystem.ForecastWater(state);
            if (forecast.DaysToEmpty.HasValue)
                return forecast.DaysToEmpty.Value;
            int need = Math.Max(1, resource == ResourceType.Food ? ConsumptionRules.NeededFood(state) : ConsumptionRules.NeededWater(state));
            return 1000.0 + (double)forecast.TomorrowAmount / need;
        }

        // ---------- wyprawy ----------

        private ExpeditionPlan ChooseExpedition(GameState state)
        {
            if (state.IsOver || ExpeditionRules.ActiveCount(state) >= state.Config.MaxActiveExpeditions)
                return null;

            // Otwarte Wyjście o pewnym miejscu: tylko ucieczka. Gdy ktoś nie może iść albo brakuje zapasów, osada czeka w komplecie.
            // Bez znanej drogi w zasięgu bot mapuje dalej, żeby ją znaleźć.
            if (EscapeRules.CanPlanEscape(state))
            {
                ExpeditionPlan escape = Plan(state, MissionType.Escape, EscapeRules.LocatedExit(state), EscapeRules.Crew(state));
                ExpeditionBlockReason reason = ExpeditionRules.Estimate(state, escape).BlockReason;
                if (reason == ExpeditionBlockReason.None)
                    return escape;
                if (reason != ExpeditionBlockReason.TargetUnreachable && reason != ExpeditionBlockReason.TooFar)
                    return null;
            }

            foreach ((MissionType mission, Sector target) in Candidates(state))
            {
                ExpeditionPlan plan = Affordable(state, mission, target, WantedCrew(state, target, mission), style.ReserveDays + LargeCrewReserveDays)
                    ?? Affordable(state, mission, target, state.Config.MinCrewSize, style.ReserveDays);
                if (plan != null)
                    return plan;
            }
            return null;
        }

        // Ile osób się opłaca: Komora i zbieranie to więcej zdarzeń i łupu, a zapowiedzianych zagrożeń nie więcej niż osób.
        private int WantedCrew(GameState state, Sector target, MissionType mission)
        {
            if (crewSize > 0)
                return crewSize;
            int hazards = target.HazardIds.Count;
            return Math.Max(mission == MissionType.Mapping ? state.Config.MinCrewSize : LargeCrew, Math.Min(hazards, state.Config.MaxCrewSize));
        }

        // Plan z ekipą tej wielkości, jeśli da się go wysłać i zostaje zapas na reserve dni; inaczej null.
        private ExpeditionPlan Affordable(GameState state, MissionType mission, Sector target, int size, int reserve)
        {
            List<int> crew = crewPolicy.Choose(state, mission, target, size);
            if (crew == null)
                return null;
            ExpeditionPlan plan = Plan(state, mission, target, crew);
            ExpeditionEstimate estimate = ExpeditionRules.Estimate(state, plan);
            return estimate.CanSend && LeavesReserve(state, estimate, reserve) ? plan : null;
        }

        private IEnumerable<(MissionType, Sector)> Candidates(GameState state)
        {
            Labyrinth labyrinth = state.Labyrinth;
            Sector chamber = EscapeRules.Find(labyrinth, SectorLocation.MechanismChamber);
            if (chamber != null && chamber.IsKnown && chamber.HasEscapeElement)
                yield return (MissionType.Gathering, chamber);

            // Bez części i wyposażenia: jedno zbieranie w znanym, bliskim sektorze (powrót tego samego dnia).
            if (state.Equipment.All.Count == 0 && !WorkshopRules.CanMakeAnything(state))
            {
                foreach (Sector sector in labyrinth.All)
                {
                    if (!sector.IsKnown || sector.IsBase || sector.LootRemaining <= 0 || sector.LootResource != ResourceType.Parts)
                        continue;
                    if (DaysTo(state, MissionType.Gathering, sector) == 1)
                        yield return (MissionType.Gathering, sector);
                }
            }

            foreach (Sector sector in MappingTargets(state))
                yield return (MissionType.Mapping, sector);

            ResourceType needed = Urgency(state, ResourceType.Food) <= Urgency(state, ResourceType.Water)
                ? ResourceType.Food : ResourceType.Water;
            foreach (Sector sector in labyrinth.All)
            {
                if (sector.IsKnown && !sector.IsBase && sector.LootRemaining > 0 && sector.LootResource == needed)
                    yield return (MissionType.Gathering, sector);
            }
        }

        // Ile dni potrwa wyprawa bez wyposażenia (czas nie zależy od składu).
        private static int DaysTo(GameState state, MissionType mission, Sector target)
        {
            return ExpeditionRules.Estimate(state, new ExpeditionPlan(mission, target.Id, new int[0])).Days;
        }

        private static ExpeditionPlan Plan(GameState state, MissionType mission, Sector target, List<int> crew)
        {
            return new ExpeditionPlan(mission, target.Id, crew, false, WorkshopPlanner.Gear(state, mission, target, crew));
        }

        // Granica mapy: najpierw cele osiągalne w jeden dzień, w nich wg strategii eksploracji.
        private List<Sector> MappingTargets(GameState state)
        {
            var targets = new List<(Sector sector, int days, double priority)>();
            foreach (Sector sector in state.Labyrinth.All)
            {
                if (!LabyrinthRules.IsFrontier(state.Labyrinth, sector))
                    continue;
                int? path = LabyrinthRules.KnownPathLength(state.Labyrinth, sector.Id);
                if (!path.HasValue)
                    continue;
                targets.Add((sector, DaysTo(state, MissionType.Mapping, sector), exploration.Priority(state, sector)));
            }
            bool daysFirst = exploration.PreferOneDayTrips;
            targets.Sort((a, b) => daysFirst && a.days != b.days ? a.days.CompareTo(b.days)
                : a.priority != b.priority ? a.priority.CompareTo(b.priority)
                : a.days != b.days ? a.days.CompareTo(b.days)
                : a.sector.Id.CompareTo(b.sector.Id));
            return targets.ConvertAll(t => t.sector);
        }

        // Po spakowaniu zapasów magazyn wytrzyma days dni zużycia osady.
        private bool LeavesReserve(GameState state, ExpeditionEstimate estimate, int days)
        {
            int food = state.Storehouse.Food.CurrentAmount - estimate.Food;
            int water = state.Storehouse.Water.CurrentAmount - estimate.Water;
            return food >= ConsumptionRules.NeededFood(state, 1) * days
                && water >= ConsumptionRules.NeededWater(state, 1) * days;
        }

        // ---------- decyzje w labiryncie ----------

        private ResolveExpeditionEventCommand BestChoice(GameState state, Expedition expedition)
        {
            ExpeditionEventInstance pending = expedition.PendingEvent;
            int slack = ExpeditionRules.TimeBudget(state.Config, expedition) - expedition.TimeSpent;
            ResolveExpeditionEventCommand best = null;
            double bestValue = double.MinValue;
            foreach (ExpeditionOptionDefinition option in pending.Definition.Options)
            {
                if (ExpeditionEventRules.OptionBlockReason(state, expedition, option) != ExpeditionChoiceBlockReason.None)
                    continue;
                Resident member = ExpeditionEventRules.SuggestMember(state, expedition, option);
                double value = OptionValue.Net(state, expedition, option, member, slack, style);
                if (value <= bestValue)
                    continue;
                bestValue = value;
                best = new ResolveExpeditionEventCommand(expedition.Id, option.Id,
                    ExpeditionDiceRules.Suggest(expedition.Dice, ExpeditionDiceRules.Requirement(state, expedition, option)), member?.Id);
            }
            return best;
        }
    }
}
