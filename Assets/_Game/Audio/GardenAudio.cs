using System;
using UnityEngine;

namespace SpaceGirl
{
    /// <summary>Exposes the live audio preferences to the settings screen.</summary>
    internal interface IAudioSettings
    {
        AudioLevels Levels { get; }
        string SettingsMessage { get; }

        /// <summary>Applies all gains immediately and saves the new preferences.</summary>
        void SetLevels(AudioLevels levels);
    }

    /// <summary>Presentation cues for the campaign opening, independent of combat events.</summary>
    internal interface IOpeningAudio
    {
        /// <summary>Latch the claws around the sun.</summary>
        void ClawClick();

        /// <summary>Wind down as the daylight drains away.</summary>
        void PowerDown();

        /// <summary>Accents the disco lights on the existing music channel.</summary>
        void OpeningHit();

        /// <summary>Cut off the theft sounds if the player skips during the first shot.</summary>
        void StopTheft();
    }

    /// <summary>Music transitions and one-shot cues requested by the scene host.</summary>
    internal interface IGardenAudio : IAudioSettings, IOpeningAudio
    {
        /// <summary>Playback position within the current track, or null when no music is playing.</summary>
        float? MusicSeconds { get; }

        /// <summary>Starts the first assigned track and repeats the playlist in order.</summary>
        void StartPlaylist(float gain, params AudioClip[] tracks);

        /// <summary>Samples the first assigned track, or fades back to the underlying playlist for null.</summary>
        void Preview(CampaignStage stage);

        /// <summary>Advances to the next track when the current one finishes.</summary>
        void UpdateMusic();

        /// <summary>Sets the music level for flight or menu navigation.</summary>
        void Mix(bool inFlight);

        /// <summary>Varies the original Garden groove by section while preserving recorded songs at their native pitch.</summary>
        void Section(string id);

        /// <summary>Plays the one-shot assigned to a confirmed encounter cue.</summary>
        void Play(GardenEvent hit, Heroine artist, bool album = false);
    }

    internal sealed class GardenAudio : IGardenAudio
    {
        private readonly AudioSource music, effects, graze, flyby;
        private double lastGraze = -1;
        private float sweep, flybyGain;
        private readonly AudioSource[] repeated = new AudioSource[4];
        private readonly System.Random shotRandom = new();
        private int shotStep = -1;
        private int voice;
        private readonly SoundLibrary sounds;
        private readonly System.Collections.Generic.Dictionary<string, SoundLibrary.Entry> arcade = new();
        private const float PreviewFade = .16f;
        private AudioSource preview;
        private float previewRemaining, previewMix;
        private float playlistGain = 1f, previewGain = 1f;

        private AudioClip[] playlist = Array.Empty<AudioClip>();
        private int trackIndex;
        private readonly IAudioSettingsStore store;
        private float musicMix = .24f;
        public AudioLevels Levels { get; private set; }
        public string SettingsMessage { get; private set; }

        /// <inheritdoc/>
        public float? MusicSeconds => music.isPlaying && music.clip
            ? music.timeSamples / (float)music.clip.frequency : null;

        /// <summary>Creates independent sources for music and overlapping one-shot effects.</summary>
        internal GardenAudio(GameObject host, SoundLibrary sounds, IAudioSettingsStore store)
        {
            this.store = store;
            this.sounds = sounds;
            foreach (var entry in sounds.effects)
                if (entry.original) arcade.Add(entry.original.name, entry);
            try { Levels = store.Load(); }
            catch (Exception error)
            {
                Levels = AudioLevels.Full;
                SettingsMessage = "Could not load saved volumes. Using defaults.";
                Debug.LogWarning($"{SettingsMessage} {error.Message}");
            }
            music = host.AddComponent<AudioSource>();
            effects = host.AddComponent<AudioSource>();
            graze = host.AddComponent<AudioSource>();
            flyby = host.AddComponent<AudioSource>();
            ApplyGains();
        }

        /// <inheritdoc/>
        public void StartPlaylist(float gain, params AudioClip[] tracks)
        {
            if (preview && preview.clip) EndPreview();
            music.Stop();
            music.pitch = 1f;
            playlistGain = gain;
            ApplyGains();
            playlist = tracks == null ? Array.Empty<AudioClip>() : Array.FindAll(tracks, clip => clip != null);
            trackIndex = 0;
            music.loop = playlist.Length == 1;
            music.clip = playlist.Length == 0 ? null : playlist[0];
            if (music.clip) music.Play();
        }

        /// <inheritdoc/>
        public void Preview(CampaignStage stage)
        {
            var tracks = stage ? stage.musicPlaylist : null;
            var clip = tracks == null ? null : Array.Find(tracks, track => track != null);
            if (!clip)
            {
                previewRemaining = Mathf.Min(previewRemaining, previewMix * PreviewFade);
                return;
            }

            if (!preview) preview = music.gameObject.AddComponent<AudioSource>();
            preview.Stop();
            preview.clip = clip;
            previewGain = stage.musicLevel * .01f;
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
            if (flyby.isPlaying) flyby.panStereo = sweep * Mathf.Clamp(flyby.time * 6 - 1, -1, 1);
            UpdatePreview();
            if (playlist.Length < 2 || music.isPlaying || AudioListener.pause ||
                music.clip.loadState == AudioDataLoadState.Loading) return;
            trackIndex = (trackIndex + 1) % playlist.Length;
            music.clip = playlist[trackIndex];
            music.Play();
        }

