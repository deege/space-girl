using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace SpaceGirl.Tests
{
    internal sealed class ArcadeAudioTests
    {
        /// <summary>Exercise every sound route, including the three kits and context-dependent pickups.</summary>
        [Test]
        public void EventRoutesCoverAllFortyImportedSounds()
        {
            var names = new HashSet<string>();
            foreach (Cue cue in Enum.GetValues(typeof(Cue)))
            {
                if (cue == Cue.PrismRelease) continue;
                foreach (Heroine artist in Enum.GetValues(typeof(Heroine)))
                {
                    var stem = GardenAudio.Stem(new GardenEvent(cue, default, null), artist);
                    if (stem != null) names.Add(stem);
                }
            }
            foreach (Heroine artist in Enum.GetValues(typeof(Heroine)))
                foreach (PrismKind kind in Enum.GetValues(typeof(PrismKind)))
                    if (kind != PrismKind.Power)
                        names.Add(GardenAudio.Stem(new GardenEvent(Cue.PrismRelease, default, kind.ToString()), artist));
            names.Add(GardenAudio.Stem(new GardenEvent(Cue.Power, default, null, prismLevel: 1), default));
            names.Add(GardenAudio.Stem(new GardenEvent(Cue.Power, default, null, prismLevel: 2), default));
            names.Add(GardenAudio.Stem(new GardenEvent(Cue.Record, default, null), default, true));
            names.Add(GardenAudio.Stem(new GardenEvent(Cue.Burst, default, null, boss: true), default));
            Assert.That(names.Count, Is.EqualTo(40));
            var clips = Resources.LoadAll<AudioClip>("Arcade");
            Assert.That(clips.Select(c => c.name), Is.EquivalentTo(names));
            Assert.That(clips.All(c => c.samples > 0 && c.channels == 1), Is.True);
        }
    }
}
