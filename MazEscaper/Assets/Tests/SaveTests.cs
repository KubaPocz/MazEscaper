using Core;
using NUnit.Framework;
using UnityEngine;

namespace Tests
{
    // Zapis gry (GDD 10.4): stan -> SaveData -> JSON -> stan. Gra wczytana musi toczyć się dokładnie tak samo
    // jak oryginał (te same losowania), więc porównujemy całe zapisy po tej samej dalszej rozgrywce.
    public class SaveTests
    {
        private static string Json(GameState state)
        {
            return JsonUtility.ToJson(SaveMapper.ToData(state));
        }

        private static GameState Reload(GameState state)
        {
            SaveData data = JsonUtility.FromJson<SaveData>(Json(state));
            return SaveMapper.ToState(data, GameContent.CreatePrototype());
        }

        // Prosta, deterministyczna rozgrywka: decyzje w labiryncie pierwszą opcją, w dzień każdy na uprawę/studnię.
        private static void Play(GameState state, int phases)
        {
            for (int i = 0; i < phases && !state.IsOver; i++)
            {
                Expedition waiting;
                while ((waiting = ExpeditionEventRules.PendingDecision(state)) != null)
                    TestHelpers.ChooseFirstPossible(state, waiting);

                if (state.Phase == Phase.Day)
                {
                    foreach (Resident resident in state.Residents)
                    {
                        string target = resident.Id % 2 == 0 ? "farm" : "well";
                        while (AssignmentRules.CanAssignAny(state, resident.Id, target))
                            TestHelpers.Assign(state, resident.Id, target);
                    }
                }
                if (state.Phase == Phase.Evening && ExpeditionRules.FindActive(state) == null)
                    SendToFrontier(state);
                new AdvancePhaseCommand().Execute(state);
            }
        }

        private static void SendToFrontier(GameState state)
        {
            foreach (Sector sector in state.Labyrinth.All)
            {
                if (!LabyrinthRules.IsFrontier(state.Labyrinth, sector))
                    continue;
                var plan = new ExpeditionPlan(MissionType.Mapping, sector.Id, new[] { 3, 4 });
                if (ExpeditionRules.Estimate(state, plan).CanSend)
                    new PlanExpeditionCommand(plan).Execute(state);
                return;
            }
        }

        [Test]
        public void RoundTrip_SameDataAfterReload()
        {
            GameState state = TestHelpers.MakeState(random: new SeededRandom(7));
            Play(state, 10);

            GameState loaded = Reload(state);

            Assert.AreEqual(Json(state), Json(loaded));
            Assert.AreEqual(state.CurrentDay, loaded.CurrentDay);
            Assert.AreEqual(state.EventLog.Entries.Count, loaded.EventLog.Entries.Count);
        }

        [Test]
        public void Reloaded_GamePlaysOnIdentically()
        {
            GameState original = TestHelpers.MakeState(random: new SeededRandom(11));
            Play(original, 7);
            GameState loaded = Reload(original);

            Play(original, 15);
            Play(loaded, 15);

            Assert.Greater(original.Expeditions.Count, 0, "scenariusz ma sprawdzac tez wyprawy");
            Assert.AreEqual(Json(original), Json(loaded));
        }

        [Test]
        public void Load_RejectsOtherVersionAndUnknownIds()
        {
            GameState state = TestHelpers.MakeState(random: new SeededRandom(3));
            SaveData data = SaveMapper.ToData(state);
            data.Version = 99;
            Assert.Throws<SaveFormatException>(() => SaveMapper.ToState(data, GameContent.CreatePrototype()));

            SaveData broken = SaveMapper.ToData(state);
            broken.Residents[0].TraitIds.Add("wizard");
            Assert.Throws<SaveFormatException>(() => SaveMapper.ToState(broken, GameContent.CreatePrototype()));
        }

        // Zapisy sprzed usunięcia fazy Poranek mają w niej 0, także przy wpisach w dzienniku.
        [Test]
        public void Load_OldMorningPhase_BecomesDay()
        {
            GameState state = TestHelpers.MakeState(random: new SeededRandom(3));
            state.EventLog.Add(1, Phase.Evening, "wieczorny wpis");
            state.EventLog.Add(1, Phase.Day, "poranny wpis");
            SaveData data = SaveMapper.ToData(state);
            data.Phase = 0;
            data.Log[data.Log.Count - 1].Phase = 0;

            GameState loaded = SaveMapper.ToState(data, GameContent.CreatePrototype());

            Assert.AreEqual(Phase.Day, loaded.Phase);
            Assert.AreEqual(Phase.Day, loaded.EventLog.Entries[loaded.EventLog.Entries.Count - 1].Phase);
            Assert.AreEqual(Phase.Evening, loaded.EventLog.Entries[loaded.EventLog.Entries.Count - 2].Phase);
        }

        [Test]
        public void Save_RequiresSeededRandom()
        {
            GameState state = TestHelpers.MakeState(random: new FakeRandom());
            Assert.Throws<System.InvalidOperationException>(() => SaveMapper.ToData(state));
        }
    }
}
