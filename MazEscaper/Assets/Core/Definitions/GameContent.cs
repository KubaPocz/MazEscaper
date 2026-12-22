using System;
using System.Collections.Generic;

namespace Core
{
    /// <summary>
    /// Rola: treść gry (cechy, stanowiska, statusy, imiona), przekazywana do GameState.
    /// W grze budowana z assetu (Data/GameContentAsset), w testach z CreatePrototype.
    /// Statusy, których szukają systemy (np. Głód), mają stałe id w StatusIds.
    /// </summary>
    public class GameContent
    {
        public IReadOnlyList<TraitDefinition> Traits { get;}
        public IReadOnlyList<PositionDefinition> Positions { get;}
        public IReadOnlyList<string> ResidentNames { get;}
        public IReadOnlyList<StatusDefinition> Statuses { get; }
        public IReadOnlyList<ActionDefinition> Actions { get; }
        public IReadOnlyList<SettlementEventDefinition> Events { get; }
        public IReadOnlyList<ExpeditionEventDefinition> ExpeditionEvents { get; }

        // Sprawdza treść od razu przy tworzeniu: błąd w assecie (puste pole, powtórzone id)
        // ma wyjść na starcie gry, a nie jako dziwne zachowanie w środku rozgrywki.
        public GameContent(IReadOnlyList<TraitDefinition> traits,
            IReadOnlyList<PositionDefinition> positions,
            IReadOnlyList<string> residentNames,
            IReadOnlyList<StatusDefinition> statuses = null,
            IReadOnlyList<ActionDefinition> actions = null,
            IReadOnlyList<SettlementEventDefinition> events = null,
            IReadOnlyList<ExpeditionEventDefinition> expeditionEvents = null)
        {
            Traits = traits ?? throw new ArgumentNullException(nameof(traits));
            Positions = positions ?? throw new ArgumentNullException(nameof(positions));
            ResidentNames = residentNames ?? throw new ArgumentNullException(nameof(residentNames));
            Statuses = statuses ?? new StatusDefinition[0];
            Actions = actions ?? new ActionDefinition[0];
            Events = events ?? new SettlementEventDefinition[0];
            ExpeditionEvents = expeditionEvents ?? new ExpeditionEventDefinition[0];

            var traitIds = new HashSet<string>();
            foreach (TraitDefinition trait in traits)
            {
                if (trait == null)
                    throw new ArgumentException("Pusta cecha w treści gry.", nameof(traits));
                RequireUniqueId(traitIds, trait.Id, "cechy");
            }

            var positionIds = new HashSet<string>();
            foreach (PositionDefinition position in positions)
            {
                if (position == null)
                    throw new ArgumentException("Puste stanowisko w treści gry.", nameof(positions));
                RequireUniqueId(positionIds, position.Id, "stanowiska");
                if (position.Id == AssignmentPlan.RestId)
                    throw new ArgumentException($"Id stanowiska '{position.Id}' jest zarezerwowane dla odpoczynku.");
            }

            var statusIds = new HashSet<string>();
            foreach (StatusDefinition status in Statuses)
            {
                if (status == null)
                    throw new ArgumentException("Pusty status w treści gry.", nameof(statuses));
                RequireUniqueId(statusIds, status.Id, "statusu");
            }

            // Odwołania między stanowiskami i statusami muszą trafiać w istniejące id.
            foreach (PositionDefinition position in positions)
            {
                if (position.RiskStatusId != null && !statusIds.Contains(position.RiskStatusId))
                    throw new ArgumentException($"Stanowisko '{position.Id}' ma nieznany status ryzyka '{position.RiskStatusId}'.");
            }
            foreach (StatusDefinition status in Statuses)
            {
                RequireReference(statusIds, status.LeadsToStatusId, status.Id, "status (przejscie)");
                RequireReference(statusIds, status.CausesStatusId, status.Id, "status (wywolany)");
                RequireReference(statusIds, status.FamilyId, status.Id, "rodzine statusu");
                StatusDefinition head = FindStatus(status.FamilyId);
                if (head != null && (head.FamilyId != head.Id || head.IsNegative != status.IsNegative))
                    throw new ArgumentException($"Status '{status.Id}': rodzina '{status.FamilyId}' musi byc statusem stopnia 1 tego samego rodzaju.");
                foreach (string blocked in status.BlockedPositionIds)
                {
                    if (!positionIds.Contains(blocked))
                        throw new ArgumentException($"Status '{status.Id}' blokuje nieznane stanowisko '{blocked}'.");
                }
            }

            // Cele przydziału (stanowiska, czynności, odpoczynek) dzielą jedną przestrzeń id.
            var actionIds = new HashSet<string>();
            foreach (ActionDefinition action in Actions)
            {
                if (action == null)
                    throw new ArgumentException("Pusta czynnosc w tresci gry.", nameof(actions));
                RequireUniqueId(actionIds, action.Id, "czynnosci");
                RequireName(action.Id, action.Name);
                if (action.Id == AssignmentPlan.RestId || positionIds.Contains(action.Id))
                    throw new ArgumentException($"Id czynnosci '{action.Id}' jest juz zajete przez odpoczynek albo stanowisko.");
            }

            var eventIds = new HashSet<string>();
            foreach (SettlementEventDefinition settlementEvent in Events)
            {
                if (settlementEvent == null)
                    throw new ArgumentException("Puste wydarzenie w tresci gry.", nameof(events));
                RequireUniqueId(eventIds, settlementEvent.Id, "wydarzenia");
                RequireName(settlementEvent.Id, settlementEvent.Name);
                RequireReference(statusIds, settlementEvent.StartStatusId, settlementEvent.Id, "status startowy");
                RequireReference(statusIds, settlementEvent.NightStatusId, settlementEvent.Id, "status nocny");
                RequireReference(actionIds, settlementEvent.CounterActionId, settlementEvent.Id, "czynnosc przeciwdzialajaca");
            }
            foreach (ActionDefinition action in Actions)
                RequireReference(eventIds, action.AvailableDuringEventId, action.Id, "wydarzenie");

            var traitIdsForEvents = traitIds;
            var expeditionEventIds = new HashSet<string>();
            var systemKinds = new HashSet<ExpeditionEventKind>();
            foreach (ExpeditionEventDefinition expeditionEvent in ExpeditionEvents)
            {
                if (expeditionEvent == null)
                    throw new ArgumentException("Puste zdarzenie wyprawy w tresci gry.", nameof(expeditionEvents));
                RequireUniqueId(expeditionEventIds, expeditionEvent.Id, "zdarzenia wyprawy");
                RequireName(expeditionEvent.Id, expeditionEvent.Name);
                if (expeditionEvent.Kind != ExpeditionEventKind.Random && !systemKinds.Add(expeditionEvent.Kind))
                    throw new ArgumentException($"Drugie zdarzenie systemowe rodzaju {expeditionEvent.Kind}: '{expeditionEvent.Id}'.");
                foreach (ExpeditionOptionDefinition option in expeditionEvent.Options)
                    RequireReference(traitIdsForEvents, option.BonusTraitId, $"{expeditionEvent.Id}/{option.Id}", "cecha premii");
            }

            foreach (string name in residentNames)
            {
                if (string.IsNullOrWhiteSpace(name))
                    throw new ArgumentException("Puste imię w treści gry.", nameof(residentNames));
            }
        }