        /// <inheritdoc/>
        public void ClawClick() => PlayTheft("ClawClick");

        /// <inheritdoc/>
        public void PowerDown() => PlayTheft("PowerDown");

        /// <summary>The menu has exclusive use of the effects channel until flight begins.</summary>
        private void PlayTheft(string stem)
        {
            if (arcade.TryGetValue(stem, out var entry)) effects.PlayOneShot(entry.Clip, .65f * entry.Gain);
        }

        /// <inheritdoc/>
        public void StopTheft() => effects.Stop();

        /// <inheritdoc/>
        public void OpeningHit()
        {
            if (arcade.TryGetValue("MaxGroove", out var riff)) music.PlayOneShot(riff.Clip, riff.Gain);
        }

        /// <inheritdoc/>
        public void Mix(bool inFlight)
        {
            if (!inFlight)
            {
                graze.Stop();
                flyby.Stop();
                lastGraze = -1;
            }
            musicMix = inFlight ? .43f : .24f;
            ApplyGains();
        }

        /// <inheritdoc/>
        public void SetLevels(AudioLevels levels)
        {
            bool preview = levels.effects != Levels.effects;
            Levels = levels;
            ApplyGains();
            if (preview && effects.volume > 0 && !effects.isPlaying) Play(new GardenEvent(Cue.Impact, default, null), Heroine.GlamRock);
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
            music.volume = gain * playlistGain * (1 - previewMix);
            if (preview) preview.volume = gain * previewGain * previewMix;
            graze.volume = effects.volume = master * (Levels.effects / 100f);
            flyby.volume = effects.volume * flybyGain;
            foreach (var source in repeated)
                if (source) source.volume = effects.volume;
        }

        /// <inheritdoc/>
        public void Section(string id) => music.pitch = playlist.Length != 1 || music.clip != sounds.menu.original ? 1f :
            id == "clearing" ? 1.06f :
            id == "fissure" ? 1.04f : id == "canopy" ? 1.02f : 1;

        /// <summary>Maps a confirmed event to one replaceable clip without touching the music mix.</summary>
        internal static string Stem(GardenEvent hit, Heroine artist, bool album = false) => hit.Cue switch
        {
            Cue.Fire => artist == Heroine.GlamRock ? "Lightning" : artist == Heroine.DiscoQueen ? "Fan" : "BurstShot",
            Cue.Bomb => artist == Heroine.GlamRock ? "Fireball" : artist == Heroine.DiscoQueen ? "Disc" : "VerticalDrop",
            Cue.PrismRelease => HeroineArsenal.Name(artist, Enum.Parse<PrismKind>(hit.Source)).Replace(" ", ""),
            Cue.Power => hit.PrismLevel > 1 ? "LevelUp" : hit.PrismLevel == 1 ? "Pickup" : "Power",
            Cue.Record when album => "Album",
            Cue.Burst when hit.Boss => "Finale",
            Cue.Section or Cue.Volley or Cue.MidBossEnter or Cue.BossEnter => null,
            _ => hit.Cue.ToString()
        };

        /// <inheritdoc/>
        public void Play(GardenEvent hit, Heroine artist, bool album = false)
        {
            string stem = Stem(hit, artist, album);
            if (stem == null || !arcade.TryGetValue(stem, out var entry) || entry.Gain == 0) return;
            if (hit.Cue == Cue.Graze)
            {
                double now = Time.unscaledTimeAsDouble;
                if (now - lastGraze < .05) return;
                graze.pitch = now - lastGraze < .65 ? Mathf.Min(1.3f, graze.pitch + .06f) : 1;
                lastGraze = now;
                graze.PlayOneShot(entry.Clip, entry.Gain * .65f);
                if (hit.Impulse != default && !flyby.isPlaying && arcade.TryGetValue("Flyby", out var air))
                {
                    sweep = hit.Impulse.X * .65f;
                    flyby.panStereo = -sweep;
                    flyby.clip = air.Clip;
                    flybyGain = air.Gain;
                    flyby.volume = effects.volume * flybyGain;
                    flyby.Play();
                }
                return;
            }
            if (hit.Cue == Cue.Fire || hit.Cue == Cue.Impact || hit.Cue == Cue.Terrain ||
                hit.Cue == Cue.Land || hit.Cue == Cue.Burst && !hit.Boss && !hit.MidBoss)
            {
                // Bound rapid impacts independently so they never steal a warning or repitch a reward.
                int index = voice++ % repeated.Length;
                var source = repeated[index] ??= effects.gameObject.AddComponent<AudioSource>();
                source.Stop();
                source.volume = effects.volume;
                source.pitch = hit.Cue == Cue.Fire && artist == Heroine.GlamRock
                    ? NextGlamRockPitch()
                    : .95f + (voice * 7 % 11) * .01f;
                float gain = hit.Cue == Cue.Fire ? .52f :
                    hit.Cue == Cue.Impact || hit.Cue == Cue.Terrain ? .25f : .43f;
                source.PlayOneShot(entry.Clip, gain * entry.Gain);
                return;
            }
            effects.PlayOneShot(entry.Clip, entry.Gain * (hit.Cue == Cue.Warning ? .85f : .65f));
        }

        /// <summary>Pick one of seven pitches around the lowered shot, excluding the previous pitch.</summary>
        private float NextGlamRockPitch()
        {
            shotStep = shotStep < 0 ? shotRandom.Next(7) : (shotStep + shotRandom.Next(1, 7)) % 7;
            return .84f * (1f + (shotStep - 3) * (.05f / 3f));
        }
    }
}
