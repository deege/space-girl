using System;
using System.Numerics;

namespace SpaceGirl
{
    internal sealed partial class GardenEncounter
    {
        internal int LessonStep { get; private set; }
        private int lessonTick;

        /// <summary>Begin with a clear lane. Only the tutorial host advances these exercises.</summary>
        internal void BeginLesson() => LessonStep = 1;

        /// <summary>Use confirmed combat events for progress and replace missed pickups until the pilot succeeds.</summary>
        internal void Teach()
        {
            int elapsed = Tick - lessonTick;
            bool passed = LessonStep switch
            {
                1 => Vector2.DistanceSquared(Torso, new Vector2(220, 360)) >= 40 * 40,
                2 => events.Exists(e => e.Cue == Cue.Fire),
                3 => events.Exists(e => e.Cue == Cue.Bomb),
                4 => events.Exists(e => e.Cue == Cue.PrismCycle),
                5 => Charges > 0,
                6 => pulseClearedSeed,
                7 => events.Exists(e => e.Cue == Cue.Graze),
                8 => RecordsCollected > 0,
                9 => elapsed >= 150,
                _ => false
            };
            bool missedSunburst = LessonStep == 6 && Charges == 0 && PulseRadius == 0;
            if (passed || missedSunburst)
            {
                lessonTick = Tick;
                LessonStep = missedSunburst ? 5 : LessonStep + 1;
                elapsed = 0;
                // Let the opening shot fly, but don't let it solve the Prism exercise.
                shots.RemoveAll(s => s.Kind == ShotKind.Seed || (LessonStep == 4 && s.Kind == ShotKind.Bolt));
                if (LessonStep == 5) PrismCanCycle = false;
            }
            // Replace a missed pickup just beyond collection range, regardless of the distance to the left edge.
            const int pickupGrace = 32;
            if (LessonStep == 4 || LessonStep == 5)
            {
                // Leave room to aim even if movement training ended against the right edge.
                if (LessonStep == 4 && Torso.X > 920) Torso = new Vector2(920, Torso.Y);
                if (!Prism.HasValue || Prism.Value.X < Torso.X - pickupGrace)
                {
                    Prism = new Vector2(Math.Min(Torso.X + 310, 1240), Torso.Y - 10);
                    PrismColor = LessonStep == 4 ? PrismKind.Power : PrismKind.Sunburst;
                    PrismCanCycle = LessonStep == 4;
                    prismContacts.Clear();
                }
            }
            // Keep a target in reach through the full pulse, even at the edge of the playfield.
            if (LessonStep == 6 && Charges > 0 && elapsed % 90 == 0)
                LaunchLessonShot(distance: 140, offset: 60, speed: 100);
            if (LessonStep == 7 && elapsed >= 75 && (elapsed - 75) % 120 == 0)
                LaunchLessonShot(distance: 300, offset: 21, speed: 240);
            if (LessonStep == 8 && (records.Count == 0 || records[0].Position.X < Torso.X - pickupGrace))
            {
                records.Clear();
                records.Add(new GardenRecord(new Wave { id = "lesson", speed = 160 },
                    new Vector2(Math.Min(Torso.X + 360, 1260), Torso.Y)));
            }
        }

        /// <summary>Launch from the open side of the lane so a stationary pilot can safely clear or graze.</summary>
        private void LaunchLessonShot(float distance, float offset, float speed)
        {
            float side = Torso.X < 640 ? 1 : -1;
            var start = Torso + new Vector2(distance * side, Torso.Y < 360 ? offset : -offset);
            shots.Add(new Shot(ShotKind.Seed, start, new Vector2(-speed * side, 0), 1, "lesson"));
        }
    }
}
