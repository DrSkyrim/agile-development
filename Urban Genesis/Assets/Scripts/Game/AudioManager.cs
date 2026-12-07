using System.Collections.Generic;
using UnityEngine;
using UrbanGenesis.Simulation;

namespace UrbanGenesis.Game
{
    /// <summary>
    /// All sound: the main menu music, the in-game radio (off until the player turns it on) and short sound cues
    /// that play when the player picks a factory zone, picks a school or lays a road. Clips live in
    /// Resources/SOUNDS (one folder per use); a missing folder or clip is simply silent.
    /// </summary>
    public sealed class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        private const float CueSeconds = 5f;
        private const float FadeSeconds = 1.2f;

        private AudioSource menuSource;
        private AudioSource radioSource;
        private AudioSource cueSource;
        private AudioClip[] radioTracks = new AudioClip[0];
        private int radioIndex;
        private float cueEndsAt;
        private float cueVolume;
        private bool menuWanted;

        // Watching the game (set by CityGame while a city is open).
        private ToolController tools;
        private CitySimulation sim;
        private ToolType lastTool = ToolType.None;
        private BuildingShape lastFacility;
        private ZoneType lastZone;
        private int lastSegments = -1;

        /// <summary>True while the radio is playing. It always starts off.</summary>
        public bool RadioOn { get; private set; }

        public string RadioTrackName
        {
            get { return radioTracks.Length == 0 ? "" : Pretty(radioTracks[radioIndex % radioTracks.Length].name); }
        }

        public static AudioManager Ensure(Transform parent)
        {
            if (Instance != null) { return Instance; }
            var go = new GameObject("Audio");
            go.transform.SetParent(parent, false);
            Instance = go.AddComponent<AudioManager>();
            return Instance;
        }

        private void Awake()
        {
            menuSource = MakeSource(true);
            radioSource = MakeSource(false);
            cueSource = MakeSource(false);
            radioTracks = Resources.LoadAll<AudioClip>("SOUNDS/Radio");
            GameSettings.Changed += ApplyVolume;
        }

        private void OnDestroy()
        {
            GameSettings.Changed -= ApplyVolume;
            if (Instance == this) { Instance = null; }
        }

        private AudioSource MakeSource(bool loop)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            return source;
        }

        private void ApplyVolume()
        {
            menuSource.volume = GameSettings.Volume * 0.6f;
            radioSource.volume = GameSettings.Volume * 0.7f;
        }

        private static string Pretty(string clipName)
        {
            string name = clipName;
            int dunder = name.LastIndexOf("__", System.StringComparison.Ordinal);
            if (dunder >= 0) { name = name.Substring(dunder + 2); }
            return name.Replace('-', ' ').Replace('_', ' ');
        }

        // ------------------------------------------------------------ menu music

        public void SetMenuMusic(bool on)
        {
            menuWanted = on;
            if (on)
            {
                if (menuSource.clip == null)
                {
                    AudioClip[] clips = Resources.LoadAll<AudioClip>("SOUNDS/Main Menu");
                    if (clips.Length > 0) { menuSource.clip = clips[0]; }
                }

                ApplyVolume();
                if (menuSource.clip != null && !menuSource.isPlaying) { menuSource.Play(); }
            }
            else if (menuSource.isPlaying)
            {
                menuSource.Stop();
            }
        }

        // ------------------------------------------------------------ radio

        public void SetRadio(bool on)
        {
            RadioOn = on && radioTracks.Length > 0;
            if (RadioOn)
            {
                ApplyVolume();
                PlayRadioTrack();
            }
            else
            {
                radioSource.Stop();
            }
        }

        public void NextRadioTrack()
        {
            if (radioTracks.Length == 0) { return; }
            radioIndex = (radioIndex + 1) % radioTracks.Length;
            if (RadioOn) { PlayRadioTrack(); }
        }

        private void PlayRadioTrack()
        {
            if (radioTracks.Length == 0) { return; }
            radioSource.clip = radioTracks[radioIndex % radioTracks.Length];
            radioSource.Play();
        }

        // ------------------------------------------------------------ cues

        /// <summary>Plays the first clip of a Resources/SOUNDS folder for a few seconds, fading out at the end.</summary>
        public void Cue(string folder, float seconds = CueSeconds, float volume = 0.8f)
        {
            if (GameSettings.Volume <= 0f) { return; }
            AudioClip[] clips = Resources.LoadAll<AudioClip>("SOUNDS/" + folder);
            if (clips.Length == 0) { return; }
            cueSource.clip = clips[0];
            cueVolume = volume;
            cueSource.volume = volume * GameSettings.Volume;
            cueSource.time = 0f;
            cueSource.Play();
            cueEndsAt = Time.unscaledTime + seconds;
        }

        // ------------------------------------------------------------ watching the game

        /// <summary>Starts or stops reacting to what the player does in a city (null stops).</summary>
        public void Watch(ToolController toolController, CitySimulation simulation)
        {
            tools = toolController;
            sim = simulation;
            lastTool = ToolType.None;
            lastSegments = simulation != null ? simulation.Roads.SegmentCount : -1;
            if (simulation == null) { SetRadio(false); }
        }

        private void Update()
        {
            if (menuWanted && !menuSource.isPlaying && menuSource.clip != null) { menuSource.Play(); }
            if (RadioOn && !radioSource.isPlaying) { NextRadioTrack(); }

            if (cueSource.isPlaying)
            {
                float left = cueEndsAt - Time.unscaledTime;
                if (left <= 0f) { cueSource.Stop(); }
                else if (left < FadeSeconds) { cueSource.volume = cueVolume * GameSettings.Volume * (left / FadeSeconds); }
            }

            if (tools == null || sim == null) { return; }
            ToolType tool = tools.CurrentTool;
            if (tool != lastTool || tools.FacilityShape != lastFacility || tools.CurrentZone != lastZone)
            {
                if (tool == ToolType.ZoneIndustrial && lastTool != ToolType.ZoneIndustrial) { Cue("Factory Selection"); }
                else if (tool == ToolType.Facility && tools.FacilityShape == BuildingShape.School && (lastTool != ToolType.Facility || lastFacility != BuildingShape.School)) { Cue("School selection"); }
                lastTool = tool;
                lastFacility = tools.FacilityShape;
                lastZone = tools.CurrentZone;
            }

            int segments = sim.Roads.SegmentCount;
            if (lastSegments >= 0 && segments > lastSegments && tool == ToolType.Road) { Cue("Road Construction", 4f, 0.7f); }
            lastSegments = segments;
        }
    }
}