        private static void RequireName(string id, string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException($"'{id}' nie ma nazwy.");
        }

        private static void RequireReference(HashSet<string> ids, string reference, string ownerId, string what)
        {
            if (reference != null && !ids.Contains(reference))
                throw new ArgumentException($"'{ownerId}': nieznany {what} '{reference}'.");
        }

        public ActionDefinition FindAction(string id)
        {
            foreach (ActionDefinition action in Actions)
            {
                if (action.Id == id)
                    return action;
            }
            return null;
        }

        // Zdarzenie systemowe danego rodzaju (Zapada noc, Ranny członek ekipy) albo null.
        public ExpeditionEventDefinition FindSystemEvent(ExpeditionEventKind kind)
        {
            foreach (ExpeditionEventDefinition expeditionEvent in ExpeditionEvents)
            {
                if (expeditionEvent.Kind == kind)
                    return expeditionEvent;
            }
            return null;
        }

        public SettlementEventDefinition FindEvent(string id)
        {
            foreach (SettlementEventDefinition settlementEvent in Events)
            {
                if (settlementEvent.Id == id)
                    return settlementEvent;
            }
            return null;
        }

        private static void RequireUniqueId(HashSet<string> ids, string id, string kind)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException($"Puste id {kind}.");
            if (!ids.Add(id))
                throw new ArgumentException($"Powtórzone id {kind}: '{id}'.");
        }

