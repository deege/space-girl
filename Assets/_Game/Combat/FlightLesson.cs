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
                6 => events.Exists(e => e.Cue == Cue.PrismRelease),
                7 => events.Exists(e => e.Cue == Cue.Graze),
                8 => RecordsCollected > 0,
                9 => elapsed >= 150,
                _ => false
            };
            if (passed)
            {
                lessonTick = Tick;
                LessonStep++;
                elapsed = 0;
                if (LessonStep == 5) PrismCanCycle = false;
            }
            if (LessonStep == 4 || LessonStep == 5)
            {
                // Leave room to aim even if movement training ended against the right edge.
                if (LessonStep == 4 && Torso.X > 920) Torso = new Vector2(920, Torso.Y);
                if (!Prism.HasValue)
                {
                    Prism = new Vector2(Math.Min(Torso.X + 310, 1240), Torso.Y - 10);
                    PrismColor = LessonStep == 4 ? PrismKind.Power : PrismKind.Sunburst;
                    PrismCanCycle = LessonStep == 4;
                    prismContacts.Clear();
                }
            }
            if (LessonStep == 7 && elapsed >= 75 && (elapsed - 75) % 120 == 0)
            {
                float side = Torso.X < 640 ? 1 : -1;
                var start = Torso + new Vector2(300 * side, Torso.Y < 360 ? 21 : -21);
                shots.Add(new Shot(ShotKind.Seed, start, new Vector2(-240 * side, 0), 1, "lesson"));
            }
            if (LessonStep == 8 && records.Count == 0)
                records.Add(new GardenRecord(new Wave { id = "lesson", speed = 160 },
                    new Vector2(Math.Min(Torso.X + 360, 1260), Torso.Y)));
        }
    }
}
