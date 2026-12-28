using Core;

namespace Tests
{
    public static class TestHelpers
    {
        // Stan z jawnie ustawionymi liczbami, żeby testy nie zależały od domyślnych wartości configu.
        // Mieszkańcy są podmieniani na 5 osób o tej samej cesze (domyślnie brak cechy),
        // więc wynik nie zależy od losowania cech.
        // random: domyślnie SeededRandom(1); FakeRandom, gdy test steruje losowaniem (ryzyko statusów).
        // content: domyślnie prototyp; EconomyContent(), gdy test liczy samą ekonomię.
        // labyrinth: domyślnie wygenerowany z seeda; OpenLabyrinth(), gdy test liczy drogę i czas wyprawy.
        public static GameState MakeState(int food = 80, int water = 80, TraitDefinition trait = null, IRandom random = null,
            GameContent content = null, Labyrinth labyrinth = null)
        {
            var config = new GameConfig();
            config.StartingFood = food;
            config.StartingWater = water;
            config.StartingResidentCount = 5;
            config.DicePerResident = 3;
            config.FoodPerResidentPerDay = 4;
            config.WaterPerResidentPerDay = 4;
            config.YieldThresholds = new[] { new YieldThreshold(6, 2), new YieldThreshold(12, 5), new YieldThreshold(18, 10), new YieldThreshold(24, 16) };
            config.FoodSpoilageRate = 0.05f;
            config.FoodSpoilageMinStock = 20;
            config.FoodWaterStorageCapacity = 400;
            config.ForecastHorizonDays = 10;
            config.ForecastYellowDays = 3;
            config.ForecastRedDays = 1;
            config.MaxNegativeStatuses = 2;
            config.MaxTotalDicePenalty = 2;
            config.MinDiceForAbleResident = 1;
            config.ProtectionPeriodDays = 1;
            config.RiskChancePerDie = 0.05f;
            config.FatigueWorkDaysThreshold = 3;
            config.ExhaustionDaysThreshold = 2;
            config.SkillMinDice = 3;
            config.StartingWood = 40;
            config.StartingStone = 20;
            config.DailyEventChance = 0.30f;
            config.RatsMinFood = 300;
            config.PoisoningSpoiledFoodThreshold = 15;
            config.MissionTimeBudget = 10;
            config.MinCrewSize = 2;
            config.MaxCrewSize = 4;
            config.ExpeditionFoodPerPersonPerDay = 4;
            config.ExpeditionWaterPerPersonPerDay = 4;
            config.ExpeditionDurationWithNightDays = 2;
            config.MaxActiveExpeditions = 1;
            config.TravelTimePerSector = 1;
            config.MappingTimeCost = 1;
            config.SearchLocationTimeCost = 2;
            config.GatherPerMemberMin = 6;
            config.GatherPerMemberMax = 10;
            config.MappingSurprisesMin = config.GatheringSurprisesMin = 1;
            config.MappingSurprisesMax = config.GatheringSurprisesMax = 3;
            config.EscapeSurprises = 3;
            config.SurprisesPerExtraDay = 1;
            config.CareDicePerPatient = 1;
            config.UntreatedDeathDays = 3;
            config.MaxStress = 100;
            config.StressPipPenaltyMin = 50;
            config.StressPipPenalty = 1;
            config.StressFearMin = 80;
            config.ConflictStressMin = 60;
            config.StressFromShortage = 20;
            config.StressFromLabyrinthDay = 15;
            config.StressLessPerExtraMember = 5;
            config.StressFromLabyrinthNight = 10;
            config.StressFromDangerousNight = 20;
            config.StressFromCompanionDeath = 40;
            config.StressReliefQuietNight = 5;
            config.StressReliefDayOff = 30;
            config.ClosingCounterDays = 25;
            config.EscapeElementsRequired = 1;
            config.StartingMedicine = 0;
            config.ExpeditionExperience = 3;
            config.HasStartingSituation = false;
            config.HasWishes = false;

            var state = new GameState(config, random ?? new SeededRandom(1), content, labyrinth);

            state.Residents.Clear();
            for (int i = 0; i < 5; i++)
                state.Residents.Add(trait != null ? new Resident(i, "Test" + i, trait) : new Resident(i, "Test" + i));
            SetDice(state, DefaultDieValue);
            state.StartingKits.Clear();

            return state;
        }

        // Trzy takie kości to 12 oczek: drugi próg, plon 12 + 8 = 20.
        public const int DefaultDieValue = 4;