        public PositionDefinition FindPosition(string id)
        {
            foreach (PositionDefinition pos in Positions)
            {
                if(pos.Id == id)
                    return pos;
            }
            return null;
        }

        public TraitDefinition FindTrait(string id)
        {
            foreach (TraitDefinition trait in Traits)
            {
                if (trait.Id == id)
                    return trait;
            }
            return null;
        }

        // null, gdy treść nie ma takiego statusu (systemy wtedy go nie nadają).
        public StatusDefinition FindStatus(string id)
        {
            foreach (StatusDefinition status in Statuses)
            {
                if (status.Id == id)
                    return status;
            }
            return null;
        }

        public static GameContent CreatePrototype()
        {
            var traits = new TraitDefinition[]
            {
                new TraitDefinition("farmer", "Rolnik", TraitDomain.Production, foodPipBonus: 1),
                new TraitDefinition("waterbearer", "Wodonosz", TraitDomain.Production, waterPipBonus: 1),
                new TraitDefinition("handyman", "Majsterkowicz", TraitDomain.Construction),
                new TraitDefinition("frugal", "Skromny", TraitDomain.Survival, consumptionPercent: -25),
                new TraitDefinition("tough", "Twardziel", TraitDomain.Survival),
                new TraitDefinition("tracker", "Tropiciel", TraitDomain.Survival, expeditionAccidentPercent: -50)
            };
            
            var positions = new PositionDefinition[]
            {
                new PositionDefinition("farm", "Uprawa", ResourceType.Food, 6, riskStatusId: "burn"),
                new PositionDefinition("well", "Studnia", ResourceType.Water, 6)
            };
            
            var names = new string[]
            {
                "Anna", "Marek", "Ola", "Piotr", "Kasia", "Tomek",
                "Zosia", "Janek", "Ewa", "Bartek", "Magda", "Staszek"
            };
            
            // GDD 5.8. Głód i Pragnienie: bez czasu trwania (znikają po posiłku), bez okresu ochronnego.
            var statuses = new StatusDefinition[]
            {
                // GDD 5.8: po 2 dniach głodu status Ranny.
                new StatusDefinition(StatusIds.Hunger, "Glod", true, dicePenalty: 1, durationDays: null, grantsProtection: false,
                    leadsToStatusId: StatusIds.Wounded, leadsAfterDays: 2,
                    description: "Za malo jedzenia wieczorem. Oslabia, a przeciagniety wyniszcza organizm."),
                // GDD 5.8: Pragnienie, większa szansa na chorobę (25% za wieczór, ROBOCZE).
                new StatusDefinition(StatusIds.Thirst, "Pragnienie", true, dicePenalty: 1, durationDays: null, grantsProtection: false,
                    causesStatusId: "sickness", causesChancePercent: 25,
                    description: "Za malo wody wieczorem. Brudna i skapa woda sprzyja chorobom."),
                // Ryzyko uprawy (praca przy ogniu): 1-2 dni bez uprawy.
                new StatusDefinition("burn", "Oparzenie", true, durationDays: 1, durationMaxDays: 2, blockedPositionIds: new[] { "farm" },
                    description: "Wypadek przy ogniu na uprawie. Poparzone dlonie musza odpoczac od pola."),
                // GDD 5.8: Zmęczenie, wyższa szansa na urazy: każdy zmęczony w ekipie -10 pp szansy opcji z rzutem (ROBOCZE).
                new StatusDefinition(StatusIds.Fatigue, "Zmeczenie", true, dicePenalty: 1, restDaysToRemove: 1,
                    expeditionChancePenaltyPercent: 10,
                    description: "Kilka dni pelnej pracy bez przerwy. Zmeczony popelnia bledy, takze w labiryncie."),
                new StatusDefinition(StatusIds.Exhaustion, "Silne zmeczenie", true, restDaysToRemove: 2, blocksAllWork: true,
                    familyId: StatusIds.Fatigue, level: 2,
                    description: "Zmeczenie bez odpoczynku przeszlo w wyczerpanie. Osoba nie da rady pracowac."),
                new StatusDefinition(StatusIds.Rested, "Wypoczety", false, durationDays: 1, negativeChancePercent: -50, rerolls: 1,
                    description: "Dzien odpoczynku i pelny posilek. Jutro mniej wypadkow przy pracy."),
                new StatusDefinition(StatusIds.Skill, "Wprawa", false, durationDays: 1, pipBonus: 1,
                    description: "Dwa dni z rzedu przy tej samej pracy. Rece wiedza, co robic."),
                // Choroba (GDD 5.8; po Mroźnej nocy, Zatruciu, z Pragnienia): 3 dni, odpoczynek i opieka skracają o dzień.
                // Przeziębienie z GDD wchłonięte przez Chorobę (mniej statusów do nauczenia, ten sam skutek).
                new StatusDefinition("sickness", "Choroba", true, pipPenalty: 1, durationDays: 3, careShortensDays: 1,
                    restShortensDays: 1,
                    description: "Przeziebienie, zatrucie albo goraczka. Chory pracuje wolniej, dopoki nie wyzdrowieje."),
                // Strach (GDD 5.8): po śmierci towarzysza i nocy w groźnym sektorze; nie idzie na wyprawę, -1 morale,
                // 2 dni, odpoczynek skraca. Konflikt (GDD 4.9): dwoje nie pracuje razem na jednym stanowisku przez 2 dni.
                new StatusDefinition(StatusIds.Fear, "Strach", true, durationDays: 2, blocksExpedition: true,
                    restShortensDays: 1, moraleLossOnGrant: 1,
                    description: "Smierc towarzysza albo noc w groznym sektorze. Nie wejdzie teraz do labiryntu."),
                new StatusDefinition("conflict", "Konflikt", true, durationDays: 2, grantsProtection: false,
                    blocksWorkWithTarget: true,
                    description: "Klotnia dwojga osadnikow. Nie stana razem do jednej pracy."),
                // Z wypraw (GDD 5.8): Ranny goi się sam, opieka skraca o dzień, ale 2 dni bez opieki w osadzie
                // (ROBOCZE) = Ciężko ranny; Ciężko ranny goi się tylko pod opieką, 3 dni bez opieki = śmierć.
                // Obaj nie mogą iść na wyprawę.
                new StatusDefinition(StatusIds.Wounded, "Rana", true, dicePenalty: 1, durationDays: 3,
                    blocksExpedition: true, careShortensDays: 1, leadsToStatusId: StatusIds.SevereWound, leadsAfterDays: 2,
                    description: "Uraz z labiryntu albo z wyniszczenia glodem. Bez opieki rana sie pogarsza."),
                new StatusDefinition(StatusIds.SevereWound, "Ciezka rana", true, dicePenalty: 2, durationDays: 3,
                    blocksExpedition: true, requiresCare: true, familyId: StatusIds.Wounded, level: 2,
                    description: "Zaniedbana rana. Zagraza zyciu: bez codziennej opieki osoba umrze.")
            };

            // GDD 4.3: Ognisko to czynność dostępna przy Mroźnej nocy (1 PA, 4 drewna), jedna na osadę.
            var actions = new ActionDefinition[]
            {
                new ActionDefinition("campfire", "Ognisko", 1, ResourceType.Wood, 4, availableDuringEventId: "frost"),
                // GDD 4.6: 1 kość opieki (4+) na rannego dziennie; dostępna, gdy ktoś w osadzie jest ranny.
                new ActionDefinition("care", "Opieka", 1, kind: ActionKind.Care, minDieValue: 4)
            };

            // GDD 4.9, zestaw prototypu (bez Pożaru, Burzy, Epidemii i Wędrowca: wymagają budynków lub namiotów).
            // Wagi: niewarunkowe niezapowiedziane (Dobre zbiory) rzadsze.
            var events = new SettlementEventDefinition[]
            {
                new SettlementEventDefinition("frost", "Mrozna noc", true, EventTiming.Announced, 3,
                    nightStatusId: "sickness", nightStatusChancePercent: 50, counterActionId: "campfire"),
                new SettlementEventDefinition("drought", "Susza", true, EventTiming.Announced, 2,
                    durationDays: 2, durationMaxDays: 3, waterProductionPercent: -50, waterConsumptionPercent: 50),
                new SettlementEventDefinition("rats", "Szczury", true, EventTiming.Immediate, 3,
                    EventCondition.FoodStorageNearlyFull, foodLossPercent: 20),
                new SettlementEventDefinition("poisoning", "Zatrucie", true, EventTiming.Immediate, 3,
                    EventCondition.FoodSpoiledOrWaterMissing, startStatusId: "sickness", startStatusCount: 2),
                new SettlementEventDefinition("harvest", "Dobre zbiory", false, EventTiming.Immediate, 1,
                    foodProductionPercent: 25),
                new SettlementEventDefinition("quarrel", "Konflikt w osadzie", true, EventTiming.Immediate, 4,
                    EventCondition.LowMoraleOrShortage, startStatusId: "conflict", startStatusCount: 2, startStatusPaired: true)
            };

            return new GameContent(traits, positions, names, statuses, actions, events, CreatePrototypeExpeditionEvents());
        }

