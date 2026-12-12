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
        private int lastTick, row, started, fired;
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
            fired = -100;
        }

        /// <summary>Starts the firing gesture on a confirmed shot.</summary>
        internal void Fire(int tick) => fired = tick;

        /// <summary>Sample movement once per new tick so repeated renders cannot cancel a held pose.</summary>
        internal void Render(IGardenWorldView run, Color tint, int sinceHit)
        {
            int tick = run.Tick;
            if (lastTick != tick)
            {
                var delta = lastTick < 0 ? Point.Zero : run.Torso - previous;
                int next = sinceHit < 18 ? Hit : delta.Y < 0 ? Climb : delta.Y > 0 ? Dive :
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
            body.color = arm.color = tint;
        }
    }
}