        // Każdy mieszkaniec w osadzie dostaje tyle kości, ile daje mu dziś rzut (statusy), wszystkie o tej wartości.
        // Testy ustawiają kości wprost, żeby liczby nie zależały od losowania.
        public static void SetDice(GameState state, int value, int rerolls = 0)
        {
            state.Dice.Clear();
            foreach (Resident resident in state.Residents)
            {
                if (ExpeditionRules.IsAwayToday(state, resident.Id))
                    continue;
                int count = StatusRules.DiceToRoll(state.Config, resident);
                var values = new int[count];
                for (int i = 0; i < count; i++)
                    values[i] = value;
                state.Dice.Set(resident.Id, values, rerolls);
            }
        }

        // Kładzie na cel kość podpowiadaną przez DiceRules (jak przycisk "+" na ekranie) i zwraca wykonaną komendę.
        public static AssignDieCommand Assign(GameState state, int residentId, string targetId)
        {
            Resident resident = AssignmentRules.FindResident(state, residentId);
            var command = new AssignDieCommand(residentId, DiceRules.SuggestedDie(state, resident, targetId), targetId);
            command.Execute(state);
            return command;
        }

        // Wpisuje do planu pierwszą wolną kość mieszkańca na cel, bez sprawdzania reguł (test ustawia stan wprost).
        public static void AddDie(GameState state, int residentId, string targetId)
        {
            int index = 0;
            while (state.Assignments.IsAssigned(residentId, index))
                index++;
            state.Assignments.Add(residentId, index, targetId);
        }

        // Zdejmuje z celu ostatnią kość mieszkańca (jak przycisk "-") i zwraca wykonaną komendę.
        public static UnassignDieCommand Unassign(GameState state, int residentId, string targetId)
        {
            System.Collections.Generic.List<int> dice = state.Assignments.DiceIndexes(residentId, targetId);
            var command = new UnassignDieCommand(residentId, dice[dice.Count - 1]);
            command.Execute(state);
            return command;
        }

        // Ustawia pulę kości ekipy wprost (kości pierwszego członka, bez przerzutów).
        public static void SetPool(Expedition expedition, params int[] values)
        {
            var dice = new System.Collections.Generic.List<PoolDie>();
            foreach (int value in values)
                dice.Add(new PoolDie(expedition.MemberIds[0], value));
            expedition.Dice.Set(dice, 0);
        }

        // Rozstrzyga czekające zdarzenie pierwszą opcją, na którą stać ekipę (kości i osobę podpowiadają reguły).
        public static void ChooseFirstPossible(GameState state, Expedition expedition)
        {
            foreach (ExpeditionOptionDefinition option in expedition.PendingEvent.Definition.Options)
            {
                if (ExpeditionEventRules.OptionBlockReason(state, expedition, option) != ExpeditionChoiceBlockReason.None)
                    continue;
                new ResolveExpeditionEventCommand(expedition.Id, option.Id, ExpeditionDiceRules.Suggest(expedition.Dice,
                    ExpeditionDiceRules.Requirement(state, expedition, option)),
                    ExpeditionEventRules.SuggestMember(state, expedition, option)?.Id).Execute(state);
                return;
            }
        }

        // Cecha z treści prototypu po identyfikatorze (np. farmer, tracker).
        public static TraitDefinition Trait(string id)
        {
            return GameContent.CreatePrototype().FindTrait(id);
        }

        // Treść prototypu bez statusów i bez ryzyka stanowisk: systemy statusów nic wtedy nie nadają,
        // więc testy ekonomii (wiele dni tego samego planu) liczą czyste liczby bez Zmęczenia i Wprawy.
        public static GameContent EconomyContent()
        {
            GameContent prototype = GameContent.CreatePrototype();
            var positions = new System.Collections.Generic.List<PositionDefinition>();
            foreach (PositionDefinition p in prototype.Positions)
                positions.Add(new PositionDefinition(p.Id, p.Name, p.Resource, p.DiceLimitPerDay, unitsPerPip: p.UnitsPerPip));
            return new GameContent(prototype.Traits, positions, prototype.ResidentNames);
        }

        // Treść prototypu bez wydarzeń w osadzie i czynności: test steruje FakeRandom (ChanceResult)
        // i nie chce, żeby poranny rzut wydarzenia albo jego skutki mieszały się z tym, co sprawdza.
        public static GameContent NoEventsContent()
        {
            GameContent prototype = GameContent.CreatePrototype();
            return new GameContent(prototype.Traits, prototype.Positions, prototype.ResidentNames, prototype.Statuses,
                new ActionDefinition[0], new SettlementEventDefinition[0], equipment: prototype.Equipment, parts: prototype.Parts);
        }

