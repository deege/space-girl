using System;
using UnityEngine;

namespace SpaceGirl
{
    [Serializable]
    internal sealed class GardenClips
    {
        [Tooltip("Main menu music and shared one-shot cues. Level music is assigned on each Campaign Stage.")]
        public AudioClip groove, shot, bomb, impact, burst, hurt, power, graze;
    }

    /// <summary>Exposes the live audio preferences to the settings screen.</summary>
    internal interface IAudioSettings
    {
        AudioLevels Levels { get; }
        string SettingsMessage { get; }

        /// <summary>Applies all gains immediately and saves the new preferences.</summary>
        void SetLevels(AudioLevels levels);
    }

    /// <summary>Music transitions and one-shot cues requested by the scene host.</summary>
    internal interface IGardenAudio : IAudioSettings
    {
        /// <summary>Starts the first assigned track and repeats the playlist in order.</summary>
        void StartPlaylist(params AudioClip[] tracks);

        /// <summary>Samples the first assigned track, or fades back to the underlying playlist for null.</summary>
        void Preview(AudioClip[] tracks);

        /// <summary>Advances to the next track when the current one finishes.</summary>
        void UpdateMusic();

        /// <summary>Sets the music level for flight or menu navigation.</summary>
        void Mix(bool inFlight);

        /// <summary>Varies the original Garden groove by section while preserving recorded songs at their native pitch.</summary>
        void Section(string id);

        /// <summary>Plays the one-shot assigned to a confirmed encounter cue.</summary>
        void Play(Cue cue);
    }

    internal sealed class GardenAudio : IGardenAudio
    {
        private readonly AudioSource music, effects;
        private readonly GardenClips clips;
        private readonly System.Collections.Generic.Dictionary<string, AudioClip> arcade = new();
        private const float PreviewFade = .16f;
        private AudioSource preview;
        private float previewRemaining, previewMix;

        private AudioClip[] playlist = Array.Empty<AudioClip>();
        private int trackIndex;
        private readonly IAudioSettingsStore store;
        private float musicMix = .24f;
        public AudioLevels Levels { get; private set; }
        public string SettingsMessage { get; private set; }

        /// <summary>Creates independent sources for music and overlapping one-shot effects.</summary>
        internal GardenAudio(GameObject host, GardenClips clips, IAudioSettingsStore store)
        {
            this.store = store;
            this.clips = clips;
            foreach (var clip in Resources.LoadAll<AudioClip>("Arcade")) arcade.Add(clip.name, clip);
            try { Levels = store.Load(); }
            catch (Exception error)
            {
                Levels = AudioLevels.Full;
                SettingsMessage = "Could not load saved volumes. Using defaults.";
                Debug.LogWarning($"{SettingsMessage} {error.Message}");
            }
            music = host.AddComponent<AudioSource>();
            effects = host.AddComponent<AudioSource>();
            ApplyGains();
        }

        /// <inheritdoc/>
        public void StartPlaylist(params AudioClip[] tracks)
        {
            if (preview && preview.clip) EndPreview();
            music.Stop();
            music.pitch = 1f;
            playlist = tracks == null ? Array.Empty<AudioClip>() : Array.FindAll(tracks, clip => clip != null);
            trackIndex = 0;
            music.loop = playlist.Length == 1;
            music.clip = playlist.Length == 0 ? null : playlist[0];
            if (music.clip) music.Play();
        }

        /// <inheritdoc/>
        public void Preview(AudioClip[] tracks)
        {
            var clip = tracks == null ? null : Array.Find(tracks, track => track != null);
            if (!clip)
            {
                previewRemaining = Mathf.Min(previewRemaining, previewMix * PreviewFade);
                return;
            }

            if (!preview) preview = music.gameObject.AddComponent<AudioSource>();
            preview.Stop();
            preview.clip = clip;
            previewRemaining = Mathf.Min(6f, clip.length);
            previewMix = 0;
            ApplyGains();
            preview.Play();
        }

        /// <summary>Crossfades once without interrupting the underlying music's playback position.</summary>
        private void UpdatePreview()
        {
            if (!preview || !preview.clip || AudioListener.pause) return;
            previewRemaining -= Time.unscaledDeltaTime;
            if (previewRemaining <= 0 || preview.clip.loadState == AudioDataLoadState.Failed)
            {
                EndPreview();
                return;
            }
            float nextMix = Mathf.Min(previewMix + Time.unscaledDeltaTime / PreviewFade,
                Mathf.Clamp01(previewRemaining / PreviewFade));
            if (previewMix == nextMix) return;
            previewMix = nextMix;
            ApplyGains();
        }

        /// <summary>Releases the sample before a new run takes over the mix.</summary>
        private void EndPreview()
        {
            preview.Stop();
            preview.clip = null;
            previewMix = 0;
            ApplyGains();
        }

        /// <inheritdoc/>
        public void UpdateMusic()
        {
            UpdatePreview();
            if (playlist.Length < 2 || music.isPlaying || AudioListener.pause ||
                music.clip.loadState == AudioDataLoadState.Loading) return;
            trackIndex = (trackIndex + 1) % playlist.Length;
            music.clip = playlist[trackIndex];
            music.Play();
        }

        /// <inheritdoc/>
        public void Mix(bool inFlight)
        {
            musicMix = inFlight ? .43f : .24f;
            ApplyGains();
        }

        /// <inheritdoc/>
        public void SetLevels(AudioLevels levels)
        {
            bool preview = levels.effects != Levels.effects;
            Levels = levels;
            ApplyGains();
            if (preview && effects.volume > 0 && !effects.isPlaying) Play(Cue.Impact);
            try
            {
                store.Save(levels);
                SettingsMessage = null;
            }
            catch (Exception error)
            {
                SettingsMessage = "Volume changed for this session. Could not save.";
                Debug.LogWarning($"{SettingsMessage} {error.Message}");
            }
        }

        /// <summary>Combines master and channel levels with the menu or flight music balance.</summary>
        private void ApplyGains()
        {
            float master = Levels.master / 100f;
            float gain = musicMix * master * (Levels.music / 100f);
            music.volume = gain * (1 - previewMix);
            if (preview) preview.volume = gain * previewMix;
            effects.volume = master * (Levels.effects / 100f);
        }

        /// <inheritdoc/>
        public void Section(string id) => music.pitch = playlist.Length != 1 || music.clip != clips.groove ? 1f :
            id == "clearing" ? 1.06f :
            id == "fissure" ? 1.04f : id == "canopy" ? 1.02f : 1;

        /// <inheritdoc/>
        public void Play(Cue cue)
        {
            AudioClip clip;
            switch (cue)
            {
                case Cue.Fire: clip = clips.shot; break;
                case Cue.Bomb: clip = clips.bomb; break;
                case Cue.Burst: clip = clips.burst; break;
                case Cue.Hurt: clip = clips.hurt; break;
                case Cue.Power: clip = clips.power; break;
                case Cue.PrismCycle: case Cue.PrismRelease: clip = clips.power; break;
                case Cue.Graze: clip = clips.graze; break;
                case Cue.Record: case Cue.Rescue: clip = clips.power; break;
                case Cue.BossPhase: clip = clips.burst; break;
                case Cue.Impact: case Cue.Land: case Cue.Terrain: clip = clips.impact; break;
                case Cue.Double: case Cue.Triple: case Cue.MaxGroove: case Cue.GrooveBreak: case Cue.Extend:
                    clip = arcade[cue.ToString()];
                    break;
                default: return;
            }
            effects.PlayOneShot(clip, cue == Cue.Fire ? 0.27f : 0.65f);
        }
    }
}
