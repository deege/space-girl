using UnityEngine;
using Point = System.Numerics.Vector2;

namespace SpaceGirl
{
    /// <summary>Plays two independent layers at the simulation clock, including across pause and low frame rates.</summary>
    internal sealed class IllustratedPilot
    {
        private const int Cruise = 0, Climb = 1, Dive = 2, Accelerate = 3, Brake = 4, Hit = 5;
        private readonly SpriteRenderer body, arm;
        private Point previous;
        private int lastTick, row, started, fired, hurt;
        internal FlightCels Album { get; private set; }

        /// <summary>Attaches the body and firing cels below the existing torso marker.</summary>
        internal IllustratedPilot(Transform pilot, Material material)
        {
            body = Layer(pilot, "Drawn heroine", material, 19);
            arm = Layer(pilot, "Firing gesture", material, 18);
        }

        /// <summary>Creates one full-size sprite layer with a common origin at the pilot's chest.</summary>
        private static SpriteRenderer Layer(Transform pilot, string name, Material material, int order)
        {
            var layer = new GameObject(name).AddComponent<SpriteRenderer>();
            layer.transform.SetParent(pilot, false);
            layer.sharedMaterial = material;
            layer.sortingOrder = order;
            return layer;
        }

        /// <summary>Clears both timelines on a new run, including a retry with the same album.</summary>
        internal void Reset(FlightCels album)
        {
            Album = album;
            body.enabled = arm.enabled = album != null;
            row = Cruise;
            started = 0;
            lastTick = -1;
            fired = hurt = -100;
        }

        /// <summary>Starts recoil on a confirmed shot and a short body reaction on damage.</summary>
        internal void Feedback(Cue cue, int tick)
        {
            if (cue == Cue.Fire) fired = tick;
            if (cue == Cue.Hurt) hurt = tick;
        }

        /// <summary>Sample movement once per new tick so repeated renders cannot cancel a held pose.</summary>
        internal void Render(IGardenWorldView run, bool blink)
        {
            int tick = run.Tick;
            if (lastTick != tick)
            {
                var delta = lastTick < 0 ? Point.Zero : run.Torso - previous;
                int next = tick - hurt < 18 ? Hit : delta.Y < 0 ? Climb : delta.Y > 0 ? Dive :
                    delta.X > 0 ? Accelerate : delta.X < 0 ? Brake : Cruise;
                if (next != row)
                {
                    row = next;
                    started = tick;
                }
                previous = run.Torso;
                lastTick = tick;
            }
            body.sprite = Album.Body(row, tick - started);
            arm.sprite = Album.Arm(tick - fired);
            body.color = arm.color = new Color(1, 1, 1, blink ? .48f : 1);
        }
    }
}
