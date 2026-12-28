using System;
using System.Collections.Generic;
using Core;

namespace Simulation
{
    /// <summary>
    /// Rola: rozgrywa jedną grę botem od dnia 1 do końca, bez Unity (Część 7).
    /// W każdej fazie: komendy bota (każda wykonana przed pobraniem następnej), potem przejście fazy
    /// tą samą komendą, której używa przycisk w grze. Zbiera GameRecord.
    /// Ten sam seed, config i treść = ta sama gra (cała losowość przez SeededRandom).
    /// </summary>
    public class GameRunner
    {
        public const int DefaultMaxDays = 200;

        private readonly GameConfig config;
        private readonly GameContent content;
        private readonly Func<int, IBot> botFactory;
        private readonly int maxDays;

        // botFactory dostaje seed gry (bot z własną losowością, np. RandomBot, gra wtedy powtarzalnie).
        public GameRunner(GameConfig config, GameContent content, Func<int, IBot> botFactory, int maxDays = DefaultMaxDays)
        {
            this.config = config ?? throw new ArgumentNullException(nameof(config));
            this.content = content ?? throw new ArgumentNullException(nameof(content));
            this.botFactory = botFactory ?? throw new ArgumentNullException(nameof(botFactory));
            this.maxDays = maxDays;
        }

        public GameRecord Run(int seed)
        {
            var state = new GameState(config.Clone(), new SeededRandom(seed), content);
            IBot bot = botFactory(seed);
            var record = new GameRecord { Seed = seed, SituationId = state.Situation?.Id ?? "" };
            foreach (Resident resident in state.Residents)
            {
                if (resident.Wish != null)
                    record.WishesDealt.Add(resident.Wish.Definition.Id);
            }

            while (!state.IsOver && state.CurrentDay <= maxDays)
            {
                foreach (ICommand command in bot.Commands(state))
                {
                    command.Execute(state);
                    record.Commands++;
                }

                PhaseBlockReason reason = PhaseRules.BlockReason(state);
                if (reason != PhaseBlockReason.None)
                    throw new BotStuckException($"{bot.Name}, seed {seed}, dzien {state.CurrentDay} {state.Phase}: {reason}");

                bool intoEvening = state.Phase == Phase.Day;
                new AdvancePhaseCommand().Execute(state);
                if (intoEvening)
                    RecordEvening(state, record);
                else if (state.Phase == Phase.Morning)
                    RecordMorning(state, record);
            }

            Finish(state, record);
            return record;
        }

        private static void RecordEvening(GameState state, GameRecord record)
        {
            EveningReport report = state.EveningReport;
            bool hungry = report != null && report.HungryResidentIds.Count > 0;
            bool thirsty = report != null && report.ThirstyResidentIds.Count > 0;
            if (hungry)
                record.HungerDays++;
            if (thirsty)
                record.ThirstDays++;
            if ((hungry || thirsty) && record.FirstShortageDay == 0)
                record.FirstShortageDay = state.CurrentDay;
            foreach (SettlementEvent settlementEvent in state.SettlementEvents)
            {
                if (settlementEvent.StartDay != state.CurrentDay)
                    continue;
                record.Events.TryGetValue(settlementEvent.Definition.Id, out int count);
                record.Events[settlementEvent.Definition.Id] = count + 1;
            }
            if (state.EscapeElementsFound > 0 && record.ElementDay == 0)
                record.ElementDay = state.CurrentDay;
            foreach (Resident resident in state.Residents)
            {
                record.ResidentEvenings++;
                record.StressSum += resident.Stress;
                if (ActivityRules.IsDayOff(state, resident.Id))
                    record.DaysOff++;
                if (StressRules.IsAfraid(state.Config, resident))
                    record.FearEvenings++;
            }
        }

        // Konflikt wybucha rano i dotyczy pary, więc świeże statusy liczymy po dwa.
        private static void RecordMorning(GameState state, GameRecord record)
        {
            int fresh = 0;
            foreach (Resident resident in state.Residents)
            {
                ResidentStatus conflict = StatusRules.Find(resident, StatusIds.Conflict);
                if (conflict != null && conflict.DaysActive == 0)
                    fresh++;
            }
            record.Conflicts += fresh / ConflictRules.PairSize;
        }

        private static void Finish(GameState state, GameRecord record)
        {
            record.Outcome = state.Outcome;
            record.TimedOut = !state.IsOver;
            record.LastDay = Math.Min(state.CurrentDay, int.MaxValue);
            record.Survivors = state.Residents.Count;
            record.Fallen = state.Fallen.Count;
            record.Upgrades = state.SettlementUpgrades.Count;
            foreach (ChronicleEntry entry in state.Chronicle)
            {
                if (entry.Kind == ChronicleKind.WishFulfilled)
                    record.WishesFulfilled.Add(entry.Detail);
                if (entry.Kind == ChronicleKind.ItemMade)
                    record.ItemsMade++;
            }
            var trips = new Dictionary<int, int>();
            foreach (Expedition expedition in state.Expeditions)
            {
                if (!expedition.IsFinished)
                    continue;
                record.Expeditions++;
                record.CrewSum += expedition.MemberIds.Count;
                record.ItemsUsed += expedition.Items.Count;
                foreach (int id in expedition.Mission != MissionType.Escape ? expedition.MemberIds : new int[0])
                {
                    trips.TryGetValue(id, out int count);
                    trips[id] = count + 1;
                }
                if (expedition.Mission == MissionType.Gathering)
                    record.Gatherings++;
                foreach (ExpeditionEventInstance instance in expedition.Events)
                {
                    if (instance.WoundedId.HasValue)
                        record.Wounds++;
                }
                if (expedition.Result != null && expedition.Result.Lost)
                    record.ExpeditionsLost++;
            }
            var counts = new List<int>(trips.Values);
            counts.Sort((a, b) => b.CompareTo(a));
            for (int i = 0; i < counts.Count; i++)
            {
                record.CrewTrips += counts[i];
                record.TopTwoTrips += i < 2 ? counts[i] : 0;
            }
            record.SectorsKnown = LabyrinthRules.CountInState(state.Labyrinth, SectorState.Mapped)
                + LabyrinthRules.CountInState(state.Labyrinth, SectorState.Explored) - 1;
        }
    }
}