        // GDD 7.4, zestaw prototypu: losowe (Rozwidlenie, Pułapka, Skrzynia, znaleziska, Ślad, Zawalony korytarz,
        // Dzikie stworzenie, Zgubiona droga) i dwa systemowe.
        // Szanse ROBOCZE: przy progach 0.35/0.65 cecha w ekipie zwykle podnosi poziom o jeden.
        public static ExpeditionEventDefinition[] CreatePrototypeExpeditionEvents()
        {
            return new[]
            {
                new ExpeditionEventDefinition("fork", "Rozwidlenie korytarza",
                    "Korytarz sie rozgalezia. Znane przejscie jest dluzsze, nieznane moze byc skrotem.",
                    ExpeditionEventKind.Random, new[]
                    {
                        new ExpeditionOptionDefinition("long", "Dluzsza droga", "Pewne, ale kosztuje czas.",
                            new ExpeditionEffect("Ekipa poszla dluzsza droga (+1 czasu).", timeCost: 1)),
                        new ExpeditionOptionDefinition("shortcut", "Ryzykowny skrot", "Tropiciel w ekipie zwieksza szanse.",
                            new ExpeditionEffect("Skrot sie oplacil (-1 czasu).", timeCost: -1), 0.5f,
                            new ExpeditionEffect("Skrot okazal sie pulapka: {name} z rana (+1 czasu).", timeCost: 1, woundsMember: true),
                            bonusTraitId: "tracker", bonusChance: 0.25f),
                        new ExpeditionOptionDefinition("back", "Zawrocic", "Bez ryzyka, ale sektor zostanie niezmapowany.",
                            new ExpeditionEffect("Ekipa zawrocila.", turnBack: true))
                    }, ExpeditionEventCondition.MappingMission, weight: 3),
                new ExpeditionEventDefinition("trap", "Pulapka",
                    "Na drodze naciagnieta linka i luzne kamienie nad glowa.",
                    ExpeditionEventKind.Random, new[]
                    {
                        new ExpeditionOptionDefinition("disarm", "Rozbroic", "Majsterkowicz w ekipie zwieksza szanse. Czasem cos sie znajdzie.",
                            new ExpeditionEffect("Pulapka rozbrojona, w skrytce byl zapas (+10% lupu, +1 czasu).", timeCost: 1, bonusLootPercent: 10),
                            0.5f, new ExpeditionEffect("Pulapka zadzialala: {name} z rana.", timeCost: 1, woundsMember: true),
                            bonusTraitId: "handyman", bonusChance: 0.3f),
                        new ExpeditionOptionDefinition("run", "Przebiec", "Szybko. Twardziel w ekipie zwieksza szanse.",
                            new ExpeditionEffect("Ekipa przebiegla bez szwanku."), 0.5f,
                            new ExpeditionEffect("Kamienie spadly: {name} z rana.", woundsMember: true),
                            bonusTraitId: "tough", bonusChance: 0.2f),
                        new ExpeditionOptionDefinition("around", "Obejsc", "Pewne, ale kosztuje czas.",
                            new ExpeditionEffect("Obejscie zajelo czas (+2).", timeCost: 2))
                    }, weight: 2, weightPerThreat: 2),
                new ExpeditionEventDefinition("chest", "Skrzynia",
                    "W bocznej niszy stoi zamknieta skrzynia.",
                    ExpeditionEventKind.Random, new[]
                    {
                        new ExpeditionOptionDefinition("careful", "Otworzyc ostroznie", "Pewne, ale kosztuje czas.",
                            new ExpeditionEffect("Skrzynia otwarta (+25% lupu, +2 czasu).", timeCost: 2, bonusLootPercent: 25)),
                        new ExpeditionOptionDefinition("force", "Wywazyc", "Szybko, ale ryzykownie. Twardziel w ekipie zwieksza szanse.",
                            new ExpeditionEffect("Zamek puscil (+25% lupu).", bonusLootPercent: 25), 0.3f,
                            new ExpeditionEffect("Wieko przytrzasnelo reke: {name} z rana.", woundsMember: true),
                            bonusTraitId: "tough", bonusChance: 0.35f),
                        new ExpeditionOptionDefinition("skip", "Zostawic", "Bez straty czasu i bez lupu.",
                            new ExpeditionEffect("Ekipa zostawila skrzynie."))
                    }, ExpeditionEventCondition.GatheringMission, weight: 3),
                // Znaleziska (GDD 6.3, 7.4 Kryjówka lub źródło wody, Skrzynia lub skrytka): surowiec prosto do magazynu
                // po powrocie, za trochę czasu. Ilości ROBOCZE.
                new ExpeditionEventDefinition("woodpile", "Sterta drewna",
                    "Pod sciana lezy sterta suchych desek i patykow.",
                    ExpeditionEventKind.Random, new[]
                    {
                        new ExpeditionOptionDefinition("take", "Zabrac", "Drewno trafi do magazynu po powrocie. Kosztuje czas.",
                            new ExpeditionEffect("Ekipa zabrala drewno (+8 drewna, +1 czasu).", timeCost: 1,
                                findResource: ResourceType.Wood, findAmount: 8)),
                        new ExpeditionOptionDefinition("leave", "Zostawic", "Bez straty czasu.",
                            new ExpeditionEffect("Ekipa zostawila drewno."))
                    }, weight: 2),
                new ExpeditionEventDefinition("spring", "Zrodlo wody",
                    "Ze szczeliny w scianie saczy sie czysta woda.",
                    ExpeditionEventKind.Random, new[]
                    {
                        new ExpeditionOptionDefinition("fill", "Napelnic buklaki", "Woda trafi do magazynu po powrocie. Kosztuje czas.",
                            new ExpeditionEffect("Ekipa nabrala wody (+15 wody, +1 czasu).", timeCost: 1,
                                findResource: ResourceType.Water, findAmount: 15)),
                        new ExpeditionOptionDefinition("go", "Isc dalej", "Bez straty czasu.",
                            new ExpeditionEffect("Ekipa poszla dalej."))
                    }, weight: 2),
                new ExpeditionEventDefinition("stash", "Porzucony zapas",
                    "W niszy ktos zostawil worek z suszonym jedzeniem.",
                    ExpeditionEventKind.Random, new[]
                    {
                        new ExpeditionOptionDefinition("take", "Zabrac", "Jedzenie trafi do magazynu po powrocie. Kosztuje czas.",
                            new ExpeditionEffect("Ekipa zabrala zapas (+12 zywnosci, +1 czasu).", timeCost: 1,
                                findResource: ResourceType.Food, findAmount: 12)),
                        new ExpeditionOptionDefinition("leave", "Zostawic", "Bez straty czasu.",
                            new ExpeditionEffect("Ekipa zostawila worek."))
                    }, weight: 2),
                new ExpeditionEventDefinition("medkit", "Apteczka",
                    "Wsrod gruzu lezy pogieta apteczka.",
                    ExpeditionEventKind.Random, new[]
                    {
                        new ExpeditionOptionDefinition("take", "Zabrac", "Leki trafia do magazynu po powrocie.",
                            new ExpeditionEffect("Ekipa zabrala leki (+2 lekow).", findResource: ResourceType.Medicine, findAmount: 2)),
                        new ExpeditionOptionDefinition("leave", "Zostawic", "Bez lupu.",
                            new ExpeditionEffect("Ekipa zostawila apteczke."))
                    }, weight: 1),
                // GDD 7.4 Notatka lub ślad: kierunek do celu etapu i rozpoznanie fragmentu drogi.
                new ExpeditionEventDefinition("trail", "Slad",
                    "Na scianie ktos wyryl strzalki i znaki. Moga prowadzic do mechanizmu albo do wyjscia.",
                    ExpeditionEventKind.Random, new[]
                    {
                        new ExpeditionOptionDefinition("follow", "Zbadac slad", "Kosztuje czas. Pokazuje kierunek celu i rozpoznaje kawalek drogi.",
                            new ExpeditionEffect("Ekipa zbadala znaki (+1 czasu).", timeCost: 1, revealsTrail: true)),
                        new ExpeditionOptionDefinition("ignore", "Isc dalej", "Bez straty czasu.",
                            new ExpeditionEffect("Ekipa minela znaki."))
                    }, ExpeditionEventCondition.MappingMission, weight: 3),
                // GDD 7.4 Zawalony korytarz (średnie zagrożenie), Dzikie stworzenie (wysokie), Zgubienie drogi (niezmapowane).
                new ExpeditionEventDefinition("collapse", "Zawalony korytarz",
                    "Strop sie osunal i zasypal przejscie.",
                    ExpeditionEventKind.Random, new[]
                    {
                        new ExpeditionOptionDefinition("clear", "Oczyscic", "Pewne, ale kosztuje czas.",
                            new ExpeditionEffect("Ekipa odgruzowala przejscie (+2 czasu).", timeCost: 2)),
                        new ExpeditionOptionDefinition("around", "Obejsc", "Krocej, ale mozna sie zgubic. Tropiciel w ekipie zwieksza szanse.",
                            new ExpeditionEffect("Obejscie sie udalo (+1 czasu).", timeCost: 1), 0.6f,
                            new ExpeditionEffect("Ekipa bladzila w bocznych korytarzach (+3 czasu).", timeCost: 3),
                            bonusTraitId: "tracker", bonusChance: 0.25f),
                        new ExpeditionOptionDefinition("back", "Zawrocic", "Bez ryzyka, ale misja przerwana.",
                            new ExpeditionEffect("Ekipa zawrocila.", turnBack: true))
                    }, weight: 0, weightPerThreat: 2),
                new ExpeditionEventDefinition("creature", "Dzikie stworzenie",
                    "Z ciemnosci dobiega warczenie. Cos idzie za ekipa.",
                    ExpeditionEventKind.Random, new[]
                    {
                        new ExpeditionOptionDefinition("wait", "Przeczekac", "Pewne, ale kosztuje czas.",
                            new ExpeditionEffect("Stworzenie odeszlo (+2 czasu).", timeCost: 2)),
                        new ExpeditionOptionDefinition("flee", "Uciekac", "Szybko, ale mozna sie przestraszyc. Tropiciel w ekipie zwieksza szanse.",
                            new ExpeditionEffect("Ekipa zgubila poscig."), 0.6f,
                            new ExpeditionEffect("Ucieczka w panice: {name} ze Strachem.", frightensMember: true),
                            bonusTraitId: "tracker", bonusChance: 0.2f),
                        new ExpeditionOptionDefinition("fight", "Odpedzic", "Ryzykowne. Twardziel w ekipie zwieksza szanse.",
                            new ExpeditionEffect("Stworzenie ucieklo."), 0.4f,
                            new ExpeditionEffect("Stworzenie zaatakowalo: {name} z rana.", woundsMember: true),
                            bonusTraitId: "tough", bonusChance: 0.3f)
                    }, weight: 0, weightPerThreat: 2),
                new ExpeditionEventDefinition("lost", "Zgubiona droga",
                    "Korytarze wygladaja tak samo. Ekipa nie jest pewna, ktoredy dalej.",
                    ExpeditionEventKind.Random, new[]
                    {
                        new ExpeditionOptionDefinition("search", "Szukac drogi", "Tropiciel w ekipie zwieksza szanse.",
                            new ExpeditionEffect("Ekipa odnalazla droge."), 0.5f,
                            new ExpeditionEffect("Szukanie zajelo dlugo (+2 czasu).", timeCost: 2),
                            bonusTraitId: "tracker", bonusChance: 0.3f),
                        new ExpeditionOptionDefinition("mark", "Znaczyc droge", "Pewne, ale kosztuje czas.",
                            new ExpeditionEffect("Ekipa szla powoli, znaczac sciany (+1 czasu).", timeCost: 1)),
                        new ExpeditionOptionDefinition("back", "Wracac po sladach", "Bez ryzyka, ale misja przerwana.",
                            new ExpeditionEffect("Ekipa wrocila po wlasnych sladach.", turnBack: true))
                    }, ExpeditionEventCondition.MappingMission, weight: 2),
                new ExpeditionEventDefinition("wounded", "Ranny czlonek ekipy",
                    "{name} jest ranny. Ciezka rana bez opieki w osadzie zabija po 3 dniach.",
                    ExpeditionEventKind.WoundedMember, new[]
                    {
                        new ExpeditionOptionDefinition("continue", "Isc dalej", "Misja trwa, ale rana moze sie pogorszyc. Twardziel w ekipie pomaga.",
                            new ExpeditionEffect("{name} wytrzymuje."), 0.6f,
                            new ExpeditionEffect("Rana sie pogorszyla: {name} ciezko ranny.", worsensWound: true),
                            bonusTraitId: "tough", bonusChance: 0.2f),
                        new ExpeditionOptionDefinition("dress", "Opatrzyc i isc dalej", "Pewne, ale kosztuje czas.",
                            new ExpeditionEffect("Rana opatrzona (+2 czasu).", timeCost: 2)),
                        new ExpeditionOptionDefinition("back", "Zawrocic", "Bezpiecznie, ale misja przerwana: bez mapy i lupu.",
                            new ExpeditionEffect("Ekipa zawrocila z rannym.", turnBack: true))
                    }),
                new ExpeditionEventDefinition("nightfall", "Zapada noc",
                    "Czas misji sie skonczyl, a ekipa jest jeszcze w labiryncie.",
                    ExpeditionEventKind.Nightfall, new[]
                    {
                        new ExpeditionOptionDefinition("camp", "Nocowac", "Powrot jutro wieczorem. Noc daje Zmeczenie i zjada zapasy.",
                            new ExpeditionEffect("Ekipa rozbila oboz, wroci jutro.", staysNight: true)),
                        new ExpeditionOptionDefinition("dark", "Wracac po ciemku", "Powrot dzis. Tropiciel w ekipie zwieksza szanse.",
                            new ExpeditionEffect("Ekipa wrocila po ciemku."), 0.5f,
                            new ExpeditionEffect("Potkniecie w ciemnosci: {name} z rana.", woundsMember: true),
                            bonusTraitId: "tracker", bonusChance: 0.3f)
                    }),
                // GDD 8.1 (prototyp 2.0): element ucieczki bez drugiej wyprawy. Każda ekipa, która dotrze do Komory
                // z elementem, wybiera: wyjąć go teraz za czas misji (ryzyko noclegu) albo wrócić po niego później.
                new ExpeditionEventDefinition("chamber", "Komora mechanizmu",
                    "Ekipa dotarla do komory ze starym mechanizmem. W jego wnetrzu tkwi element potrzebny do ucieczki.",
                    ExpeditionEventKind.MechanismChamber, new[]
                    {
                        new ExpeditionOptionDefinition("take", "Wyjac element", "Kosztuje czas. Element trafi do osady po powrocie ekipy.",
                            new ExpeditionEffect("Ekipa wyjela element z mechanizmu (+2 czasu).", timeCost: 2, takesElement: true)),
                        new ExpeditionOptionDefinition("later", "Wrocic po niego pozniej", "Bez straty czasu. Komora zostaje na mapie.",
                            new ExpeditionEffect("Ekipa zostawila mechanizm na pozniej."))
                    })
            };
        }
    }
}