using System.Collections.Generic;
using Core;
using UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace World
{
    /// <summary>
    /// Rola: cały dźwięk gry. Tła dobiera do nastroju świata i miejsca kamery i płynnie je przenika,
    /// a krótkie odgłosy gra, gdy coś się w grze zmieniło (SoundMoment) albo gracz kliknął przycisk.
    /// Zmienia: tylko własne źródła dźwięku. Głośność: SettingsService.
    /// Używane przez: GameController (lista widoków, za SettlementAtmosphere).
    /// </summary>
    public class SoundDirector : GameView
    {
        // Odstęp między odgłosami, które przyszły w tej samej chwili.
        private const float CueGap = 0.35f;
        private const float FullPercent = 100;

        [SerializeField] private SoundBank bank;
        [SerializeField] private SettlementAtmosphere atmosphere;
        [SerializeField] private WorldCamera worldCamera;
        [SerializeField] private SettingsService settings;
        [SerializeField] private float fadeSeconds = 2.5f;

        private readonly List<AudioSource> loops = new List<AudioSource>();
        private readonly Queue<SoundCue> waiting = new Queue<SoundCue>();
        private AudioSource effects;
        private GameState shown;
        private SoundMoment moment;
        private float nextCueAt;

        private void Awake()
        {
            foreach (SoundLoop loop in bank.Loops)
            {
                AudioSource source = CreateSource();
                source.clip = loop.Clip;
                source.loop = true;
                source.volume = 0;
                loops.Add(source);
            }
            effects = CreateSource();
        }

        public override void Render(GameState state)
        {
            var now = new SoundMoment(state);
            if (shown == state)
            {
                foreach (SoundCue cue in now.Since(moment))
                    waiting.Enqueue(cue);
            }
            shown = state;
            moment = now;
        }

        private void Update()
        {
            if (shown == null)
                return;
            if (ClickedButton())
                Play(SoundCue.Click);
            if (waiting.Count > 0 && Time.unscaledTime >= nextCueAt)
            {
                Play(waiting.Dequeue());
                nextCueAt = Time.unscaledTime + CueGap;
            }
            SoundPlaces place = worldCamera.Place == WorldPlace.Settlement ? SoundPlaces.Settlement : SoundPlaces.Labyrinth;
            for (int i = 0; i < loops.Count; i++)
                Fade(loops[i], bank.Loops[i], place);
        }

        private void Fade(AudioSource source, SoundLoop loop, SoundPlaces place)
        {
            if (loop.Clip == null)
                return;
            // W pauzie świat milknie, a muzyka gra dalej.
            float target = GamePause.Active && !loop.IsMusic ? 0
                : loop.VolumeIn(atmosphere.Mood, place) * Loudness(loop.IsMusic ? settings.Current.Music : settings.Current.Ambience);
            source.volume = Mathf.MoveTowards(source.volume, target, Time.unscaledDeltaTime / fadeSeconds);
            bool audible = source.volume > 0;
            if (audible && !source.isPlaying)
                source.Play();
            else if (!audible && source.isPlaying)
                source.Pause();
        }

        private void Play(SoundCue id)
        {
            SoundBank.Cue cue = bank.Find(id);
            if (cue != null)
                effects.PlayOneShot(cue.Clips[Random.Range(0, cue.Clips.Length)], cue.Volume * Loudness(settings.Current.Effects));
        }

        /// <summary>Ucho słyszy połowę suwaka jako połowę głośności dopiero przy krzywej, nie przy linii prostej.</summary>
        public static float Loudness(int percent)
        {
            float part = percent / FullPercent;
            return part * part;
        }

        // Jeden dźwięk dla wszystkich przycisków, bez dokładania komponentu do każdego.
        private static bool ClickedButton()
        {
            if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame || EventSystem.current == null)
                return false;
            var module = EventSystem.current.currentInputModule as InputSystemUIInputModule;
            GameObject hit = module != null ? module.GetLastRaycastResult(Mouse.current.deviceId).gameObject : null;
            Selectable pressed = hit != null ? hit.GetComponentInParent<Selectable>() : null;
            return pressed != null && pressed.IsInteractable();
        }

        private AudioSource CreateSource()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            return source;
        }
    }
}
