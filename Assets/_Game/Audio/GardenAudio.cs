using System;
using UnityEngine;

namespace SpaceGirl
{
    [Serializable]
    internal sealed class GardenClips
    {
        [Tooltip("Original Garden loop and one-shot cues for the encounter.")]
        public AudioClip groove, shot, bomb, impact, burst, hurt, power;
    }

    internal sealed class GardenAudio
    {
        private readonly AudioSource music, effects;
        private readonly GardenClips clips;

        internal GardenAudio(GameObject host, GardenClips clips)
        {
            this.clips = clips;
            music = host.AddComponent<AudioSource>();
            effects = host.AddComponent<AudioSource>();
            music.loop = true;
            music.clip = clips.groove;
            music.volume = 0.32f;
            music.Play();
        }

        internal void Mix(bool inFlight) => music.volume = inFlight ? 0.43f : 0.24f;

        internal void Section(string id) => music.pitch = id == "clearing" ? 1.06f :
            id == "fissure" ? 1.04f : id == "canopy" ? 1.02f : 1;

        internal void Play(Cue cue)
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
                case Cue.Rescue: clip = clips.power; break;
                case Cue.BossPhase: clip = clips.burst; break;
                case Cue.Impact: case Cue.Land: case Cue.Terrain: clip = clips.impact; break;
                default: return;
            }
            effects.PlayOneShot(clip, cue == Cue.Fire ? 0.27f : 0.65f);
        }
    }
}