        // Jak NoEventsContent, ale z opieką i zdarzeniami wypraw prototypu: testy ran, śmierci i decyzji w labiryncie.
        // Zdarzenia losowe: domyślnie pierwszy zestaw prototypu (Rozwidlenie, Pułapka, Skrzynia), na którym liczą
        // testy losowania; randomEventIds wybiera inne. Zdarzenia systemowe (rana, noc) zawsze są.
        public static GameContent WoundContent(params string[] randomEventIds)
        {
            GameContent prototype = GameContent.CreatePrototype();
            var ids = new System.Collections.Generic.List<string>(
                randomEventIds.Length > 0 ? randomEventIds : new[] { "fork", "trap", "chest" });
            var events = new System.Collections.Generic.List<ExpeditionEventDefinition>();
            foreach (ExpeditionEventDefinition definition in prototype.ExpeditionEvents)
            {
                if (definition.Kind != ExpeditionEventKind.Random || ids.Contains(definition.Id))
                    events.Add(definition);
            }
            return new GameContent(prototype.Traits, prototype.Positions, prototype.ResidentNames, prototype.Statuses,
                new[] { prototype.FindAction("care") }, new SettlementEventDefinition[0], events, prototype.Equipment, prototype.Parts);
        }

        // Gotowa sztuka w magazynie osady, z podanymi ulepszeniami.
        public static EquipmentItem AddItem(GameState state, string equipmentId, params string[] upgradePartIds)
        {
            return state.Equipment.Create(state.Content.FindEquipment(equipmentId),
                System.Array.ConvertAll(upgradePartIds, state.Content.FindPart), null);
        }

        // Używana sztuka z podaną liczbą pozostałych użyć.
        public static EquipmentItem AddUsedItem(GameState state, int usesLeft, string equipmentId, params string[] upgradePartIds)
        {
            var item = new EquipmentItem(state.Equipment.NextId, state.Content.FindEquipment(equipmentId),
                System.Array.ConvertAll(upgradePartIds, state.Content.FindPart), null, usesLeft);
            state.Equipment.Add(item);
            return item;
        }

        // Wszystko, co panel planu mówi o wyprawie: wiersze i ocena.
        public static string PlanText(GameState state, ExpeditionPlan plan)
        {
            ExpeditionEstimate estimate = ExpeditionRules.Estimate(state, plan);
            string rows = string.Join("\n", UI.UiExpeditionPlanText.Rows(state, plan, estimate).ConvertAll(row => $"{row.caption}: {row.value}"));
            return rows + "\n" + UI.UiExpeditionPlanText.Assessment(state, plan, estimate);
        }

        // Sektory labiryntu otwartego: Near przy osadzie (1A), Beyond za nim (2A), Outer za Beyond, w ostatnim kręgu (3A),
        // Opposite przy osadzie po drugiej stronie (1C).
        public const int Near = 1;
        public const int Opposite = 3;
        public const int Beyond = 5;
        public const int Outer = 13;

        // Trzy kręgi po 4, 8 i 12 równych sektorów, z przejściem w każdej ścianie, więc krąg to odległość od osady.
        // Wszystkie sektory poza osadą nieznane, z tym samym zagrożeniem i surowcem.
        public static Labyrinth OpenLabyrinth(ThreatLevel threat = ThreatLevel.Low, ResourceType loot = ResourceType.Stone, int lootAmount = 40)
        {
            var sectors = new System.Collections.Generic.List<Sector> { Sector.Settlement() };
            for (int ring = 1; ring <= RingGeometry.RingCount; ring++)
            {
                int count = 4 * ring;
                int sweep = SectorShape.FullCircle / count;
                for (int i = 0; i < count; i++)
                {
                    sectors.Add(new Sector(sectors.Count, $"{ring}{(char)('A' + i)}", new SectorShape(ring, ring, i * sweep, sweep),
                        threat, loot, lootAmount));
                }
            }

            var labyrinth = new Labyrinth(sectors);
            foreach (Sector sector in sectors)
            {
                foreach (int other in labyrinth.WallsOf(sector.Id))
                    labyrinth.Connect(sector.Id, other);
            }
            return labyrinth;
        }

        // Podmienia jednego mieszkańca na osobę z podanymi cechami.
        public static void SetTrait(GameState state, int residentId, params string[] traitIds)
        {
            state.Residents[residentId] = new Resident(residentId, "Test" + residentId, System.Array.ConvertAll(traitIds, Trait));
        }
    }
}
